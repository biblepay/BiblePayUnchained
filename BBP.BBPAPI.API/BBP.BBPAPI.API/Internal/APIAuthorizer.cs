using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Primitives;
using System.Security.Cryptography;
using System.Text;

namespace BBP.CORE.API.Internal
{
    // Signed session tokens (2026-11-17).
    // Format: <userId>.<unix expiry>.<hex HMAC-SHA256 of "userId.expiry" keyed with bms.conf "sessionkey">
    // Nothing is stored server-side; tokens survive API restarts and expire after 12 hours.
    public static class SessionTokens
    {
        public const int LifetimeSeconds = 60 * 60 * 12;
        public const string UserIdItemKey = "BBPUserId";

        private static string Sign(string sPayload, string sKey)
        {
            using var h = new HMACSHA256(Encoding.UTF8.GetBytes(sKey));
            return Convert.ToHexString(h.ComputeHash(Encoding.UTF8.GetBytes(sPayload)));
        }

        public static string Issue(string sUserID)
        {
            string sKey = BMSCommon.Common.GetConfigKeyValue("sessionkey");
            if (String.IsNullOrEmpty(sKey) || String.IsNullOrEmpty(sUserID))
            {
                BMSCommon.Common.Log("SessionTokens.Issue::sessionkey missing from bms.conf (or empty user id).");
                return String.Empty;
            }
            long nExpires = BMSCommon.Common.UnixTimestamp() + LifetimeSeconds;
            string sPayload = sUserID + "." + nExpires.ToString();
            return sPayload + "." + Sign(sPayload, sKey);
        }

        // Returns the user id if the token is genuine and unexpired, otherwise null.
        public static string? Validate(string? sToken)
        {
            if (String.IsNullOrEmpty(sToken)) return null;
            string sKey = BMSCommon.Common.GetConfigKeyValue("sessionkey");
            if (String.IsNullOrEmpty(sKey)) return null;
            string[] v = sToken.Split('.');
            if (v.Length != 3) return null;
            if (!long.TryParse(v[1], out long nExpires)) return null;
            if (nExpires < BMSCommon.Common.UnixTimestamp()) return null;
            string sPayload = v[0] + "." + v[1];
            byte[] bExpected = Encoding.ASCII.GetBytes(Sign(sPayload, sKey));
            byte[] bGiven = Encoding.ASCII.GetBytes(v[2].ToUpperInvariant());
            if (!CryptographicOperations.FixedTimeEquals(bExpected, bGiven)) return null;
            return v[0];
        }

        // For controllers that aren't ControllerBase: pass the x-user-id header value; returns the verified
        // user id, or an empty string (which matches no user) if the token is missing/invalid.
        public static string CallerId(string? sToken)
        {
            return Validate(sToken) ?? String.Empty;
        }

        // The caller's user id, as verified by [RequireUser]. Null when the endpoint isn't [RequireUser].
        public static string? CurrentUserId(Microsoft.AspNetCore.Http.HttpContext ctx)
        {
            return ctx.Items.TryGetValue(UserIdItemKey, out object? o) ? o as string : null;
        }
    }

    // Requests signed with a BiblePay key (2026-11-18), for desktop tools such as BBPDrive that have no WIDGET.UI session.
    // Headers: x-bbp-pubkey (BBP address), x-bbp-ts (unix time), x-bbp-sig (BBP message signature) over
    //   "BBPAPI|" + lower-case request path + "|" + ts + "|" + SHA256 hex of the "body" header ("" if none).
    // Valid for 5 minutes either side of server time.
    public static class KeySignature
    {
        public const string PubKeyItemKey = "BBPSignedPubKey";
        public const int MaxSkewSeconds = 300;

        public static string Sha256Hex(string s)
        {
            using var sha = SHA256.Create();
            return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(s ?? String.Empty)));
        }

        public static string BuildMessage(string sPath, string sTs, string sBody)
        {
            return "BBPAPI|" + (sPath ?? String.Empty).ToLowerInvariant() + "|" + sTs + "|" + Sha256Hex(sBody);
        }

        // Returns the verified BBP public key (address), or null.
        public static string? Verify(Microsoft.AspNetCore.Http.HttpContext ctx)
        {
            var h = ctx.Request.Headers;
            string sPub = h["x-bbp-pubkey"].ToString();
            string sTs = h["x-bbp-ts"].ToString();
            string sSig = h["x-bbp-sig"].ToString();
            if (String.IsNullOrEmpty(sPub) || String.IsNullOrEmpty(sTs) || String.IsNullOrEmpty(sSig)) return null;
            if (!long.TryParse(sTs, out long nTs)) return null;
            if (Math.Abs(BMSCommon.Common.UnixTimestamp() - nTs) > MaxSkewSeconds) return null;
            string sMsg = BuildMessage(ctx.Request.Path.Value ?? String.Empty, sTs, h["body"].ToString());
            bool fOK = BBPAPI.ERCUtilities.VerifySignature(false, sPub, sMsg, sSig);
            return fOK ? sPub : null;
        }

        // The key-signed caller's public key, as verified by [RequireUserOrKey]/[RequireKeySignature]; null otherwise.
        public static string? CurrentPubKey(Microsoft.AspNetCore.Http.HttpContext ctx)
        {
            return ctx.Items.TryGetValue(PubKeyItemKey, out object? o) ? o as string : null;
        }

        // Actions may declare a parameter named "signedPubKey". The filters overwrite it with the VERIFIED key
        // (or null when the caller came in with a WIDGET.UI session), so the raw header is never trusted.
        public const string ActionArgName = "signedPubKey";

        internal static void SetActionArg(ActionExecutingContext context, string? sVerifiedPub)
        {
            if (context.ActionArguments.ContainsKey(ActionArgName))
            {
                context.ActionArguments[ActionArgName] = sVerifiedPub;
            }
        }
    }

    // Temple-signed requests (2026-11-19). Replaces the fixed "apiclientkey" secret: every request from a
    // temple's WIDGET.UI is signed with that temple's sanctuary voting key (bms.conf "sancprivkey").
    // Headers: x-temple-pubkey, x-temple-ts, x-temple-sig over
    //   "BBPTEMPLE|" + lower-case request path + "|" + ts + "|" + SHA256 hex of the "body" header.
    // Accepted when the signature is valid, within 5 minutes, and the signer is a registered sanctuary
    // (voting address in the masternode list with full collateral) or this API's own temple.
    public static class TempleSignature
    {
        private static string _ownTemplePubKey = null;

        public static string BuildMessage(string sPath, string sTs, string sBody)
        {
            return "BBPTEMPLE|" + (sPath ?? String.Empty).ToLowerInvariant() + "|" + sTs + "|" + KeySignature.Sha256Hex(sBody);
        }

        private static string OwnTemplePubKey()
        {
            if (_ownTemplePubKey == null)
            {
                string sPriv = BMSCommon.Common.GetConfigKeyValue("sancprivkey");
                _ownTemplePubKey = String.IsNullOrEmpty(sPriv) ? String.Empty : BBPAPI.ERCUtilities.GetPubKeyFromPrivKey(false, sPriv);
            }
            return _ownTemplePubKey;
        }

        public static bool IsRegisteredTemple(string sPub)
        {
            if (String.IsNullOrEmpty(sPub)) return false;
            string sOwn = OwnTemplePubKey();
            if (sOwn != String.Empty && String.Equals(sOwn, sPub.Trim(), StringComparison.OrdinalIgnoreCase)) return true;
            var lSancs = BBP.CORE.API.Utilities.QuorumSyncer.mgSanctuaries;
            if (lSancs == null) return false;
            return lSancs.Any(a => a.votingaddress != null
                && String.Equals(a.votingaddress.Trim(), sPub.Trim(), StringComparison.OrdinalIgnoreCase)
                && a.collateral_amount > 40000000);
        }

        // Returns the verified temple public key (voting address), or null.
        public static string? Verify(Microsoft.AspNetCore.Http.HttpContext ctx)
        {
            var h = ctx.Request.Headers;
            string sPub = h["x-temple-pubkey"].ToString();
            string sTs = h["x-temple-ts"].ToString();
            string sSig = h["x-temple-sig"].ToString();
            if (String.IsNullOrEmpty(sPub) || String.IsNullOrEmpty(sTs) || String.IsNullOrEmpty(sSig)) return null;
            if (!long.TryParse(sTs, out long nTs)) return null;
            if (Math.Abs(BMSCommon.Common.UnixTimestamp() - nTs) > KeySignature.MaxSkewSeconds) return null;
            string sMsg = BuildMessage(ctx.Request.Path.Value ?? String.Empty, sTs, h["body"].ToString());
            if (!BBPAPI.ERCUtilities.VerifySignature(false, sPub, sMsg, sSig)) return null;
            if (!IsRegisteredTemple(sPub))
            {
                BMSCommon.Common.Log("TempleSignature::valid signature but not a registered temple: " + sPub);
                return null;
            }
            return sPub;
        }
    }

    public class BaseApiController :  ControllerBase
    {
        // Developer-only endpoints (TestController): answer only while a debugger is attached AND the request
        // comes from this machine. Returns 404 otherwise, so production never exposes them.
        // (Loopback alone isn't enough: behind a reverse proxy every request looks local.)
        public class DebugLocalOnlyAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                var ip = context.HttpContext.Connection.RemoteIpAddress;
                bool fLocal = ip != null && System.Net.IPAddress.IsLoopback(ip);
                if (!System.Diagnostics.Debugger.IsAttached || !fLocal)
                {
                    context.Result = new NotFoundResult();
                }
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // Passes for a signed-in WIDGET.UI user (temple signature + session token) OR a request signed with a BBP key.
        public class RequireUserOrKeyAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                if (HasClientKey(context))
                {
                    context.HttpContext.Request.Headers.TryGetValue("x-user-id", out StringValues sv);
                    string? sUserID = SessionTokens.Validate(sv.Count > 0 ? sv[0] : null);
                    if (sUserID != null)
                    {
                        context.HttpContext.Items[SessionTokens.UserIdItemKey] = sUserID;
                        KeySignature.SetActionArg(context, null);
                        return;
                    }
                }
                string? sPub = KeySignature.Verify(context.HttpContext);
                if (sPub != null)
                {
                    context.HttpContext.Items[KeySignature.PubKeyItemKey] = sPub;
                    KeySignature.SetActionArg(context, sPub);
                    return;
                }
                context.Result = new UnauthorizedObjectResult(new { message = "Sign in, or sign the request with your BBP key" });
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // Requires a request signed with a BBP key (no WIDGET.UI session involved).
        public class RequireKeySignatureAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                string? sPub = KeySignature.Verify(context.HttpContext);
                if (sPub == null)
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Request must be signed with your BBP key" });
                    return;
                }
                context.HttpContext.Items[KeySignature.PubKeyItemKey] = sPub;
                KeySignature.SetActionArg(context, sPub);
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // True when the request is signed by a registered temple (its WIDGET.UI). See TempleSignature.
        // (Replaced the fixed "apiclientkey" shared secret on 2026-11-19.)
        internal static bool HasClientKey(ActionExecutingContext context)
        {
            return TempleSignature.Verify(context.HttpContext) != null;
        }

        // Requires a temple signature AND a valid signed session token in x-user-id.
        // The verified user id is available via SessionTokens.CurrentUserId(HttpContext).
        public class RequireUserAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                if (!HasClientKey(context))
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Unknown client" });
                    return;
                }
                context.HttpContext.Request.Headers.TryGetValue("x-user-id", out StringValues sv);
                string? sUserID = SessionTokens.Validate(sv.Count > 0 ? sv[0] : null);
                if (sUserID == null)
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Session expired or invalid" });
                    return;
                }
                context.HttpContext.Items[SessionTokens.UserIdItemKey] = sUserID;
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // Who is an administrator ON THIS TEMPLE (2026-11-21): user ids listed in bms.conf "adminuserids"
        // (comma-separated), or a stored record with Permissions.Administrator == 1. The list lives in the temple's own
        // config, not the public sidechain, so only the temple owner can grant it, and only for their own temple.
        // (A network-wide admin vote, e.g. via a sanctuary proposal / X-SPORK, is a later design discussion.)
        public static class AdminUsers
        {
            public static bool IsAdmin(string? sUserId, int nStoredAdministratorFlag = 0)
            {
                if (String.IsNullOrEmpty(sUserId)) return false;
                if (nStoredAdministratorFlag == 1) return true;
                string sList = BMSCommon.Common.GetConfigKeyValue("adminuserids") ?? String.Empty;
                foreach (string s in sList.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (String.Equals(s.Trim(), sUserId, StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
        }

        // [RequireUser] plus: the signed-in user must be an administrator on this temple (see AdminUsers).
        // Never read from the request. Used for admin content such as videos, the timeline and attachments.
        public class RequireAdminAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                RequireUserAttribute ru = new RequireUserAttribute();
                ru.OnActionExecuting(context);
                if (context.Result != null) return;
                string? sUserID = SessionTokens.CurrentUserId(context.HttpContext);
                BMSCommon.Model.User? u = BBP.CORE.API.Utilities.QuorumUtils.GetBBPDatabaseObjects<BMSCommon.Model.User>()
                    .FirstOrDefault(a => a.id == sUserID);
                if (u == null || !AdminUsers.IsAdmin(u.id, u.Permissions?.Administrator ?? 0))
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Administrator only" });
                }
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // [RequireUser] plus: the signed-in user must be listed in bms.conf "quant_live_positions_users".
        // Until each user links their own TastyTrade login, the brokerage endpoints act on the API's own account,
        // so only its owner(s) may reach them (positions, orders, account data).
        public class RequireBrokerOwnerAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                RequireUserAttribute ru = new RequireUserAttribute();
                ru.OnActionExecuting(context);
                if (context.Result != null) return;
                string? sUserID = SessionTokens.CurrentUserId(context.HttpContext);
                if (String.IsNullOrEmpty(sUserID) || !BBP.CORE.API.Brokerage.QuantSettings.LivePositionUsers.Contains(sUserID))
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Not allowed for this user" });
                }
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

        // Requires a temple signature only (used before login: sign-up, login, password reset, public lists).
        public class RequireTempleAttribute : Attribute, IActionFilter
        {
            public void OnActionExecuting(ActionExecutingContext context)
            {
                if (!HasClientKey(context))
                {
                    context.Result = new UnauthorizedObjectResult(new { message = "Unknown client" });
                    return;
                }
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }
        }

    }
}
