using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BMSCommon;
using BMSCommon.Model;
using NBitcoin;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static BMSCommon.Common;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;
using static NBitcoin.Crypto.BBPTransaction;

namespace BBPAPI
{


    internal static class WebRPC
    {

        internal static double GetCoreWalletBalance(bool fTestNet)
        {
            try
            {
                NBitcoin.RPC.RPCClient? n1 = GetRPCClient(fTestNet);
                if (n1 == null) return -1;
                NBitcoin.Money m1 = n1.GetBalance();
                double m2 = GetDouble(m1.ToString());
                return m2;
            }
            catch (Exception ex)
            {
                Log("GetBalanceRPC::" + ex.Message);
                return 0;
            }
        }

        internal static bool ValidateBiblepayAddress(bool fTestNet, string sAddress)
        {
            try
            {
                object[] oParams = new object[1];
                oParams[0] = sAddress;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n==null) return false;
                dynamic oOut = n.SendCommand("validateaddress", oParams);
                string sResult = oOut.Result["isvalid"].ToString();
                if (sResult.ToLower().Contains("true")) return true;
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string GetFoundationPublicKey(bool fTestNet)
        {
            string s = fTestNet ? "yTrEKf8XQ7y7tychC2gWuGw1hsLqBybnEN" : "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM";
            return s;
		}

        public static double GetBalanceFromUtxos(string myUTXOS)
        {
			List<SimpleUTXO> sUTXO = new List<SimpleUTXO>();
			List<NBitcoin.Crypto.UTXO> l = NBitcoin.Crypto.BBPTransaction.GetBBPUTXOs(myUTXOS);
            double nTotal = 0;
			for (int i = 0; i < l.Count; i++)
			{
				SimpleUTXO s = new SimpleUTXO();
                s.nAmount = (double)l[i].Amount.ToDecimal(MoneyUnit.BTC);
				s.TXID = l[i].TXID.ToString();
				sUTXO.Add(s);
                nTotal += s.nAmount;
			}
            return nTotal;
		}

        private static List<SimpleUTXO> GetBBPUTXOs2(bool fTestNet, string sAddress)
        {
            string sUTXOData = GetAddressUTXOs(fTestNet, sAddress);
            // Used by Portfolio Builder.
            List<SimpleUTXO> sUTXO = new List<SimpleUTXO>();
            List<NBitcoin.Crypto.UTXO> l = NBitcoin.Crypto.BBPTransaction.GetBBPUTXOs(sUTXOData);
            for (int i = 0; i < l.Count; i++)
            {
                SimpleUTXO s = new SimpleUTXO();
                s.nAmount = l[i].Amount.Satoshi / 100000000;
                s.Address = sAddress;
                s.TXID = l[i].TXID.ToString();
                s.Ticker = "BBP";
                sUTXO.Add(s);
            }
            return sUTXO;
        }


        internal static string GetRawTransaction(string sTxid, bool fTestNet)
        {
            try
            {
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("null");
                object[] oParams = new object[2];
                oParams[0] = sTxid;
                oParams[1] = 1;
                dynamic? oOut = n.SendCommand("getrawtransaction", oParams);
                // Loop Through the Vouts and get the recip ids and the amounts
                string sOut = "";
                double locktime = oOut.Result["locktime"] == null ? 0 : GetDouble(oOut.Result["locktime"].ToString());
                double height1 = oOut.Result["height"] == null ? 0 : GetDouble(oOut.Result["height"].ToString());
                double height = 0;
                height = height1 > 0 ? height1 : locktime;
                for (int y = 0; y < oOut.Result["vout"].Count; y++)
                {
                    string sPtr = String.Empty;
                    try
                    {
                        sPtr = (oOut.Result["vout"][y] ?? "").ToString();
                    }
                    catch (Exception ey)
                    {
                        Log("Strange error in GetRawTransaction=" + ey.Message);
                    }

                    if (sPtr != String.Empty)
                    {
                        string sAmount = oOut.Result["vout"][y]["value"].ToString();
                        string sAddress = String.Empty;
                        if (oOut.Result["vout"][y]["scriptPubKey"]["addresses"] != null)
                        {
                            sAddress = oOut.Result["vout"][y]["scriptPubKey"]["addresses"][0].ToString();
                        }
                        else
                        {
                            sAddress = "?";
                        }
                        //Happens when pool pays itself
                        sOut += sAmount + "," + sAddress + "," + height + "|";
                    }
                    else
                    {
                        break;
                    }
                }
                return sOut;
            }
            catch (Exception ex)
            {
                Log("GetRawTransaction1: for " + sTxid + " " + ex.Message);
                return "";
            }
        }

        // True once the transaction can no longer be double-spent: it has an InstantSend lock
        // ("instantlock", or "instantlock_internal" on newer Dash-based cores), a ChainLock, or a confirmation.
        // (2026-11-20, used by the bridge before the foundation pays out.)
        internal static bool IsTransactionLocked(bool fTestNet, string sTxid)
        {
            try
            {
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return false;
                object[] oParams = new object[2];
                oParams[0] = sTxid;
                oParams[1] = 1;
                dynamic? oOut = n.SendCommand("getrawtransaction", oParams);
                if (oOut == null || oOut.Result == null) return false;
                foreach (string sField in new[] { "instantlock", "instantlock_internal", "chainlock" })
                {
                    if (oOut.Result[sField] != null && oOut.Result[sField].ToString().ToLower() == "true")
                    {
                        return true;
                    }
                }
                double nConf = oOut.Result["confirmations"] == null ? 0 : GetDouble(oOut.Result["confirmations"].ToString());
                return nConf > 0;
            }
            catch (Exception ex)
            {
                Log("IsTransactionLocked: for " + sTxid + " " + ex.Message);
                return false;
            }
        }

        public class BitcoinTransactionOverview
        {
            public string Payload;
            public string Recipients;
            public string Amounts;
            public double TotalAmount = 0;
            public BitcoinTransactionOverview()
            {
                Payload = String.Empty;
                Recipients = String.Empty;
                Amounts = String.Empty; 
                TotalAmount = 0;    
            }
        }
        internal static BitcoinTransactionOverview GetRawTransactionXML(string sTxid, bool fTestNet)
        {
            BitcoinTransactionOverview bto = new BitcoinTransactionOverview();
            try
            {
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");
                object[] oParams = new object[2];
                oParams[0] = sTxid;
                oParams[1] = 1;
                dynamic oOut = n.SendCommand("getrawtransaction", oParams);
                // Loop Through the Vouts and get the recip ids and the amounts
                string sOut = String.Empty;
                double locktime = oOut.Result["locktime"] == null ? 0 : GetDouble(oOut.Result["locktime"].ToString());
                double height1 = oOut.Result["height"] == null ? 0 : GetDouble(oOut.Result["height"].ToString());
                double height = 0;
                height = height1 > 0 ? height1 : locktime;
                for (int y = 0; y < oOut.Result["vout"].Count; y++)
                {
                    string sPtr = String.Empty;
                    try
                    {
                        sPtr = (oOut.Result["vout"][y] ?? "").ToString();
                    }
                    catch (Exception)
                    {
                        // unreadable output: leave it empty
                    }

                    if (sPtr != String.Empty)
                    {
                        string sAmount = oOut.Result["vout"][y]["value"].ToString();
                        string sData = oOut.Result["vout"][y]["txoutmessage"];
                        string sAddress = "";
                        // Older BBP nodes returned an 'addresses' field per output, which recorded the recipients.
                        // Current nodes omit it, so CoreTransaction.recipients is stored empty for those outputs.

                        if (oOut.Result["vout"][y]["scriptPubKey"]["addresses"] != null)
                        {
                            sAddress = oOut.Result["vout"][y]["scriptPubKey"]["addresses"][0].ToString();
                        }
                        bto.Payload += sData;
                        bto.Amounts += sAmount + ",";
                        bto.Recipients += sAddress + ",";
                        bto.TotalAmount += Convert.ToDouble(sAmount);
                    }
                    else
                    {
                        break;
                    }
                }
                return bto;
            }
            catch (Exception ex)
            {
                Log("GetRawTransaction2: for " + sTxid + " " + ex.Message);
                return new BitcoinTransactionOverview();
            }
        }

        internal static double GetAmtFromRawTx(string sRaw, string sAddress, out int nHeight)
        {
            string[] vData = sRaw.Split(new string[] { "|" }, StringSplitOptions.None);
            for (int i = 0; i < vData.Length; i++)
            {
                string d = vData[i];
                if (d.Length > 1)
                {
                    string[] vRow = d.Split(new string[] { "," }, StringSplitOptions.None);
                    if (vRow.Length > 1)
                    {
                        string sAddr = vRow[1];
                        string sAmt = vRow[0];
                        string sHeight = vRow[2];
                        nHeight = (int)GetDouble(sHeight);

                        if (sAddr == sAddress && nHeight > 0)
                        {
                            return Convert.ToDouble(sAmt);
                        }
                    }
                }
            }
            nHeight = 0;
            return 0;
        }

        internal static bool SubmitBlock(bool fTestNet, string hex)
        {
            try
            {
                object[] oParams = new object[1];
                oParams[0] = hex;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");
                dynamic oOut = n.SendCommand("submitblock", oParams);
                string result = oOut.Result.Value;
                // submitblock returns null when the block is accepted, otherwise a reject reason. Only "high-hash" is
                // treated as a failure; any other reason (e.g. "duplicate") currently returns true.
                if (result == null)
                    return true;
                if (result == "high-hash")
                    return false;
                return true;
            }
            catch (Exception ex)
            {
                Log("SB " + ex.Message);
            }
            return false;
        }

        internal static void GetSubsidy(bool fTestNet, int nHeight, ref string sRecipient, ref double nSubsidy)
        {
            try
            {
                object[] oParams = new object[2];
                oParams[0] = "subsidy";
                oParams[1] = nHeight.ToString();
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("Client");
                dynamic oOut = n.SendCommand("exec", oParams);
                nSubsidy = GetDouble(oOut.Result["subsidy"]);
                sRecipient = oOut.Result["recipient"];
                return;
            }
            catch (Exception ex)
            {
                Log("GS " + ex.Message);
            }
            sRecipient = String.Empty;
            nSubsidy = 0;
        }

        internal static SupplyType GetSupply(bool fTestNet)
        {
            SupplyType s = new SupplyType();
            try
            {
                object[] oParams = new object[0];
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");

                dynamic oOut = n.SendCommand("gettxoutsetinfo", oParams);
                s.CirculatingSupply = oOut.Result["total_circulating_money_supply"];
                s.TotalSupply = 5121307024.00; //max supply
                s.TotalBurned = oOut.Result["total_burned"];
                return s;
            }
            catch (Exception ex)
            {
                Log("GS " + ex.Message);
            }
            return s;
        }


        internal static  GovernanceInfo GetGovInfo(bool fTestNet)
        {
            GovernanceInfo gi = new  GovernanceInfo();
            try
            {
                object[] oParams = new object[0];
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return gi;
                dynamic l1 = n.SendCommand("getgovernanceinfo", oParams);
                string json = l1.ResultString;
                gi = Newtonsoft.Json.JsonConvert.DeserializeObject<GovernanceInfo>(json);
            }
            catch (Exception ex)
            {
                Log("GetGovInfo " + ex.Message);
            }
            return gi;
        }

        internal static List<MasternodeListItem> GetMasternodeList(bool fTestNet)
        {
            List<MasternodeListItem> mli = new List<MasternodeListItem>();
            try
            {
                object[] oParams = new object[0];
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return mli;
                dynamic l1 = n.SendCommand("masternodelist", oParams);
                string json = l1.ResultString;
                foreach (JToken j in l1.Result)
                {
                    List<JToken> tokens = j.Children().ToList();
                    string sJson = tokens[0].ToString();
                    string sOutpoint = tokens[0].Path;
                    sOutpoint = sOutpoint.Replace("result.", String.Empty);
                    MasternodeListItem? m = Newtonsoft.Json.JsonConvert.DeserializeObject<MasternodeListItem>(sJson);
                    if (m == null) throw new Exception("?masternodelist");
                    m.Outpoint = sOutpoint;
                    mli.Add(m);
                }
            }
            catch (Exception ex)
            {
                Log("GetMasternodelist " + ex.Message);
            }
            return mli;
        }


        internal static List<GObject> GetGObjectList(bool fTestNet)
        {
            List<GObject> mli = new List<GObject>();
            try
            {
                object[] oParams = new object[1];
                oParams[0] = "list";
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return mli;
                dynamic l1 = n.SendCommand("gobject", oParams);
                string json = l1.ResultString;
                dynamic o = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(json);
                foreach (JToken j in l1.Result)
                {
                    List<JToken> tokens = j.Children().ToList();
                    string sJson = tokens[0].ToString();
                    string sOutpoint = tokens[0].Path;
                    sOutpoint = sOutpoint.Replace("result.", String.Empty);
                    GObject? g = Newtonsoft.Json.JsonConvert.DeserializeObject<GObject>(sJson);
                    g.CreationDate = BMSCommon.Common.FromUnixTimeStamp(g.CreationTime);

                    //m.Outpoint = sOutpoint;
                    mli.Add(g);
                }

                

            }
            catch (Exception ex)
            {
                Log("ggo " + ex.Message);
            }
            return mli;
        }

        /*
        internal static List<NFT> GetNFTs(bool fTestNet)
        {
            List<NFT> mli = new List<NFT>();
            try
            {
                object[] oParams = new object[1];
                oParams[0] = "listnfts";

                NBitcoin.RPC.RPCClient n = GetRPCClient(fTestNet);
                dynamic l1 = n.SendCommand("exec", oParams);
                string json = l1.ResultString;
                foreach (JToken j in l1.Result)
                {
                    List<JToken> tokens = j.Children().ToList();
                    string sJson = tokens[0].ToString();
                    string sID = tokens[0].Path;
                    if (sJson.Length > 10)
                    {
                        NFT n0 = Newtonsoft.Json.JsonConvert.DeserializeObject<NFT>(sJson);
                        mli.Add(n0);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Get NFTS " + ex.Message);
            }

            return mli;
        }
        */


        internal static string PackageBBPChainDataMessage(bool fTestNet, string sType, string sData, string sPrivKey)
        {
            string sSignMessage = Guid.NewGuid().ToString();
            string sSignature = Sanctuary.SignMessage(fTestNet, sPrivKey, sSignMessage);
            string sPubKey = NBitcoin.Crypto.BBPTransaction.GetPubKeyFromPrivKey(fTestNet, sPrivKey);
            if (sSignature == null || sSignature == String.Empty)
                throw new Exception("Unable to sign.");
            string sXML = "<MK>" + sType + "</MK><MV>" + sData + "</MV><BOMSG>" + sSignMessage + "</BOMSG><BOSIG>" + sSignature
                + "</BOSIG><BOSIGNER>" + sPubKey + "</BOSIGNER>";
            return sXML;
        }

        public static string PushChainData2(bool fTestNet, string sType, string sData, string sPrivKey)
        {
            try
            {
                object[] oParams = new object[2];
                string sPackaged = PackageBBPChainDataMessage(fTestNet, sType, sData, sPrivKey);
                oParams[1] = sPackaged;
                oParams[0] = "bmstransaction";

                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("client");
                dynamic oOut = n.SendCommand("exec", oParams);
                string sTXID = oOut.Result["txid"];
                return sTXID;
            }
            catch (Exception ex)
            {
                Log("PCD " + ex.Message);
                return String.Empty;
            }
        }

        internal static BitcoinSyncBlock GetBlock(bool fTestNet, string sHash)
        {
            BitcoinSyncBlock b = new BitcoinSyncBlock();

            try
            {
                object[] oParams = new object[1];
                oParams[0] = sHash;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return b;
                dynamic oOut = n.SendCommand("getblock", oParams);
                b.Hash = oOut.Result["hash"];
                b.MerkleRoot = oOut.Result["merkleroot"];
                b.Difficulty = oOut.Result["difficulty"];
                b.PreviousBlockHash = oOut.Result["previousblockhash"];
                b.NextBlockHash = oOut.Result["nextblockhash"];
                b.Time = oOut.Result["time"];
                b.BlockNumber = oOut.Result["height"];
                b.Version = oOut.Result["version"];
                b.MerkleRoot = oOut.Result["merkleroot"];
                b.Nonce = oOut.Result["nonce"];
                b.Bits = oOut.Result["bits"];
                bool fChainLock = oOut.Result["chainlock"];
                b.ChainLock = fChainLock.BoolToInt();
                b.Size = oOut.Result["size"];



                for (int y = 0; y < oOut.Result["tx"].Count; y++)
                {
					BitcoinSyncTransaction t = new BitcoinSyncTransaction();
					t.TXID = oOut.Result["tx"][y];
                    t.Sequence = (short)y;
                    t.BlockHash = b.Hash;
                    t.Time = b.Time;
                    t.Height = b.BlockNumber;
                    t.BlockNumber = b.BlockNumber;
                    if (t.Height == 0)
                    {
                        // NBitcoin:Genesis is not considered an ordinary transaciton - special case.
                        t.Amount = 50;
                        t.Data = "GENESIS";
                    }
                    else
                    {
                        BitcoinTransactionOverview bto = GetRawTransactionXML(t.TXID, fTestNet);
                        t.Data = bto.Payload;
                        t.Amounts = bto.Amounts;
                        t.Recipients = bto.Recipients;
                        t.Amount = bto.TotalAmount;
                    }
					b.Transactions.Add(t);
                }
            }
            catch (Exception ex)
            {
                Log("GBFS " + ex.Message);
            }
            return b;
        }


        internal static string GetBlockHash(bool fTestNet, int nHeight)
        {
            BitcoinSyncBlock b = new BitcoinSyncBlock();
            object[] oParams = new object[1];
            oParams[0] = nHeight;
            NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
            dynamic oOut = n.SendCommand("getblockhash", oParams);
            return oOut.Result;
        }

        public static double QueryAddressBalanceCached(bool fTestNet, string sAddress, int nMaxAgeInSeconds)
        {
            string sCached = BMSCommon.MemoryCache.GetKeyValue("utxo_" + sAddress, nMaxAgeInSeconds);
            if (String.IsNullOrEmpty(sCached))
            {
                sCached = GetAddressUTXOs(fTestNet, sAddress);
                BMSCommon.MemoryCache.SetKeyValue("utxo_" + sAddress, sCached);
            }
            double nBal = QueryAddressBalanceNewMethod(fTestNet, sAddress, sCached);
            return nBal;
        }


        internal static double QueryAddressBalanceNewMethod(bool fTestNet, string sAddress)
        {
            if (sAddress==null)
            {
                return -1;
            }
            string sUTXOData = GetAddressUTXOs(fTestNet, sAddress);
            double nBal = QueryAddressBalanceNewMethod(fTestNet, sAddress, sUTXOData);
            return nBal;
        }
        internal static double QueryAddressBalanceNewMethod(bool fTestNet, string sAddress, string sData)
        {
            try
            {
                #pragma warning disable
                dynamic? oJson = JsonConvert.DeserializeObject<dynamic>(sData);
                if (oJson == null) throw new Exception("noUTXO");
                double nTotal = 0;
                foreach (var j in oJson)
                {
                    BalanceUTXOLegacy u = new BalanceUTXOLegacy();
                    u.Amount = new NBitcoin.Money((decimal)j["satoshis"], NBitcoin.MoneyUnit.BTC);
                    u.index = Convert.ToInt32(j["outputIndex"].Value);
                    u.TXID = new NBitcoin.uint256((string)j["txid"]);
                    u.Height = (int)j["height"].Value;
                    u.Address = j["address"].Value;
                    nTotal += u.Amount.ToDouble();
                }
                return nTotal;
            }
            catch (Exception)
            {
                // Wrong chain?
                return -1;
            }
        }
        internal static int GetMasternodeCount(bool fTestNet)
        {
            try
            {
                object[] oParams = new object[0];
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return 0;
                dynamic oOut = n.SendCommand("masternodelist", oParams);
                string sData = oOut.Result.ToString();
                string[] vNodes = sData.Split("proTxHash");
                return vNodes.Length;

            }
            catch (Exception ex)
            {
                Log("GBFS " + ex.Message);
            }
            return 1;
        }

        internal static string GetBlockForStratumHex(bool fTestNet, string poolAddress, string rxkey, string rxheader)
        {
            try
            {
                object[] oParams = new object[3];
                oParams[0] = poolAddress;
                oParams[1] = rxkey;
                oParams[2] = rxheader;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");

                dynamic oOut = n.SendCommand("getblockforstratum", oParams);
                string result = oOut.Result["hex"];
                return result;
            }
            catch (Exception ex)
            {
                Log("GBFS " + ex.Message);
            }
            return String.Empty;
        }

        internal static string SendMany(bool fTestNet, List<ChainPayment> p, string sFromAccount, string sComment)
        {
            string sPack = String.Empty;
            for (int i = 0; i < p.Count; i++)
            {
                string sAmount = string.Format("{0:#.00}", p[i].amount);
                string sRowOld = "\"" + p[i].bbpaddress + "\"" + ":" + sAmount;
                string sRow = "<RECIPIENT>" + p[i].bbpaddress + "</RECIPIENT><AMOUNT>" + sAmount + "</AMOUNT><ROW>";
                sPack += sRow;
            }
            string sXML = "<RECIPIENTS>" + sPack + "</RECIPIENTS>";
            try
            {
                object[] oParams = new object[4];
                oParams[0] = "sendmanyxml";
                oParams[1] = sFromAccount;
                oParams[2] = sXML;
                oParams[3] = sComment;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");
                dynamic oOut = n.SendCommand("exec", oParams);
                string sTX = oOut.Result["txid"].ToString();
                return sTX;
            }
            catch (Exception ex)
            {
                string test = ex.Message;
                Log(" Error while transmitting : " + ex.Message);
                return String.Empty;
            }
        }

		public class BalanceUTXOLegacy
		{
            public string Address { get; set; } = String.Empty;
            public NBitcoin.Money Amount { get; set; } = 0;
            public NBitcoin.Money satoshis { get; set; } = 0;
            public NBitcoin.uint256 TXID { get; set; } = 0;
            public NBitcoin.uint256 prevtxid = 0;
			public int index;
			public int Height;
		};


		internal static string GetAddressUTXOs(bool fTestNet, string address)
        {
            try
            {
                if (String.IsNullOrEmpty(address))
                    return String.Empty;
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) return "";
                NBitcoin.BitcoinAddress[] a = new NBitcoin.BitcoinAddress[1];
                a[0] = NBitcoin.BitcoinAddress.Create(address, fTestNet ? NBitcoin.Network.TestNet : NBitcoin.Network.Main);
                dynamic o11 = n.GetAddressUTXOs(a);
                dynamic o12 = n.GetAddressMempool(a);
                List<BalanceUTXOLegacy> l1 = new List<BalanceUTXOLegacy>();
                dynamic oJson = JsonConvert.DeserializeObject<dynamic>(o11.Result.ToString());
                dynamic oJson2 = JsonConvert.DeserializeObject<dynamic>(o12.Result.ToString());
                foreach (var j in oJson)
                {
                    BalanceUTXOLegacy u = new BalanceUTXOLegacy();
                    u.Amount = new NBitcoin.Money((decimal)j["satoshis"], NBitcoin.MoneyUnit.Satoshi);
                    u.satoshis =  new Money(u.Amount, NBitcoin.MoneyUnit.Satoshi);
                    u.index = Convert.ToInt32(j["outputIndex"].Value);
                    u.TXID = new NBitcoin.uint256((string)j["txid"]);
                    u.Height = (int)j["height"].Value;
                    u.Address = j["address"].Value;
                    l1.Add(u);
                }
                foreach (var j in oJson2)
                {
                    BalanceUTXOLegacy u = new BalanceUTXOLegacy();
                    u.Amount = new NBitcoin.Money((decimal)j["satoshis"], NBitcoin.MoneyUnit.Satoshi);
                    u.satoshis = u.Amount;
                    u.index = Convert.ToInt32(j["index"].Value);
                    u.TXID = new NBitcoin.uint256((string)j["txid"]);
                    u.Address = j["address"].Value;
                    if (j["prevtxid"] != null)
                    {
                        u.prevtxid = new NBitcoin.uint256((string)j["prevtxid"]);
                    }

                    if (u.Amount > Money.Zero)
                    {
                        l1.Add(u);
                    }
                    else if (u.Amount < Money.Zero)
                    {
                        for (int i = 0; i < l1.Count; i++)
                        {
                            if (l1[i].TXID == u.prevtxid)
                            {
                                l1.RemoveAt(i);
                            }
                        }
                    }
                }
                List<BalanceUTXO2> l2 = new List<BalanceUTXO2>();
                for (int i = 0; i < l1.Count; i++)
                {
                    BalanceUTXO2 b = new BalanceUTXO2();
                    b.address = l1[i].Address;
                    b.satoshis = l1[i].satoshis.ToString();
                    b.height = l1[i].Height;
                    b.txid = l1[i].TXID.ToString();
                    b.index = l1[i].index;
                    b.outputIndex = b.index;
                    l2.Add(b);
                }
                string sNewResult = JsonConvert.SerializeObject(l2, Formatting.Indented);
                return sNewResult;
            }
            catch (Exception)
            {
                return String.Empty;
            }
        }


        internal static async Task<DACResult> SendRawTx(bool fTestNet, string hex, string sPRETXID)
        {
            DACResult r0 = new DACResult();
            try
            {
                object[] oParams = new object[2];
                oParams[0] = hex;
                oParams[1] = "0"; //0=Bypass txfee limits
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n == null) throw new Exception("noClient");

                var ct = new CancellationTokenSource(12500).Token;
                dynamic oOut = await n.SendCommand2("sendrawtransaction", ct, oParams);
                if (r0.TXID == null)
                {
                    r0.Error = "Unable to push.";
                    return r0;
                }
                else
                {
                    r0.TXID = sPRETXID;
                }
                return r0;
            }
            catch (Exception ex)
            {
                Log("SendRawTx:: " + ex.Message);
                r0.Error = ex.Message;
                return r0;
            }
        }

        internal static List<string> listRPCErrors = new List<string>();

        internal static void LogRPCError(string sError)
        {
            if (listRPCErrors.Contains(sError))
                return;

            listRPCErrors.Add(sError);
            if (listRPCErrors.Count > 50)
            {
                listRPCErrors.RemoveAt(0);
            }
        }

        private static int nMyCounter = 0;
        internal static NBitcoin.RPC.RPCClient? GetRPCClient(bool fTestNet)
        {
            NBitcoin.RPC.RPCClient n;
            string sUser = String.Empty;
            string sPass = String.Empty;
            string sHost = String.Empty;
            string sTheUser = String.Empty;
            try
            {
                NBitcoin.RPC.RPCCredentialString r = new NBitcoin.RPC.RPCCredentialString();
                sUser = fTestNet ? "testnetrpcuser" : "rpcuser";
                sPass = fTestNet ? "testnetrpcpassword" : "rpcpassword";
                sHost = "sanc1.biblepay.org:20000";

                System.Net.NetworkCredential t = new System.Net.NetworkCredential("biblepay", GetConfigKeyValue("rpcpassword"));
                if (fTestNet)
                {
                    sHost = "sanc4.biblepay.org:20001";
                    sUser = "biblepay";
                    t = new System.Net.NetworkCredential(sUser,sPass);
                }

                r.UserPassword = t;

                n = new NBitcoin.RPC.RPCClient(r, sHost, fTestNet ? NBitcoin.Network.TestNet : NBitcoin.Network.Main);
                if (nMyCounter == 0)
                {
                    string sTNNarr = fTestNet ? "TESTNET" : "MAINNET";
                    string sNarr = "UNKNOWN IF::RPCCLIENT FOR " + sTNNarr + " for host [" + sHost + "] using user [" + sUser + "] with a password length of " + sPass.Length.ToString();
                    LogRPCError(sNarr);
                }
                nMyCounter++;
                return n;
            }
            catch (Exception ex)
            {
                string sTNNarr = fTestNet ? "TESTNET" : "MAINNET";
                string sNarr = "UNABLE TO GET RPCCLIENT FOR " + sTNNarr + " for host [" + sHost + "] using user [" + sUser + " " + sTheUser + "] with a password length of " + sPass.Length.ToString() + ". (" + ex.Message + ")";
                LogRPCError(sNarr);
                Log(sNarr);
                return null;
            }
        }

        internal static int GetHeight(bool fTestNet)
        {
            try
            {
                BMSCommon.Common.Log("50001");

                object[] oParams = new object[1];
                NBitcoin.RPC.RPCClient? n = GetRPCClient(fTestNet);
                if (n==null)
                {
                    return 0;
                }    
                dynamic oOut = n.SendCommand("getmininginfo");
                int nBlocks = (int)GetDouble(oOut.Result["blocks"]);
                BMSCommon.Common.Log("50002");

                return nBlocks;
            }
            catch (Exception)
            {
                BMSCommon.Common.Log("50003");
                return -1;
            }
        }

        internal static bool ValidateAddress(bool fTestNet, string sAddress)
        {
            try
            {
                NBitcoin.RPC.RPCClient? nClient = GetRPCClient(fTestNet);

                if (nClient == null)
                {
                    return false;
                }
                object[] oParams = new object[1];
                oParams[0] = sAddress;
                dynamic oOut = nClient.SendCommand("validateaddress", oParams);
                bool fValid = oOut.Result["isvalid"];
                return fValid;
            }
            catch (Exception ex)
            {
                Log("Unable to validate address::" + ex.Message);
                return false;
            }
        }

        internal static async Task<DACResult> SendAtomicTxOutsideChain(bool fTestNet, BBPAtomicPayment p0, BBPAtomicPayment p1)
        {
            p0.PublicKey = ERCUtilities.GetPubKeyFromPrivKey(fTestNet, p0.PrivateKey);
            p1.PublicKey = ERCUtilities.GetPubKeyFromPrivKey(fTestNet, p1.PrivateKey);

            p0.UTXOData  = GetAddressUTXOs(fTestNet, p0.PublicKey);
            p1.UTXOData = GetAddressUTXOs(fTestNet, p1.PublicKey);

            string sErr = String.Empty;
            string sTXID = String.Empty;
            string sHex = String.Empty;
            NBitcoin.Crypto.BBPTransaction.PrepareAtomicFundingTransaction(fTestNet, p0, p1, out sErr, out sHex, out sTXID);
            string sEnabled = BMSCommon.Common.GetConfigKeyValue("atomicenabled");
            DACResult r = new DACResult();

            if (sEnabled == "-1")
            {
                BMSCommon.Common.Log("SOFTATOMIC_ONLY " + sHex);
                r.Error = "MEMPOOL_01_ERROR";
                return r;
            }
            if (sErr != String.Empty)
            {
                r.Error = sErr;
                return r;
            }
            r = await SendRawTx(fTestNet, sHex, sTXID);
            if (r.Error == "Valid") r.Error = "Memory Pool Invalidation Error (ASSET)";
            return r;
        }

        internal static async Task<DACResult> SendBBPOutsideChain(bool fTestNet, string sType, string sToAddress, string sPrivKey,
            double nAmount, string sPayload)
        {

            string sSpendingPublicKey = ERCUtilities.GetPubKeyFromPrivKey(fTestNet, sPrivKey);
            string sUnspentData = GetAddressUTXOs(fTestNet, sSpendingPublicKey);
            string sErr = String.Empty;
            string sTXID = String.Empty;
            string sHex = String.Empty;
            NBitcoin.Crypto.BBPTransaction.PrepareFundingTransaction(fTestNet, nAmount, sToAddress, sPrivKey, sPayload, 
                sUnspentData, out sErr, out sHex, out sTXID);
            DACResult r = new DACResult();
            if (sErr != String.Empty)
            {
                r.Error = sErr;
                return r;
            }
            for (int i = 0; i < 3; i++)
            {
                r = await SendRawTx(fTestNet, sHex, sTXID);
                if (r.Error == String.Empty) break;
            }
            if (r.Error == "Valid")
            {
                BMSCommon.Common.Log("MEMORY_POOL_INVALIDATION_ERROR " + sHex);
                r.Error = "Memory Pool Invalidation Error (ASSET)";
            }

            return r;
        }
    }
}
