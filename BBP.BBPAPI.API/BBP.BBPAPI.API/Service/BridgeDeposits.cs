using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BMSCommon;
using BMSCommon.Model;
using bbp.core.api.Controllers;
using static BBPAPI.DB;
using static BMSCommon.Encryption;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Numerics;

namespace BBPAPI
{
    // ---- Bridge native BBP -> BEP-20 with per-user deposit addresses (2026-11-22) ----
    // Every MetaMask address gets its own native BBP deposit address. Whatever arrives there can only belong to that
    // MetaMask, so there is nothing to "claim", no race, and it works for exchange withdrawals (BitMart) that cannot add
    // a payload. Flow for each deposit (a UTXO on a deposit address):
    //   1. wait until it is locked (InstantSend, ChainLock or 1 confirmation: WebRPC.IsTransactionLocked);
    //   2. record it in BridgeDepositTx (primary key txid:vout, so it is paid once only);
    //   3. pay the same amount of BEP-20 BBP from the foundation to the MetaMask address;
    //   4. sweep the deposit to the foundation's native address (refills the float that pays BEP-20 -> native).
    // Deposit keys are derived from the foundation's native private key (bms.conf "foundationprivkey") and the MetaMask
    // address, so they can always be re-derived. If foundationprivkey is ever rotated, sweep all deposit addresses first.
    // Runs only on a server that has the foundation keys (the decentralized temples do not).
    internal static class BridgeDeposits
    {
        public const double MinDeposit = 1.0;          // smaller deposits are left for manual settlement
        private const decimal SweepFee = 0.001m;       // BBPTransaction.PrepareFundingTransaction's fixed fee
        private static bool mTablesReady = false;

        public static bool IsEnabled()
        {
            return !String.IsNullOrEmpty(BMSCommon.Common.GetConfigKeyValue("foundationprivkey"))
                && !String.IsNullOrEmpty(BMSCommon.Common.GetConfigKeyValue("ERC20PrivKey"));
        }

        public static bool IsMetaMaskAddress(string? s)
        {
            return !String.IsNullOrEmpty(s) && System.Text.RegularExpressions.Regex.IsMatch(s, "^0x[0-9a-fA-F]{40}$");
        }

        private static BBPKeyPair DeriveDepositKey(string sMetaMask)
        {
            string sSeed = "BBPBRIDGEDEPOSIT|" + BMSCommon.Common.GetConfigKeyValue("foundationprivkey") + "|" + sMetaMask.ToLowerInvariant();
            return Ethereum.DeriveAltcoinKey("biblepay", BMSCommon.Encryption.GetSha256HashI(sSeed));
        }

        private static void EnsureTables()
        {
            if (mTablesReady) return;
            SQLDatabase0.ExecuteNonQuery(new SqlCommand(
                "IF OBJECT_ID('BridgeDepositAddress','U') IS NULL CREATE TABLE BridgeDepositAddress (MetaMask varchar(64) NOT NULL PRIMARY KEY, " +
                "DepositAddress varchar(64) NOT NULL, Added datetime);"), "");
            SQLDatabase0.ExecuteNonQuery(new SqlCommand(
                "IF OBJECT_ID('BridgeDepositTx','U') IS NULL CREATE TABLE BridgeDepositTx (DepositID varchar(100) NOT NULL PRIMARY KEY, " +
                "MetaMask varchar(64), DepositAddress varchar(64), Amount float, Status varchar(20), PayoutTXID varchar(100), " +
                "SweepTXID varchar(100), Note varchar(400), Added datetime, Updated datetime);"), "");
            mTablesReady = true;
        }

        // The user's deposit address (created and recorded on first use).
        public static string GetDepositAddress(string sMetaMask)
        {
            EnsureTables();
            string sMM = sMetaMask.ToLowerInvariant();
            BBPKeyPair k = DeriveDepositKey(sMM);
            var ins = new SqlCommand("IF NOT EXISTS (Select 1 from BridgeDepositAddress where MetaMask=@m) " +
                "Insert into BridgeDepositAddress (MetaMask, DepositAddress, Added) values (@m, @a, getdate());");
            ins.Parameters.AddWithValue("@m", sMM);
            ins.Parameters.AddWithValue("@a", k.PubKey);
            SQLDatabase0.ExecuteNonQuery(ins, "");
            return k.PubKey;
        }

        // Background job (QuorumUtils.Looper): scan every deposit address at most every 30 seconds.
        private static DateTime mLastScan = DateTime.MinValue;   // in memory: NVRAM logs a line on every reset

        public static async Task ProcessAll()
        {
            if (!IsEnabled()) return;
            await CheckFloat();
            if ((DateTime.Now - mLastScan).TotalSeconds < 30) return;
            mLastScan = DateTime.Now;
            EnsureTables();
            DataTable dt = SQLDatabase0.GetDataTable(new SqlCommand("Select MetaMask from BridgeDepositAddress;"));
            foreach (DataRow r in dt.Rows)
            {
                try
                {
                    await ProcessOne(r["MetaMask"].ToString() ?? String.Empty);
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("BridgeDeposits::ProcessAll " + ex.Message);
                }
            }
        }

        // ---- Bridge float alert (2026-11-22) ----
        // Checked hourly; emails at most once a day while either side of the float is low:
        //   BEP-20 BBP at the foundation (pays native -> BEP-20), native BBP at the foundation (pays BEP-20 -> native),
        //   and BNB at the foundation (gas for every BEP-20 payout).
        // bms.conf (optional): bridgefloatalert = BBP threshold for each side (default 1,000,000),
        //   bridgegasalert = BNB threshold (default 0.01), alertemail = recipient (default rob@biblepay.org).
        private static DateTime mLastFloatCheck = DateTime.MinValue;
        private const string FloatEmailLatchKey = "BridgeFloatEmailSent";

        private static double ConfigDouble(string sKey, double nDefault)
        {
            double n = BMSCommon.Common.GetDouble(BMSCommon.Common.GetConfigKeyValue(sKey));
            return n > 0 ? n : nDefault;
        }

        public static async Task CheckFloat()
        {
            if ((DateTime.Now - mLastFloatCheck).TotalHours < 1) return;
            mLastFloatCheck = DateTime.Now;
            try
            {
                double nThreshold = ConfigDouble("bridgefloatalert", 1000000);
                double nGasThreshold = ConfigDouble("bridgegasalert", 0.01);
                BBPKeyPair kFoundation = Ethereum.GetFoundationERC20KeyPair();
                OrderResult orBEP20 = await Ethereum.GetERC20BalanceBSC(kFoundation, "BBP");
                OrderResult orBNB = await Ethereum.GetBSCNativeBalance(kFoundation);
                double nNative = WebRPC.QueryAddressBalanceNewMethod(false, WebRPC.GetFoundationPublicKey(false));

                List<string> lLow = new List<string>();
                if (String.IsNullOrEmpty(orBEP20.Error) && orBEP20.Balance < nThreshold)
                    lLow.Add("BEP-20 BBP float (pays native to BEP-20): " + orBEP20.Balance.ToString("N0") + " BBP at " + kFoundation.PubKey);
                if (nNative < nThreshold)
                    lLow.Add("Native BBP float (pays BEP-20 to native): " + nNative.ToString("N0") + " BBP at " + WebRPC.GetFoundationPublicKey(false));
                if (String.IsNullOrEmpty(orBNB.Error) && orBNB.Balance < nGasThreshold)
                    lLow.Add("BNB for gas (every BEP-20 payout): " + orBNB.Balance.ToString("0.#####") + " BNB at " + kFoundation.PubKey);
                if (lLow.Count == 0) return;

                BMSCommon.Common.Log("BRIDGE_FLOAT_LOW " + String.Join(" | ", lLow));
                // Persistent once-a-day latch (NVRAM row in the shared database), claimed BEFORE sending. An in-memory
                // timer reset on every API restart and every running copy (e.g. a local debug API) had its own, so the
                // email repeated every few minutes on 2026-11-22.
                if ((DateTime.Now - NVRAM.GetLastWriteTime(FloatEmailLatchKey)).TotalSeconds < 86400) return;
                NVRAM.SetNVRamValue(FloatEmailLatchKey, "1");

                string sTo = BMSCommon.Common.GetConfigKeyValue("alertemail");
                if (String.IsNullOrEmpty(sTo)) sTo = "rob@biblepay.org";
                BBPOutboundEmail mm = new BBPOutboundEmail();
                mm.To.Add(sTo);
                mm.From = "contact@biblepay.org";
                mm.Subject = "BiblePay bridge float is low";
                mm.Body = "The bridge float is below the alert threshold (" + nThreshold.ToString("N0") + " BBP, " + nGasThreshold + " BNB):<br><br>"
                    + String.Join("<br>", lLow.Select(s => System.Net.WebUtility.HtmlEncode(s)))
                    + "<br><br>Deposits keep waiting (they are paid automatically once the float is refilled).<br>"
                    + "This alert repeats at most once a day while the float stays low.";
                mm.IsBodyHTML = true;
                DACResult r = BBP.CORE.API.Email.SendMail(mm);
                if (!r.Result)
                    BMSCommon.Common.Log("BRIDGE_FLOAT_LOW email failed (next try in 24 hours): " + r.Error);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("BridgeDeposits.CheckFloat " + ex.Message);
            }
        }

        // Scan one user's deposit address and settle every locked deposit. Returns a one-line note per deposit seen.
        public static async Task<List<string>> ProcessOne(string sMetaMask)
        {
            List<string> lNotes = new List<string>();
            if (!IsEnabled() || !IsMetaMaskAddress(sMetaMask)) return lNotes;
            string sMM = sMetaMask.ToLowerInvariant();
            BBPKeyPair kDeposit = DeriveDepositKey(sMM);
            string sUtxoJson = WebRPC.GetAddressUTXOs(false, kDeposit.PubKey);
            if (String.IsNullOrEmpty(sUtxoJson)) return lNotes;
            JArray aUtxos = JArray.Parse(sUtxoJson);
            if (aUtxos.Count == 0) return lNotes;

            if (!await ExchangeController.mBridgeLock.WaitAsync(TimeSpan.FromSeconds(60)))
            {
                lNotes.Add("The bridge is busy; deposits will be checked again shortly.");
                return lNotes;
            }
            try
            {
                foreach (JToken u in aUtxos)
                {
                    string sTxid = (u["txid"]?.ToString() ?? String.Empty).ToLowerInvariant();
                    int nIndex = (int)(u["outputIndex"] ?? u["index"] ?? -1);
                    // WebRPC.GetAddressUTXOs writes "satoshis" in whole BBP (Money.ToString()), e.g. "12.50000000".
                    decimal.TryParse(u["satoshis"]?.ToString() ?? "0", System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal nBBP);
                    long nSats = (long)decimal.Round(nBBP * 100000000m);
                    if (sTxid.Length != 64 || nIndex < 0 || nSats <= 0) continue;
                    lNotes.Add(await SettleDeposit(sMM, kDeposit, u, sTxid + ":" + nIndex, sTxid, nSats));
                }
            }
            finally
            {
                ExchangeController.mBridgeLock.Release();
            }
            return lNotes;
        }

        private static async Task<string> SettleDeposit(string sMM, BBPKeyPair kDeposit, JToken utxo, string sDepositID, string sTxid, long nSats)
        {
            double nAmount = nSats / 100000000.0;
            string sAmt = nAmount.ToString("0.########") + " BBP";

            DataRow? row = GetRow(sDepositID);
            string sStatus = row == null ? String.Empty : (row["Status"].ToString() ?? String.Empty);

            // Already paid: the coins are still on the deposit address only because the sweep has not happened yet.
            if (sStatus == "PAID")
            {
                string sSweep = await Sweep(kDeposit, utxo, nSats, sDepositID);
                return sAmt + " deposit: paid to your MetaMask (TX " + row!["PayoutTXID"] + ")" + (sSweep == String.Empty ? "" : "; " + sSweep);
            }
            if (sStatus == "SWEPT")
            {
                return sAmt + " deposit: paid to your MetaMask (TX " + row!["PayoutTXID"] + ").";
            }
            if (sStatus != String.Empty)
            {
                return sAmt + " deposit (" + sTxid + "): " + sStatus + " - please contact support.";
            }

            if (nAmount < MinDeposit)
            {
                return sAmt + " deposit is below the " + MinDeposit + " BBP minimum; please contact support (txid " + sTxid + ").";
            }
            if (!WebRPC.IsTransactionLocked(false, sTxid))
            {
                return sAmt + " deposit received, waiting for its InstantSend lock or a confirmation.";
            }

            // Enough BEP-20 float to pay? If not, leave it unrecorded so the next scan retries.
            BBPKeyPair kFoundation = Ethereum.GetFoundationERC20KeyPair();
            OrderResult orFloat = await Ethereum.GetERC20BalanceBSC(kFoundation, "BBP");
            if (!String.IsNullOrEmpty(orFloat.Error) || orFloat.Balance < nAmount)
            {
                BMSCommon.Common.Log("BRIDGE_DEPOSIT_FLOAT_LOW deposit=" + sDepositID + " amount=" + nAmount + " float=" + orFloat.Balance + " " + orFloat.Error);
                return sAmt + " deposit received; the bridge's BEP-20 balance is low, it will be paid automatically when refilled.";
            }

            // Record first (primary key): a deposit can only ever be paid once.
            var ins = new SqlCommand("Insert into BridgeDepositTx (DepositID, MetaMask, DepositAddress, Amount, Status, Added, Updated) " +
                "values (@d, @m, @a, @n, 'PENDING', getdate(), getdate());");
            ins.Parameters.AddWithValue("@d", sDepositID);
            ins.Parameters.AddWithValue("@m", sMM);
            ins.Parameters.AddWithValue("@a", kDeposit.PubKey);
            ins.Parameters.AddWithValue("@n", nAmount);
            if (!SQLDatabase0.ExecuteNonQuery(ins, ""))
            {
                return sAmt + " deposit is already being processed.";
            }

            // Pay BEP-20 BBP (18 decimals) for the native amount (8 decimals): exact.
            BigInteger biWei = new BigInteger(nSats) * BigInteger.Pow(10, 10);
            OrderResult orPay = await Ethereum.SendERC20TokensBSCBigInt(kFoundation.PubKey, kFoundation.PrivKey, Ethereum.msBBPERC20Contract, sMM, biWei);
            bool fPaid = String.IsNullOrEmpty(orPay.Error);
            UpdateRow(sDepositID, fPaid ? "PAID" : "FAILED", "PayoutTXID", orPay.TXID ?? String.Empty, orPay.Error ?? String.Empty);
            if (!fPaid)
            {
                BMSCommon.Common.Log("BRIDGE_DEPOSIT_PAYOUT_FAILED deposit=" + sDepositID + " amount=" + nAmount + " to=" + sMM + " error=" + orPay.Error);
                return sAmt + " deposit: the BEP-20 payout failed and is recorded for manual settlement (txid " + sTxid + ").";
            }
            string sSweepNote = await Sweep(kDeposit, utxo, nSats, sDepositID);
            return "Bridged " + sAmt + " to your MetaMask (TX " + orPay.TXID + ")." + (sSweepNote == String.Empty ? "" : " " + sSweepNote);
        }

        // Move one paid deposit to the foundation's native address (one input, fixed fee). Returns "" on success.
        private static async Task<string> Sweep(BBPKeyPair kDeposit, JToken utxo, long nSats, string sDepositID)
        {
            decimal nSend = nSats / 100000000m - SweepFee;
            if (nSend <= 0) return String.Empty;
            string sOneUtxo = new JArray(utxo).ToString();
            NBitcoin.Crypto.BBPTransaction.PrepareFundingTransaction(false, (double)nSend, WebRPC.GetFoundationPublicKey(false), kDeposit.PrivKey,
                String.Empty, sOneUtxo, out string sErr, out string sHex, out string sPreTxid);
            DACResult r = new DACResult();
            if (String.IsNullOrEmpty(sErr))
            {
                r = await WebRPC.SendRawTx(false, sHex, sPreTxid);
                sErr = r.Error ?? String.Empty;
            }
            if (!String.IsNullOrEmpty(sErr))
            {
                BMSCommon.Common.Log("BRIDGE_DEPOSIT_SWEEP_FAILED deposit=" + sDepositID + " error=" + sErr);
                return String.Empty;   // not the user's problem; retried on the next scan
            }
            UpdateRow(sDepositID, "SWEPT", "SweepTXID", r.TXID ?? sPreTxid, String.Empty);
            return String.Empty;
        }

        private static DataRow? GetRow(string sDepositID)
        {
            var q = new SqlCommand("Select * from BridgeDepositTx where DepositID=@d;");
            q.Parameters.AddWithValue("@d", sDepositID);
            DataTable dt = SQLDatabase0.GetDataTable(q);
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private static void UpdateRow(string sDepositID, string sStatus, string sTxidColumn, string sTxid, string sNote)
        {
            // sTxidColumn is one of two fixed names, never user input.
            string sCol = sTxidColumn == "SweepTXID" ? "SweepTXID" : "PayoutTXID";
            var upd = new SqlCommand("Update BridgeDepositTx set Status=@s, " + sCol + "=@t, Note=@n, Updated=getdate() where DepositID=@d;");
            upd.Parameters.AddWithValue("@d", sDepositID);
            upd.Parameters.AddWithValue("@s", sStatus);
            upd.Parameters.AddWithValue("@t", sTxid);
            upd.Parameters.AddWithValue("@n", sNote);
            SQLDatabase0.ExecuteNonQuery(upd, "");
        }
    }
}
