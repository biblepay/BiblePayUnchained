using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.StaticFiles;
using NBitcoin;
using Newtonsoft.Json;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;

namespace BBP.CORE.API.Internal
{


    // SecureString removed 2026-11-22: GetCSC() built an AES key from characters hidden in a fake certificate string in
    // source and decrypted sidechain Config2 secrets (charges, blockcypherapikey) that every temple can read. Only dead
    // code used it. Secrets belong in bms.conf (GetConfigKeyValue), never in the sidechain.

    public static class Sanctuary
    {
        // SDCK removed 2026-11-22 (no callers): it wrote secrets to the sidechain encrypted with SecureString's key.

        public static SupplyType GetSupply(bool fTestNet)
        {
            return WebRPC.GetSupply(fTestNet);
        }

        public static string GetFDPubKey(bool fTestNet)
        {
            string sPubKey = fTestNet ? "yTrEKf8XQ7y7tychC2gWuGw1hsLqBybnEN" : "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM";
            return sPubKey;
        }

        public static BBPKeyPair GetUserKeyPair(Order o)
        {
            BBPKeyPair bkp = new BBPKeyPair();
            if (o.Session.ERC20Signature == String.Empty)
            {
                return bkp;
            }

            BBPKeyPair bkpNew = Ethereum.DeriveEthereumKeyBSCFromSignature(o.Session.ERC20Signature);
            return bkpNew;
        }

        public static BBPKeyPair GetUserKeyPair(string sERC20Signature)
        {
            BBPKeyPair bkpNew = Ethereum.DeriveEthereumKeyBSCFromSignature(sERC20Signature);
            return bkpNew;
        }

        public static BBPKeyPair GetUserKeyPairNativeBBP(Order o)
        {
            BBPKeyPair bkp = new BBPKeyPair();
            if (o.Session.ERC20Signature == String.Empty)
            {
                return bkp;
            }

            BBPKeyPair bkpNew = Ethereum.DeriveNativeBBPKeyFromSignature(o.Session.ERC20Signature);
            return bkpNew;
        }



        public async static Task<DACResult> SendMoney(SendMoneyRequestNative re)
        {
            Order o = new Order();
            o.Session = re.Session;
            BBPKeyPair bkp = GetUserKeyPairNativeBBP(o);
            re.PrivateKey = bkp.PrivKey;
            string sPubKey = ERCUtilities.GetPubKeyFromPrivKey(re.TestNet, re.PrivateKey);
            string sData = WebRPC.GetAddressUTXOs(re.TestNet, sPubKey);
            string sErr = String.Empty;
            string sHex = String.Empty;
            DACResult r = new DACResult();
            string sTXID = String.Empty;
            NBitcoin.Crypto.BBPTransaction.PrepareFundingTransaction(re.TestNet, re.nAmount, re.sToAddress, re.PrivateKey, re.sOptPayload,
                sData, out sErr, out sHex, out sTXID);
            if (sErr != String.Empty)
            {
                r.Error = sErr;
                return r;
            }
            string sPostTXID = String.Empty;
            r = await WebRPC.SendRawTx(re.TestNet, sHex, sTXID);
            return r;
        }

        public async static Task<DACResult> SendMoneyPayUsingFoundationKey(SendMoneyRequestNative re)
        {
            Order o = new Order();
            o.Session = re.Session;
            BBPKeyPair bkp = new BBPKeyPair();
            bkp.PrivKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");
            string sPubKey = ERCUtilities.GetPubKeyFromPrivKey(re.TestNet, bkp.PrivKey);
            string sData = WebRPC.GetAddressUTXOs(re.TestNet, sPubKey);
            string sErr = String.Empty;
            string sHex = String.Empty;
            DACResult r = new DACResult();
            string sTXID = String.Empty;
            NBitcoin.Crypto.BBPTransaction.PrepareFundingTransaction(re.TestNet, re.nAmount, re.sToAddress, bkp.PrivKey, re.sOptPayload,
                sData, out sErr, out sHex, out sTXID);
            if (sErr != String.Empty)
            {
                r.Error = sErr;
                return r;
            }
            string sPostTXID = String.Empty;
            r = await WebRPC.SendRawTx(re.TestNet, sHex, sTXID);
            return r;
        }



        public static bool ValidateBiblePayAddress(bool fTestNet, string sAddress)
        {
            return WebRPC.ValidateBiblepayAddress(fTestNet, sAddress);
        }

        public static string SignMessage(bool fTestNet, string sPrivKey, string sMessage)
        {
            try
            {
                if (sPrivKey == null || sMessage == String.Empty || sMessage == null)
                    return string.Empty;

                BitcoinSecret bsSec;
                if (!fTestNet)
                {
                    bsSec = NBitcoin.Network.Main.CreateBitcoinSecret(sPrivKey);
                }
                else
                {
                    bsSec = NBitcoin.Network.TestNet.CreateBitcoinSecret(sPrivKey);
                }
                string sSig = bsSec.PrivateKey.SignMessage(sMessage);
                string sPK = bsSec.GetAddress().ToString();
                var fSuc = VerifySignature(fTestNet, sPK, sMessage, sSig);
                return sSig;
            }
            catch (Exception)
            {
                return String.Empty;
            }
        }

        public static bool VerifySignature(bool fTestNet, string BBPAddress, string sMessage, string sSig)
        {
            if (BBPAddress == null || sSig == String.Empty || BBPAddress == "" || BBPAddress == null || sSig == null || BBPAddress.Length < 20)
                return false;
            try
            {
                BitcoinPubKeyAddress bpk;
                if (fTestNet)
                {
                    bpk = new BitcoinPubKeyAddress(BBPAddress, NBitcoin.Network.TestNet);
                }
                else
                {
                    bpk = new BitcoinPubKeyAddress(BBPAddress, NBitcoin.Network.Main);
                }

                bool b1 = bpk.VerifyMessage(sMessage, sSig, true);
                return b1;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }



    public static class Utils
    {

        public static DateTime ThirdFriday(DateTime dt)
        {
            string sStart = dt.Month.ToString() + "/1/" + dt.Year.ToString();
            DateTime dtStart = Convert.ToDateTime(sStart);
            int iCt = 0;
            for (int i = 0; i < 30; i++)
            {
                DateTime newDate = dtStart.AddDays(i);
                if (newDate.DayOfWeek == DayOfWeek.Friday)
                {
                    iCt++;
                    if (iCt == 3)
                    {
                        return newDate;
                    }
                }
            }
            return dt;
        }
        public static string GetBurnAddress0(bool fTestNet)
        {
            // These are hardcoded in the biblepaycore wallet:
            string sBurnAddress = !fTestNet ? "B4T5ciTCkWauSqVAcVKy88ofjcSasUkSYU" : "yLKSrCjLQFsfVgX8RjdctZ797d54atPjnV";
            return sBurnAddress;
        }


        public static T Deserialize<T>(string sBody)
        {
            #pragma warning disable
            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };
            var o = JsonConvert.DeserializeObject<T>(sBody, settings);
            return o;
        }

        public static string Serialize(object o)
        {
            string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(o);
            return sResp;
        }
        public static string GetMimeType(string fileName)
        {
            string? contentType;
            new FileExtensionContentTypeProvider().TryGetContentType(fileName, out contentType);
            if (contentType==null)

            {
                if (fileName.Contains("/nft"))
                {
                    return "application/json";
                }
                return "text/html";
            }
            string sCT = contentType ?? "application/octet-stream";
            if (fileName.Contains("nft/"))
            {
                sCT = "application/json";
            }
            if (fileName.Contains("png/"))
            {
                sCT = "image/x-png";
            }
            return sCT;
        }

    }
}
