using BMSCommon;
using System.Numerics;

namespace BBP.CORE.API.Internal
{
    public static class MoreExtensions2
    {

        public static string SerHex(object o)
        {
            string s = Newtonsoft.Json.JsonConvert.SerializeObject(o);
            string hexString = HexadecimalEncoding.StringToHex(s);
            return hexString;
        }
        public static dynamic Des<T>(string json)
        {
            dynamic? z = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
            #pragma warning disable
            return z;
        }
        public static string Ser(object o)
        {
            string s = Newtonsoft.Json.JsonConvert.SerializeObject(o);
            return s;
        }
        public static double ToDouble(this BigInteger bi)
        {
            double n = (double)bi;
            return n;
        }
        public static double ToDouble18(this BigInteger bi, int places)
        {
            double n = (double)bi / 1000000000000000000;
            n = Math.Round(n, places);
            return n;
        }
        public static double ToDouble19(this BigInteger bi, int places)
        {
            double n = (double)bi / 10000000000000000000;
            n = Math.Round(n, places);
            return n;
        }
    }
}
