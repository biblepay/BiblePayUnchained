using BBP.CORE.API.Internal;
using BBP.ModelNew.Shared;
using BMSCommon.Model;
using static BMSCommon.Common;

namespace BBPAPI
{
    // Is InstantSend working right now? (2026-11-20)
    // Used before the native -> BEP-20 bridge takes a user's BBP: if transactions are not getting InstantSend locks
    // (e.g. too many of the lock-signing temples are down), the bridge refuses up front instead of taking the coins.
    //
    // 1. Recent evidence: a result from the last few minutes (ours or a user bridge tx), or any non-coinbase tx in the
    //    mempool / last few blocks with an actual InstantSend lock ("instantlock_internal": true).
    //    Note: "instantlock" alone is not used here - on Dash-based cores it is also true for ChainLocked txs.
    // 2. Quiet chain (no evidence): send 1 BBP from the foundation address to itself and wait up to 15 seconds for its lock.
    // Results are cached (up: 10 min, down: 5 min) so we don't send a self-test on every click.
    internal static class InstantSendHealth
    {
        private static readonly object mLock = new object();
        private static DateTime mLastUp = DateTime.MinValue;
        private static DateTime mLastDown = DateTime.MinValue;
        private const int UpCacheMinutes = 10;
        private const int DownCacheMinutes = 5;
        private const int SelfTestWaitSeconds = 15;
        private const int BlocksToScan = 3;
        private const int MaxTxToCheck = 25;

        public static void ReportUp() { lock (mLock) { mLastUp = DateTime.Now; mLastDown = DateTime.MinValue; } }
        public static void ReportDown() { lock (mLock) { mLastDown = DateTime.Now; } }

        public static async Task<bool> IsUp(bool fTestNet)
        {
            lock (mLock)
            {
                if (mLastDown > mLastUp && (DateTime.Now - mLastDown).TotalMinutes < DownCacheMinutes) return false;
                if ((DateTime.Now - mLastUp).TotalMinutes < UpCacheMinutes) return true;
            }

            if (HasRecentInstantSendLock(fTestNet))
            {
                ReportUp();
                return true;
            }

            bool fUp = await SelfTest(fTestNet);
            if (fUp) ReportUp(); else ReportDown();
            return fUp;
        }

        // True only for an actual InstantSend lock (not a ChainLock).
        internal static bool HasInstantSendLock(bool fTestNet, string sTxid)
        {
            try
            {
                NBitcoin.RPC.RPCClient? n = WebRPC.GetRPCClient(fTestNet);
                if (n == null) return false;
                dynamic? oOut = n.SendCommand("getrawtransaction", new object[] { sTxid, 1 });
                if (oOut == null || oOut.Result == null || oOut.Result["instantlock_internal"] == null) return false;
                return oOut.Result["instantlock_internal"].ToString().ToLower() == "true";
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool HasRecentInstantSendLock(bool fTestNet)
        {
            try
            {
                NBitcoin.RPC.RPCClient? n = WebRPC.GetRPCClient(fTestNet);
                if (n == null) return false;
                int nChecked = 0;

                // Mempool first: unconfirmed txs still carry their InstantSend lock.
                dynamic? oPool = n.SendCommand("getrawmempool", new object[] { });
                if (oPool != null && oPool.Result != null)
                {
                    foreach (var t in oPool.Result)
                    {
                        if (nChecked++ >= MaxTxToCheck) break;
                        if (HasInstantSendLock(fTestNet, t.ToString())) return true;
                    }
                }

                // Then the last few blocks (only positive evidence counts: a mined tx can lose its lock record
                // once its block is ChainLocked).
                dynamic? oHash = n.SendCommand("getbestblockhash", new object[] { });
                string sHash = oHash?.Result?.ToString() ?? String.Empty;
                for (int b = 0; b < BlocksToScan && sHash != String.Empty; b++)
                {
                    dynamic? oBlock = n.SendCommand("getblock", new object[] { sHash, 2 });
                    if (oBlock == null || oBlock.Result == null) break;
                    foreach (var tx in oBlock.Result["tx"])
                    {
                        bool fCoinbase = tx["vin"] != null && tx["vin"].Count > 0 && tx["vin"][0]["coinbase"] != null;
                        if (fCoinbase) continue;
                        if (tx["instantlock_internal"] != null && tx["instantlock_internal"].ToString().ToLower() == "true") return true;
                    }
                    sHash = oBlock.Result["previousblockhash"]?.ToString() ?? String.Empty;
                }
            }
            catch (Exception ex)
            {
                Log("InstantSendHealth.HasRecentInstantSendLock::" + ex.Message);
            }
            return false;
        }

        // Sends 1 BBP from the foundation address back to itself and waits for its InstantSend lock.
        private static async Task<bool> SelfTest(bool fTestNet)
        {
            try
            {
                SendMoneyRequestNative r = new SendMoneyRequestNative();
                r.TestNet = fTestNet;
                r.nAmount = 1;
                r.sToAddress = WebRPC.GetFoundationPublicKey(fTestNet);
                DACResult dr = await Sanctuary.SendMoneyPayUsingFoundationKey(r);
                if (!String.IsNullOrEmpty(dr.Error) || String.IsNullOrEmpty(dr.TXID))
                {
                    Log("InstantSendHealth.SelfTest::send failed::" + dr.Error);
                    return false;
                }
                for (int i = 0; i < SelfTestWaitSeconds; i++)
                {
                    await Task.Delay(1000);
                    if (HasInstantSendLock(fTestNet, dr.TXID))
                    {
                        Log("InstantSendHealth.SelfTest::UP txid=" + dr.TXID);
                        return true;
                    }
                }
                Log("InstantSendHealth.SelfTest::DOWN (no lock in " + SelfTestWaitSeconds + "s) txid=" + dr.TXID);
                return false;
            }
            catch (Exception ex)
            {
                Log("InstantSendHealth.SelfTest::" + ex.Message);
                return false;
            }
        }
    }
}
