using System;
using System.Security.Cryptography;
using System.Text;

namespace BBPAPI
{
    // Signs API requests with a BiblePay key, locally (2026-11-18). Must match KeySignature in the API
    // (BBP.CORE.API Internal/APIAuthorizer.cs):
    //   message = "BBPAPI|" + lower-case request path + "|" + unix ts + "|" + SHA256 hex of the "body" header
    //   headers = x-bbp-pubkey, x-bbp-ts, x-bbp-sig
    public static class KeySigner
    {
        public static string PubKeyFromPrivKey(string sPrivKey, bool fTestNet = false)
        {
            if (String.IsNullOrEmpty(sPrivKey)) return String.Empty;
            try
            {
                return NBitcoin.Crypto.BBPTransaction.GetPubKeyFromPrivKey(fTestNet, sPrivKey);
            }
            catch (Exception)
            {
                return String.Empty;
            }
        }

        public static string SignMessage(string sPrivKey, string sMessage, bool fTestNet = false)
        {
            try
            {
                NBitcoin.BitcoinSecret bs = (fTestNet ? NBitcoin.Network.TestNet : NBitcoin.Network.Main).CreateBitcoinSecret(sPrivKey);
                return bs.PrivateKey.SignMessage(sMessage);
            }
            catch (Exception)
            {
                return String.Empty;
            }
        }

        private static string Sha256Hex(string s)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(s ?? String.Empty));
                StringBuilder sb = new StringBuilder(b.Length * 2);
                foreach (byte x in b) sb.Append(x.ToString("X2"));
                return sb.ToString();
            }
        }

        // Adds the signature headers to a HeaderPack. sPath is the URL path, e.g. "/api/storjio/GetRWMacaroon".
        public static void AddSignatureHeaders(BMSCommon.Model.HeaderPack h, string sPrivKey, string sPath, string sBodyHeader)
        {
            string sPub = PubKeyFromPrivKey(sPrivKey);
            if (String.IsNullOrEmpty(sPub)) return;
            string sTs = BMSCommon.Common.UnixTimestamp().ToString();
            string sMsg = "BBPAPI|" + (sPath ?? String.Empty).ToLowerInvariant() + "|" + sTs + "|" + Sha256Hex(sBodyHeader);
            string sSig = SignMessage(sPrivKey, sMsg);
            if (String.IsNullOrEmpty(sSig)) return;
            h.listKeys.Add("x-bbp-pubkey"); h.listValues.Add(sPub);
            h.listKeys.Add("x-bbp-ts"); h.listValues.Add(sTs);
            h.listKeys.Add("x-bbp-sig"); h.listValues.Add(sSig);
        }

        // Temple signature (2026-11-19): WIDGET.UI signs every request with its temple's sanctuary voting key.
        // Must match TempleSignature in the API: "BBPTEMPLE|" + lower-case path + "|" + ts + "|" + SHA256(body),
        // headers x-temple-pubkey, x-temple-ts, x-temple-sig.
        public static void AddTempleSignatureHeaders(BMSCommon.Model.HeaderPack h, string sSancPrivKey, string sPath, string sBodyHeader)
        {
            string sPub = PubKeyFromPrivKey(sSancPrivKey);
            if (String.IsNullOrEmpty(sPub)) return;
            string sTs = BMSCommon.Common.UnixTimestamp().ToString();
            string sMsg = "BBPTEMPLE|" + (sPath ?? String.Empty).ToLowerInvariant() + "|" + sTs + "|" + Sha256Hex(sBodyHeader);
            string sSig = SignMessage(sSancPrivKey, sMsg);
            if (String.IsNullOrEmpty(sSig)) return;
            h.listKeys.Add("x-temple-pubkey"); h.listValues.Add(sPub);
            h.listKeys.Add("x-temple-ts"); h.listValues.Add(sTs);
            h.listKeys.Add("x-temple-sig"); h.listValues.Add(sSig);
        }

        // Path part of a full URL ("https://api.biblepay.org/api/pin/bbpingress" -> "/api/pin/bbpingress").
        public static string PathOf(string sURL)
        {
            try
            {
                return new Uri(sURL).AbsolutePath;
            }
            catch (Exception)
            {
                return sURL;
            }
        }
    }
}
