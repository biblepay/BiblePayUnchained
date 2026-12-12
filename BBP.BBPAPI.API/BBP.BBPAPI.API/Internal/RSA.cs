using NBitcoin.Secp256k1;
using NBitcoin;
using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Encodings;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto;
using BMSCommon;

namespace BBP.CORE.API.Internal
{
    public class BBPRSA
    {

        public static string DecryptRSADataRetired(string sEncData)
        {
            try
            {
                string sPath = "c:\\code\\rsa\\privkey.pem";
                string sKey = System.IO.File.ReadAllText(sPath);
                var csp = new RSACryptoServiceProvider(2048);
                csp.ImportFromPem(sKey.ToCharArray());
                byte[] b = HexadecimalEncoding.HexStringToByteArrayFastest(sEncData);
                var bPlainTextData = csp.Decrypt(b, false);
                string sDec = System.Text.Encoding.UTF8.GetString(bPlainTextData);
                return sDec;
            }
            catch (Exception)
            {
                return "";
            }
        }
        public static string EncryptRSADataRetired(string sData)
        {
            try
            {
                string sPath = "c:\\code\\rsa\\privkey.pem";
                string sKey = System.IO.File.ReadAllText(sPath);
                var csp = new RSACryptoServiceProvider(2048);
                csp.ImportFromPem(sKey.ToCharArray());
                var bPTData = System.Text.Encoding.UTF8.GetBytes(sData);
                //apply pkcs#1.5 padding and encrypt our data 
                var bytesCypherText = csp.Encrypt(bPTData, false);
                string sEnc = BMSCommon.Common.ByteArrayToHexString(bytesCypherText);
                return sEnc;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }


        public static bool TestIt()
        {
            string sPath = "c:\\code\\rsa\\privkey.pem";
            string sKey = System.IO.File.ReadAllText(sPath);
            var csp = new RSACryptoServiceProvider(2048);
            csp.ImportFromPem(sKey.ToCharArray());
            var privKey = csp.ExportParameters(true);
            var pubKey = csp.ExportParameters(false);
            string pubKeyString;
            var sw = new System.IO.StringWriter();
            var xs = new System.Xml.Serialization.XmlSerializer(typeof(RSAParameters));
            xs.Serialize(sw, pubKey);
            pubKeyString = sw.ToString();
            var sr = new System.IO.StringReader(pubKeyString);
            #pragma warning disable
            pubKey = (RSAParameters)xs.Deserialize(sr);
            csp = new RSACryptoServiceProvider();
            csp.ImportParameters(pubKey);
            var plainTextData = "Hello, RSA encryption!";
            var bytesPlainTextData = System.Text.Encoding.Unicode.GetBytes(plainTextData);
            var bytesCypherText = csp.Encrypt(bytesPlainTextData, false);
            var cypherText = Convert.ToBase64String(bytesCypherText);
            var cphaText = BMSCommon.Common.ByteArrayToHexString(bytesCypherText);
            return true;
        }
    }
}
