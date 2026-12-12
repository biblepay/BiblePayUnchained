using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BMSCommon;
using BMSCommon.Model;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Data.SqlClient;
using static BBPAPI.DB;
using static BMSCommon.Encryption;

namespace BBPAPI
{
    // ---- Per-account native BBP wallet (2026-11-22) ----
    // The one custodial wallet Rob chose to keep: for paying at the future BBP storefront and, later, CDN egress fees.
    // The key is derived from the foundation's native private key (bms.conf "foundationprivkey") and the signed-in
    // user's id (verified by [RequireUser] from the session token), never from anything the request body says - so one
    // user can never spend another user's wallet. The "BBPNATIVEWALLET|" prefix keeps these keys distinct from the
    // bridge deposit keys (BridgeDeposits.cs), whose coins are auto-bridged and swept.
    // If foundationprivkey is ever rotated, every user's wallet must be moved first (see the rotation checklist).
    internal static class NativeWallet
    {
        private const decimal NetworkFee = 0.001m;     // BBPTransaction.PrepareFundingTransaction's fixed fee
        private static bool mTableReady = false;

        public static bool IsEnabled()
        {
            return !String.IsNullOrEmpty(BMSCommon.Common.GetConfigKeyValue("foundationprivkey"));
        }

        public static BBPKeyPair DeriveWalletKey(string sUserId)
        {
            string sSeed = "BBPNATIVEWALLET|" + BMSCommon.Common.GetConfigKeyValue("foundationprivkey") + "|" + sUserId.ToLowerInvariant();
            return Ethereum.DeriveAltcoinKey("biblepay", GetSha256HashI(sSeed));
        }

        private static void EnsureTable()
        {
            if (mTableReady) return;
            SQLDatabase0.ExecuteNonQuery(new SqlCommand(
                "IF OBJECT_ID('NativeWalletTx','U') IS NULL CREATE TABLE NativeWalletTx (ID int IDENTITY(1,1) PRIMARY KEY, " +
                "UserID varchar(80), Type varchar(20), Amount float, ToAddress varchar(64), TXID varchar(100), Status varchar(20), " +
                "Note varchar(400), Added datetime);"), "");
            // Widen UserID if the table was created with the first (too short) definition.
            SQLDatabase0.ExecuteNonQuery(new SqlCommand(
                "IF COL_LENGTH('NativeWalletTx','UserID') < 400 ALTER TABLE NativeWalletTx ALTER COLUMN UserID varchar(400);"), "");
            mTableReady = true;
        }

        private static void Record(string sUserId, string sType, double nAmount, string sTo, string sTxid, string sStatus, string sNote)
        {
            EnsureTable();
            var c = new SqlCommand("Insert into NativeWalletTx (UserID, Type, Amount, ToAddress, TXID, Status, Note, Added) " +
                "values (@u, @t, @a, @to, @tx, @s, @n, getdate());");
            c.Parameters.AddWithValue("@u", sUserId);
            c.Parameters.AddWithValue("@t", sType);
            c.Parameters.AddWithValue("@a", nAmount);
            c.Parameters.AddWithValue("@to", sTo ?? String.Empty);
            c.Parameters.AddWithValue("@tx", sTxid ?? String.Empty);
            c.Parameters.AddWithValue("@s", sStatus);
            c.Parameters.AddWithValue("@n", (sNote ?? String.Empty).Length > 400 ? sNote!.Substring(0, 400) : (sNote ?? String.Empty));
            try
            {
                SQLDatabase0.ExecuteNonQueryThrowError(c, "");   // the plain ExecuteNonQuery hides errors
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("NativeWallet.Record failed (" + sType + " " + sTxid + "): " + ex.Message);
            }
        }

        // Send from the user's wallet. Returns the native txid or an error.
        public static async Task<DACResult> Send(string sUserId, string sToAddress, double nAmount)
        {
            DACResult r = new DACResult();
            if (String.IsNullOrEmpty(sUserId)) { r.Error = "Please log in."; return r; }
            if (double.IsNaN(nAmount) || double.IsInfinity(nAmount) || nAmount <= 0) { r.Error = "Amount must be greater than zero."; return r; }
            sToAddress = (sToAddress ?? String.Empty).Trim();
            if (!WebRPC.ValidateBiblepayAddress(false, sToAddress)) { r.Error = "Invalid BBP address."; return r; }
            BBPKeyPair k = DeriveWalletKey(sUserId);
            r = await SendFromKey(k, sToAddress, nAmount, null);
            Record(sUserId, "SEND", nAmount, sToAddress, r.TXID, String.IsNullOrEmpty(r.Error) ? "SENT" : "FAILED", r.Error);
            return r;
        }

        // One-time move (2026-11-22, keep for about 6 months): everything in the user's old signature-derived native
        // wallet goes to their new per-account wallet. The destination is computed here, never taken from the request.
        public static async Task<DACResult> MoveLegacyFunds(string sUserId, Order oSession)
        {
            DACResult r = new DACResult();
            if (String.IsNullOrEmpty(sUserId)) { r.Error = "Please log in."; return r; }
            BBPKeyPair kOld = Sanctuary.GetUserKeyPairNativeBBP(oSession);
            if (String.IsNullOrEmpty(kOld.PrivKey)) { r.Error = "Connect MetaMask first: your old wallet is found through its signature."; return r; }
            BBPKeyPair kNew = DeriveWalletKey(sUserId);
            if (kOld.PubKey == kNew.PubKey) { r.Error = "Nothing to move."; return r; }

            // Spend every coin worth more than the fee (dust is left behind; it cannot pay for itself).
            string sUtxoJson = WebRPC.GetAddressUTXOs(false, kOld.PubKey);
            JArray aAll = String.IsNullOrEmpty(sUtxoJson) ? new JArray() : JArray.Parse(sUtxoJson);
            JArray aUse = new JArray();
            decimal nTotal = 0;
            foreach (JToken u in aAll)
            {
                decimal.TryParse(u["satoshis"]?.ToString() ?? "0", System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal nBBP);   // whole BBP, see GetAddressUTXOs
                if (nBBP <= NetworkFee * 10) continue;
                aUse.Add(u);
                nTotal += nBBP;
            }
            decimal nSend = nTotal - NetworkFee;
            if (aUse.Count == 0 || nSend <= 0) { r.Error = "Your old wallet " + kOld.PubKey + " is already empty."; return r; }
            r = await SendFromKey(kOld, kNew.PubKey, (double)nSend, aUse.ToString());
            Record(sUserId, "MOVE_LEGACY", (double)nSend, kNew.PubKey, r.TXID, String.IsNullOrEmpty(r.Error) ? "SENT" : "FAILED",
                "from " + kOld.PubKey + " " + r.Error);
            return r;
        }

        private static async Task<DACResult> SendFromKey(BBPKeyPair k, string sTo, double nAmount, string? sUtxoJson)
        {
            DACResult r = new DACResult();
            string sData = sUtxoJson ?? WebRPC.GetAddressUTXOs(false, k.PubKey);
            NBitcoin.Crypto.BBPTransaction.PrepareFundingTransaction(false, nAmount, sTo, k.PrivKey, String.Empty, sData,
                out string sErr, out string sHex, out string sPreTxid);
            if (!String.IsNullOrEmpty(sErr)) { r.Error = sErr; return r; }
            return await WebRPC.SendRawTx(false, sHex, sPreTxid);
        }

        // ---- Activity for the wallet screen ----
        public class ActivityRow
        {
            public DateTime Date { get; set; }
            public string Type { get; set; } = String.Empty;
            public double Amount { get; set; }
            public string Status { get; set; } = String.Empty;
            public string TXID { get; set; } = String.Empty;
        }

        // The wallet's own history straight from the node's address index (getaddressdeltas + getaddressmempool): every
        // coin in and out, including coins sent from outside the site. One row per transaction, net amount for this
        // address (a send's amount includes its network fee). Rows logged in NativeWalletTx add the destination label.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> mHeightTime = new();

        public static List<ActivityRow> GetChainHistory(string sAddress, string sUserId, int nMax = 50)
        {
            List<ActivityRow> l = new List<ActivityRow>();
            NBitcoin.RPC.RPCClient? n = WebRPC.GetRPCClient(false);
            if (n == null || String.IsNullOrEmpty(sAddress)) return l;
            var p = new JObject { ["addresses"] = new JArray(sAddress) };
            Dictionary<string, (long nSats, int nHeight)> dTx = new Dictionary<string, (long, int)>();
            try
            {
                foreach (JToken d in (n.SendCommand("getaddressdeltas", p).Result as JArray) ?? new JArray())
                {
                    string sTxid = d["txid"]?.ToString() ?? String.Empty;
                    long nS = (long)(d["satoshis"] ?? 0);
                    int nH = (int)(d["height"] ?? 0);
                    dTx[sTxid] = dTx.TryGetValue(sTxid, out var v) ? (v.nSats + nS, Math.Max(v.nHeight, nH)) : (nS, nH);
                }
                foreach (JToken d in (n.SendCommand("getaddressmempool", p).Result as JArray) ?? new JArray())
                {
                    string sTxid = d["txid"]?.ToString() ?? String.Empty;
                    long nS = (long)(d["satoshis"] ?? 0);
                    dTx[sTxid] = dTx.TryGetValue(sTxid, out var v) ? (v.nSats + nS, v.nHeight) : (nS, 0);
                }
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("NativeWallet.GetChainHistory " + ex.Message);
                return l;
            }

            // Destination labels from our own log.
            Dictionary<string, string> dLabel = new Dictionary<string, string>();
            EnsureTable();
            var q = new SqlCommand("Select top 200 Type, ToAddress, TXID from NativeWalletTx where UserID=@u;");
            q.Parameters.AddWithValue("@u", sUserId);
            foreach (DataRow r in SQLDatabase0.GetDataTable(q).Rows)
            {
                string sT = r["TXID"].ToString() ?? String.Empty;
                if (sT != String.Empty) dLabel[sT] = r["Type"].ToString() == "MOVE_LEGACY" ? "Moved old wallet funds in" : "Sent to " + r["ToAddress"];
            }

            foreach (var kv in dTx.OrderByDescending(a => a.Value.nHeight == 0 ? int.MaxValue : a.Value.nHeight).Take(nMax))
            {
                if (kv.Value.nSats == 0) continue;
                bool fIn = kv.Value.nSats > 0;
                string sType = dLabel.TryGetValue(kv.Key, out string? sL) ? sL : (fIn ? "Received" : "Sent");
                l.Add(new ActivityRow
                {
                    Date = kv.Value.nHeight == 0 ? DateTime.Now : BlockTime(n, kv.Value.nHeight),
                    Type = sType,
                    Amount = Math.Abs(kv.Value.nSats) / 100000000.0,
                    Status = kv.Value.nHeight == 0 ? "PENDING" : "CONFIRMED",
                    TXID = kv.Key
                });
            }
            return l;
        }

        private static DateTime BlockTime(NBitcoin.RPC.RPCClient n, int nHeight)
        {
            if (mHeightTime.TryGetValue(nHeight, out DateTime dt)) return dt;
            try
            {
                string sHash = n.SendCommand("getblockhash", nHeight).Result.ToString();
                long nTime = (long)(n.SendCommand("getblockheader", sHash).Result["time"] ?? 0);
                dt = DateTimeOffset.FromUnixTimeSeconds(nTime).LocalDateTime;
                mHeightTime[nHeight] = dt;
                return dt;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        // The wallet's on-chain history (by the signed-in user id) plus bridge activity (by their MetaMask address), newest first.
        public static List<ActivityRow> GetActivity(string sUserId, string sMetaMask, int nMax = 50)
        {
            List<ActivityRow> l = new List<ActivityRow>();
            if (!String.IsNullOrEmpty(sUserId) && IsEnabled())
            {
                l.AddRange(GetChainHistory(DeriveWalletKey(sUserId).PubKey, sUserId, nMax));
            }
            if (BridgeDeposits.IsMetaMaskAddress(sMetaMask))
            {
                string sMM = sMetaMask.ToLowerInvariant();
                var q2 = new SqlCommand("IF OBJECT_ID('BridgeDepositTx','U') IS NOT NULL Select top 50 Added, Amount, Status, PayoutTXID from BridgeDepositTx where MetaMask=@m order by Added desc;");
                q2.Parameters.AddWithValue("@m", sMM);
                foreach (DataRow r in SQLDatabase0.GetDataTable(q2).Rows)
                {
                    string sStatus = r["Status"].ToString() == "SWEPT" ? "PAID" : r["Status"].ToString() ?? String.Empty;
                    l.Add(Row(r["Added"], "Bridge: native to BEP-20", r["Amount"], sStatus, r["PayoutTXID"]));
                }
                var q3 = new SqlCommand("IF OBJECT_ID('BridgeClaim','U') IS NOT NULL Select top 50 Added, Amount, Status, NativeTXID, NativeAddress from BridgeClaim where Sender=@m order by Added desc;");
                q3.Parameters.AddWithValue("@m", sMM);
                foreach (DataRow r in SQLDatabase0.GetDataTable(q3).Rows)
                {
                    l.Add(Row(r["Added"], "Bridge: BEP-20 to native " + r["NativeAddress"], r["Amount"], r["Status"], r["NativeTXID"]));
                }
            }
            return l.OrderByDescending(a => a.Date).Take(nMax).ToList();
        }

        private static ActivityRow Row(object oDate, string sType, object oAmount, object oStatus, object oTxid)
        {
            return new ActivityRow
            {
                Date = oDate is DateTime d ? d : DateTime.MinValue,
                Type = sType,
                Amount = BMSCommon.Common.GetDouble(oAmount?.ToString() ?? "0"),
                Status = oStatus?.ToString() ?? String.Empty,
                TXID = oTxid?.ToString() ?? String.Empty
            };
        }
    }
}
