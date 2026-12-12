using BBP.CORE.API.Database;
using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using NBitcoin.Crypto;
using System.Data;
using System.Text;
using static bbp.core.api.Controllers.CoreController;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BBP.CORE.API.Internal.Utils;
using static BBPAPI.DB;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;

namespace bbp.core.api.Controllers;

[ApiController]
public class RepositoryController
{

    [RequireUser]
    [HttpPost]
    [Route("api/NBitcoin/GETPUBKEY")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public BBPKeyPair GETPUBKEY([FromHeader] string body)
    {
        SigSigner sigSignerPriv = Des<SigSigner>(body);
        BBPKeyPair bkp = new BBPKeyPair();
        bkp.PrivKey = sigSignerPriv.PrivKey;
        bkp.PubKey = NBitcoin.Crypto.BBPTransaction.GetPubKeyFromPrivKey(sigSignerPriv.TestNet, sigSignerPriv.PrivKey);
        return bkp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/Repository/StoreData")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public bool StoreData([FromHeader] string body)
    {
        DatabaseQuery r1 = Deserialize<DatabaseQuery>(body);
        bool r3 = QuorumUtils.StoreDataByType(r1);
        return r3;
    }


    // NOTE - This is only Temple because we call GetUserByEmail from the front end - this can be more secure
    [RequireTemple]
    [HttpPost]
    [Route("api/repository/GetDatabaseObjects")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public dynamic GetDatabaseObjects([FromHeader] string body)
    {
        DatabaseQuery r1 = Deserialize<DatabaseQuery>(body);
        dynamic r2 = QuorumUtils.GetDatabaseObjectsByType(r1);
        return r2;
    }


    [RequireUser]
    [HttpPost]
	[Route("api/repository/GetChainDatabaseObjects")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public dynamic GetChainDatabaseObjects([FromHeader] string body)
	{
		DatabaseQuery r1 = Deserialize<DatabaseQuery>(body);
		dynamic r2 = QuorumUtils.GetDatabaseObjectsByType(r1);
        return r2;
	}


    [RequireUser]
    [HttpPost]
	[Route("api/repository/UpsertPasswordManagerRecord")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public string UpsertPasswordManagerRecord([FromHeader] string body)
	{
		// (Do not log the body: it contains password-manager entries.)
		PasswordManagerRecord r1 = Deserialize<PasswordManagerRecord>(body);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r1);
		return sResp;
	}


    [RequireAdmin]   // admin content (2026-11-20)
    [HttpPost]
    [Route("api/Repository/SaveTimeLine")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> SaveTimeLine([FromHeader] string body)
    {
        return Ser(await DB.OperationProcs.SaveTimeline(Des<Timeline>(body)));
    }


    [RequireTemple]
    [HttpPost]
    [Route("api/repository/GetWellsReport")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Well> GetWellsReport([FromHeader] string body)
    {
        List<Well> l = OperationProcs.GetWellsReport();
        return l;
    }

    [RequireTemple]
	[HttpPost]
	[Route("api/repository/GetWellsPinsReport")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public List<Pin> GetWellsPinsReport([FromHeader] string body)
	{
        List<Pin> r2 = OperationProcs.GetWellsPinsReport();
        return r2;
	}

    [RequireUser]

    [HttpPost]
    [Route("api/Repository/GetTimeLine")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Timeline> GetTimeLine([FromHeader] string body)
    {
        GetBusinessObject bo = Des<GetBusinessObject>(body);
        List<Timeline> l = DB.OperationProcs.GetTimeline(bo.TestNet, bo.ParentID);
        return l;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/Repository/GetVerseMemorizers")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<VerseMemorizer> GetVerseMemorizers([FromHeader] string body)
    {
        List<VerseMemorizer> l = DB.OperationProcs.GetVerseMemorizers();
        return l;
    }

    [RequireUser]
    [HttpPost]
	[Route("api/Repository/GetMenu")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public List<BBPMenu> GetMenu([FromHeader] string body)
	{
		List<BBPMenu> l = DB.OperationProcs.GetMenu();
        return l;
	}

    [RequireUser]
    [HttpPost]
	[Route("api/Repository/GetVideoNew")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public List<VideoNew> GetVideoNew([FromHeader] string body)
	{
		List<VideoNew> l = QuorumUtils.GetDatabaseObjects<VideoNew>("videonew");
        return l;
	}

    [RequireTemple]
    [HttpPost]
    [Route("api/User/GetUserCountByEmail")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetUserCountByEmail([FromHeader] string body)
    {
        string sEmail = Des<string>(body);
        double l = OperationProcs.GetUserCountByEmail(sEmail);
        return Ser(l);
    }

    [RequireTemple]
    [HttpPost]
    [Route("api/User/PersistUser")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> PersistUser([FromHeader] string body, [FromHeader(Name = "x-user-id")] string? sSessionToken)
    {
        // Merge on the server: the client may only change its editable fields (nickname, picture, password).
        // The stored record keeps everything else (Permissions/keys, MFA, Email2, BBPAddress, verification flags),
        // so a trimmed copy of the user from the UI can't wipe those, and a caller can't grant itself Administrator.
        User? uIn = Des<User>(body);
        if (uIn == null || String.IsNullOrEmpty(uIn.id))
        {
            return Ser(false);
        }
        string sNick = (uIn.NickName ?? String.Empty).Trim();
        // Nicknames and picture paths are shown inside other users' pages: refuse anything that could be read as HTML.
        if (!IsSafeDisplayText(sNick, 40) || !IsSafeDisplayText(uIn.BioURL, 500) || (uIn.BioURL ?? "").Any(char.IsWhiteSpace))
        {
            return Ser(false);
        }
        List<User> lAll = QuorumUtils.GetBBPDatabaseObjects<User>();
        if (sNick.Length > 0 && lAll.Any(a => a.id != uIn.id && String.Equals(a.NickName, sNick, StringComparison.OrdinalIgnoreCase)))
        {
            return Ser(false);   // nickname belongs to someone else
        }
        User? uStored = lAll.FirstOrDefault(a => a.id == uIn.id);
        if (uStored != null)
        {
            // Editing an existing account: the caller must be signed in as that account.
            if (SessionTokens.Validate(sSessionToken) != uStored.id)
            {
                return Ser(false);
            }
        }
        User uSave;
        if (uStored == null)
        {
            // New registration.
            string sEmail = (uIn.Email2 ?? String.Empty).Trim();
            if (sEmail.Length > 0 && lAll.Any(a => String.Equals(a.Email2, sEmail, StringComparison.OrdinalIgnoreCase)))
            {
                return Ser(false);   // email already registered
            }
            // Password V2: the client sends P = SHA256("BBPV2" + password); only the PBKDF2 value is stored.
            if (!PasswordVerifier.IsValidClientHash(uIn.PasswordHash))
            {
                return Ser(false);
            }
            uSave = new User
            {
                id = uIn.id,
                NickName = sNick,
                Email2 = sEmail,
                PasswordHash = PasswordVerifier.Make(uIn.PasswordHash!, uIn.id),
                BioURL = uIn.BioURL,
                Added = DateTime.Now
            };
        }
        else
        {
            uSave = uStored;
            if (sNick.Length > 0) uSave.NickName = sNick;
            if (!String.IsNullOrEmpty(uIn.BioURL)) uSave.BioURL = uIn.BioURL;
            if (!String.IsNullOrEmpty(uIn.PasswordHash))
            {
                // Password change (also how a legacy account is upgraded after an email-reset login).
                if (!PasswordVerifier.IsValidClientHash(uIn.PasswordHash))
                {
                    return Ser(false);
                }
                uSave.PasswordHash = PasswordVerifier.Make(uIn.PasswordHash, uStored.id);
            }
        }
        bool f = await OperationProcs.PersistUser(uSave);
        return Ser(f);
    }

    // True if the value is short enough and has no HTML-significant or control characters.
    private static bool IsSafeDisplayText(string? s, int nMaxLen)
    {
        if (String.IsNullOrEmpty(s)) return true;
        if (s.Length > nMaxLen) return false;
        if (s.IndexOfAny(new[] { '<', '>', '"', '\'', '&', '`' }) >= 0) return false;
        return !s.Any(char.IsControl);
    }

    // What a signed-in user's own screens need. Leaves out PasswordHash, MFA, ERC20Signature and derived keys.
    private static User ToSelfView(User a)
    {
        User v = new User
        {
            id = a.id,
            NickName = a.NickName,
            BioURL = a.BioURL,
            Email2 = a.Email2,
            Added = a.Added,
            Updated = a.Updated,
            LastSeen = a.LastSeen,
            EmailAddressVerified = a.EmailAddressVerified,
            LoggedIn = a.LoggedIn
        };
        // Administrator on this temple: bms.conf "adminuserids" or the stored flag (see APIAuthorizer AdminUsers).
        v.Permissions.Administrator = AdminUsers.IsAdmin(a.id, a.Permissions?.Administrator ?? 0) ? 1 : 0;
        v.Permissions.PowerUser = a.Permissions?.PowerUser ?? 0;
        v.Permissions.Representative = a.Permissions?.Representative ?? 0;
        v.Permissions.SessionID = a.Permissions?.SessionID ?? String.Empty;
        return v;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/Proposal/gobject_serialize")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> gobject_serialize([FromHeader] string body)
    {
        Proposal u = Des<Proposal>(body);
        DACResult dr =  await BBPAPI.GovernanceProposal.gobject_serialize(u);
        return SerHex(dr);
    }

    [RequireUser]
    [HttpPost]
	[Route("api/User/SetPresence")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public async Task<string> SetPresence([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
	{
		Presence p = Des<Presence>(body);
		p.UserId = SessionTokens.CallerId(sTok);   // you can only mark yourself as present
        List<User> usr = QuorumUtils.GetBBPDatabaseObjects<User>();
        usr = usr.Where(a => a.id == p.UserId).ToList();
        if (usr.Count == 1)
        {
            usr[0].LastSeen = DateTime.Now;
            List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<User>(usr);
            await CoreController.InsertChainObjectsInternal(co01);
        }
		return Ser(true);
	}

    [RequireUser]
    [HttpPost]
	[Route("api/NBitcoin/GetPublicKeyFromPrivateKey")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public string GetPublicKeyFromPrivateKey([FromHeader] string body)
	{
      	SigSigner sigSignerPriv = Des<SigSigner>(body);
		sigSignerPriv.PubKey = NBitcoin.Crypto.BBPTransaction.GetPubKeyFromPrivKey(sigSignerPriv.TestNet, sigSignerPriv.PrivKey);
        return SerHex(sigSignerPriv);
	}

    [RequireUser]
    [HttpPost]
	[Route("api/NBitcoin/SignMessage")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public string SignMessage([FromHeader] string body)
	{
		SigSigner s = Des<SigSigner>(body);
        s.Signature = ERCUtilities.SignMessage(s.TestNet, s.PrivKey, s.Message);
		return Ser(s);
	}

    [RequireUser]
    [HttpPost]
	[Route("api/NBitcoin/VerifySignature")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public string VerifySignature([FromHeader] string body)
	{
		SigSigner s = Des<SigSigner>(body);
        s.Valid = ERCUtilities.VerifySignature(s.TestNet, s.PubKey, s.Message, s.Signature);
        return Ser(s);
	}

    [RequireUser]
    [HttpPost]
	[Route("api/NBitcoin/QueryAddressBalance")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public string QueryAddressBalance([FromHeader] string body)
	{
		SigSigner s = Des<SigSigner>(body);
        double nBal = WebRPC.QueryAddressBalanceNewMethod(s.TestNet, s.PubKey);
     	return Ser(nBal);
	}

    [RequireUser]
    [HttpPost]
	[Route("api/NBitcoin/DeriveKey")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public BBPKeyPair DeriveKey([FromHeader] string body)
	{
		SigSigner s = Des<SigSigner>(body);
        BBPKeyPair p = ERCUtilities.DeriveKey(s.TestNet, s.Message);
        return p;
	}




    [RequireAdmin]   // admin content (2026-11-20)
    [HttpPost]
    [Route("api/Repository/StoreAttachment")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> StoreAttachment([FromHeader] string body)
    {
        Attachment f = Des<Attachment>(body);
        bool l = await DB.OperationProcs.StoreAttachment(f);
        return Ser(l);
    }

    // ---- Email verification (replaces api/Repository/UpdateUserEmailAddressAsVerified, removed 2026-11-17,
    //      which marked any user id as verified with no proof). ----
    // The link is signed (HMAC-SHA256 of uid|email|expiry with bms.conf "emailverifykey") and expires in 24 hours.
    // Changing the email address invalidates outstanding links. Nothing is stored for pending verifications.

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> mVerifySent = new();

    private static string SignEmailVerification(string sUserID, string sEmail, long nExpires, string sKey)
    {
        using var h = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(sKey));
        byte[] mac = h.ComputeHash(Encoding.UTF8.GetBytes(sUserID + "|" + (sEmail ?? String.Empty).Trim().ToLowerInvariant() + "|" + nExpires.ToString()));
        return Convert.ToHexString(mac);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/user/SendVerificationEmail")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string SendVerificationEmail([FromHeader(Name = "x-user-id")] string sSessionToken)
    {
        string? sUserID = SessionTokens.Validate(sSessionToken);   // already checked by [RequireUser]
        if (sUserID == null)
        {
            return Ser(false);
        }
        string sKey = BMSCommon.Common.GetConfigKeyValue("emailverifykey");
        string sApiUrl = BMSCommon.Common.GetConfigKeyValue("apipublicurl");
        if (String.IsNullOrEmpty(sKey) || String.IsNullOrEmpty(sApiUrl))
        {
            BMSCommon.Common.Log("SendVerificationEmail::emailverifykey or apipublicurl missing from bms.conf.");
            return Ser(false);
        }
        User? u = QuorumUtils.GetBBPDatabaseObjects<User>().FirstOrDefault(a => a.id == sUserID);
        if (u == null || String.IsNullOrEmpty(u.Email2))
        {
            return Ser(false);
        }
        if (u.EmailAddressVerified == 1)
        {
            return Ser(true);
        }
        // At most one email per user every 5 minutes.
        long nNow = BMSCommon.Common.UnixTimestamp();
        if (mVerifySent.TryGetValue(u.id, out long nLast) && nNow - nLast < 300)
        {
            return Ser(true);
        }
        mVerifySent[u.id] = nNow;

        long nExpires = nNow + (60 * 60 * 24);
        string sSig = SignEmailVerification(u.id, u.Email2, nExpires, sKey);
        string sURL = sApiUrl.TrimEnd('/') + "/api/user/VerifyEmail?uid=" + Uri.EscapeDataString(u.id)
            + "&exp=" + nExpires.ToString() + "&sig=" + sSig;

        BBPOutboundEmail mm = new BBPOutboundEmail();
        mm.To.Add(u.Email2);
        mm.From = "contact@biblepay.org";
        mm.Subject = "E-Mail Verification";
        mm.Body = "<br>Dear " + System.Net.WebUtility.HtmlEncode(u.NickName) + ", <br><br>Please verify your e-mail address <a href='" + sURL
            + "'>by clicking here.</a><br><br>This link expires in 24 hours.<br><br>Thank you for using BiblePay!";
        mm.IsBodyHTML = true;
        DACResult r = BBP.CORE.API.Email.SendMail(mm);
        if (!r.Result)
        {
            BMSCommon.Common.Log("SendVerificationEmail::send failed::" + r.Error);
            return Ser(false);
        }
        return Ser(true);
    }

    // Opened directly from the email link (plain browser GET, no app headers).
    [HttpGet]
    [Route("api/user/VerifyEmail")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> VerifyEmail([FromQuery] string uid, [FromQuery] long exp, [FromQuery] string sig)
    {
        bool fOK = false;
        string sKey = BMSCommon.Common.GetConfigKeyValue("emailverifykey");
        if (!String.IsNullOrEmpty(sKey) && !String.IsNullOrEmpty(uid) && !String.IsNullOrEmpty(sig)
            && exp > BMSCommon.Common.UnixTimestamp())
        {
            User? u = QuorumUtils.GetBBPDatabaseObjects<User>().FirstOrDefault(a => a.id == uid);
            if (u != null && !String.IsNullOrEmpty(u.Email2))
            {
                byte[] bExpected = Encoding.ASCII.GetBytes(SignEmailVerification(u.id, u.Email2, exp, sKey));
                byte[] bGiven = Encoding.ASCII.GetBytes(sig.ToUpperInvariant());
                if (System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(bExpected, bGiven))
                {
                    fOK = u.EmailAddressVerified == 1 || await DB.OperationProcs.UpdateUserEmailAddressVerified(u.id);
                }
            }
        }
        string sMsg = fOK
            ? "Thank you! Your e-mail address is verified."
            : "Sorry, this verification link is invalid or has expired. Please request a new one from My Profile.";
        string sHtml = "<!doctype html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>"
            + "<title>BiblePay E-Mail Verification</title></head>"
            + "<body style='font-family:sans-serif;max-width:560px;margin:60px auto;padding:0 16px'>"
            + "<h2>BiblePay</h2><p>" + sMsg + "</p>"
            + "<p><a href='https://unchained.biblepay.org/'>Return to BiblePay Unchained</a></p></body></html>";
        return new ContentResult { Content = sHtml, ContentType = "text/html", StatusCode = 200 };
    }


    [RequireUser]
    [HttpPost]
    [Route("api/Repository/GetArticles")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Article> GetArticles([FromHeader] string body)
    {
        string f = Des<string>(body);
        var v = DB.OperationProcs.GetArticles(f);
        return v;
    }


    // Password reset, done entirely on the server (the UI used to download the user table to find the email).
    // The temporary password is id|timestamp encrypted with the secret "passwordresetkey" from bms.conf;
    // AuthenticateUser2 accepts it for 30 minutes. Always answers true so it doesn't reveal which emails exist.
    [RequireTemple]
    [HttpPost]
    [Route("api/user/RequestPasswordReset")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string RequestPasswordReset([FromHeader] string body)
    {
        BearerToken bt = Deserialize<BearerToken>(body);
        string sEmail = (bt?.EmailAddress ?? String.Empty).Trim();
        if (sEmail.Length == 0)
        {
            return Ser(true);
        }
        string sResetKey = BMSCommon.Common.GetConfigKeyValue("passwordresetkey");
        if (String.IsNullOrEmpty(sResetKey))
        {
            BMSCommon.Common.Log("RequestPasswordReset::passwordresetkey is missing from bms.conf; reset disabled.");
            return Ser(false);
        }
        User? u = QuorumUtils.GetBBPDatabaseObjects<User>()
            .FirstOrDefault(a => String.Equals(a.Email2, sEmail, StringComparison.OrdinalIgnoreCase));
        if (u == null)
        {
            return Ser(true);
        }
        string sTemp = BMSCommon.Common.ByteArrayToHexString(Encoding.ASCII.GetBytes(
            Encryption.EncryptAES256(u.id + "|" + BMSCommon.Common.UnixTimestamp().ToString(), sResetKey)));

        BBPOutboundEmail mm = new BBPOutboundEmail();
        mm.To.Add(u.Email2);
        mm.From = "contact@biblepay.org";
        mm.Subject = "Password Reset Request";
        mm.Body = "Dear " + u.NickName + ", <br><br><br><br>Your temporary password is <b>" + sTemp
            + "</b><br><br><br>This password expires in 30 minutes.<br><br>Thank you for using BIBLEPAY.";
        mm.IsBodyHTML = true;
        DACResult r = BBP.CORE.API.Email.SendMail(mm);
        if (!r.Result)
        {
            BMSCommon.Common.Log("RequestPasswordReset::send failed::" + r.Error);
        }
        return Ser(true);
    }

    // api/user/GetUserByNickName and api/user/GetUserByNickNameOrEmail were removed (2026-11-17):
    // they returned a full User record (password hash, MFA, keys) for any email, nickname or user id,
    // and nothing in BBP.WIDGET.UI calls them.

    [RequireTemple]
    [HttpPost]
    [Route("api/user/GetUserBySession")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public User? GetUserBySession([FromHeader] string body)
    {
        // SessionID must be a valid signed session token (a bare user id no longer works).
        BearerToken bt = Deserialize<BearerToken>(body);
        string? sUserID = SessionTokens.Validate(bt?.SessionID);
        if (sUserID == null)
        {
            return null;
        }
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        u = u.Where(a => a.id == sUserID).ToList();
        if (u.Count > 0)
        {
            User v = ToSelfView(u[0]);
            v.Permissions.SessionID = bt!.SessionID;
            v.LoggedIn = true;
            return v;
        }
        else
        {
            return null;
        }
    }

    [RequireTemple]
    [HttpPost]
    [Route("api/user/GetActiveUsers")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetActiveUsers([FromHeader] string body)
    {
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        u = u.Where(a => a.LastSeen > DateTime.Now.AddDays(-365) || a.Updated > DateTime.Now.AddDays(-365)).ToList();
        // Public directory: copy only the fields the UI displays (allowlist).
        // Never return the stored User objects: they hold PasswordHash, MFA, Email2 and Permissions (ERC20Signature, keys).
        List<User> lPublic = u.Select(a => new User
        {
            id = a.id,
            NickName = a.NickName,
            BioURL = a.BioURL
        }).ToList();
        return SerHex(lPublic);
    }

    // Replaces api/user/GetCachedUsers (removed 2026-11-17), which returned every user with password hashes and keys.
    // Answers the registration form's "is this email / nickname taken?" question server-side.
    [RequireTemple]
    [HttpPost]
    [Route("api/user/CheckRegistration")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string CheckRegistration([FromHeader] string body)
    {
        BearerToken bt = Deserialize<BearerToken>(body);
        string sEmail = (bt?.EmailAddress ?? String.Empty).Trim();
        string sNick = (bt?.NickName ?? String.Empty).Trim();
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        var r = new
        {
            EmailTaken = sEmail.Length > 0 && u.Any(a => String.Equals(a.Email2, sEmail, StringComparison.OrdinalIgnoreCase)),
            NickTaken = sNick.Length > 0 && u.Any(a => String.Equals(a.NickName, sNick, StringComparison.OrdinalIgnoreCase))
        };
        return SerHex(r);
    }


    [RequireTemple]
    [HttpPost]
    [Route("api/user/AuthenticateUser")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public User? AuthenticateUser([FromHeader] string body)
    {
        BearerToken bt = Deserialize<BearerToken>(body);
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        u = u.Where(a => a.Email2.ToLower() == bt.EmailAddress.ToLower()).ToList();
        if (u.Count == 0)
        {
            return null;
        }
        // Verify the password (V2: the client sends P = SHA256("BBPV2" + password); see PasswordVerifier).
        // Legacy SHA256(password) records can't log in here; they must reset by email (AuthenticateUser2 handles reset keys).
        User myU = u[0];
        bool fHashMatches = PasswordVerifier.Verify(bt.PasswordHash, myU.id, myU.PasswordHash);
        if (fHashMatches)
        {
            string sToken = SessionTokens.Issue(myU.id);
            if (sToken == String.Empty)
            {
                return null;   // sessionkey not configured
            }
            // Return only what the UI needs (no password hash, MFA, signature or keys).
            User v = ToSelfView(myU);
            v.Permissions.SessionID = sToken;
            v.LoggedIn = true;
            return v;
        }
        return null;
    }



    // Returned (as Permissions.SessionID with LoggedIn = false) when an account still has a legacy password hash.
    // WIDGET.UI's login page shows "please reset your password" for it.
    public const string PasswordResetRequired = "PASSWORD_RESET_REQUIRED";

    [RequireTemple]
    [HttpPost]
    [Route("api/user/AuthenticateUser2")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> AuthenticateUser2([FromHeader] string body)
    {
        BearerToken bt = Deserialize<BearerToken>(body);
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        u = u.Where(a => a.Email2.ToLower() == bt.EmailAddress.ToLower()).ToList();
        if (u.Count == 0)
        {
            return null;
        }
        // Verify the password.
        User myU = u[0];
        bool fAltHash = false;
        if (bt.HexGuid.Length == 128)
        {
            byte[] r123 = BMSCommon.Common.StringToByteArr(bt.HexGuid);
            string sEnc = System.Text.Encoding.Default.GetString(r123);

            string sResetKey = BMSCommon.Common.GetConfigKeyValue("passwordresetkey");
            string sDec = String.IsNullOrEmpty(sResetKey) ? String.Empty : Encryption.DecryptAES256(sEnc, sResetKey);
            if (sDec.Length > 10)
            {
                double nTS = BMSCommon.Common.GetElementDouble(sDec, 1, "|");
                string sUID = BMSCommon.Common.GetElement(sDec, 0, "|");
                double nElapsed = BMSCommon.Common.UnixTimestamp() - nTS;
                if (nElapsed < (60 * 30))
                {
                    if (sUID == myU.id)
                    {
                        fAltHash = true;
                    }
                }
            }
        }

        // Password check (V2, 2026-11-21). The emailed reset key always works (it proves access to the mailbox).
        // Otherwise the stored value must be V2 and match P = SHA256("BBPV2" + password). A legacy record (bare
        // SHA256(password), public in the sidechain history) is never accepted: the caller is told to reset by email.
        if (!fAltHash && !PasswordVerifier.IsV2(myU.PasswordHash))
        {
            User r = new User();
            r.LoggedIn = false;
            r.Permissions.SessionID = PasswordResetRequired;
            return SerHex(r);
        }
        bool fHashMatches = fAltHash || PasswordVerifier.Verify(bt.PasswordHash, myU.id, myU.PasswordHash);
        if (fHashMatches)
        {
            string sToken = SessionTokens.Issue(myU.id);
            if (sToken == String.Empty)
            {
                return null;   // sessionkey not configured
            }
            // set Last Seen
            myU.LoggedIn = true;
            myU.LastSeen = DateTime.Now;
            bool f = await OperationProcs.PersistUser(myU);

            // Return only what the UI needs (no password hash, MFA, signature or keys).
            User v = ToSelfView(myU);
            v.Permissions.SessionID = sToken;
            v.LoggedIn = true;
            return SerHex(v);
        }
        return null;
    }

    // api/repository/GetDataTable was removed: it ran "Select * from " + caller-supplied table name
    // as sa (SQL injection). Its only caller was a test method in BBP.BMS.WEB.

}
