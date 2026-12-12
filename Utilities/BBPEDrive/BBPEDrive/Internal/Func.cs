using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPDrive.Internal
{
    internal class Func
    {
        public static int GetHexVal(char hex)
        {
            try
            {
                int val = (int)hex;
                return val - (val < 58 ? 48 : (val < 97 ? 55 : 87));
            }
            catch (Exception ex)
            {
                return 0;
            }
        }
        public static string ExtractXML(string sData, string sStartKey, string sEndKey)
        {
            var iPos1 = sData.IndexOf(sStartKey, 0) + 1;
            if (iPos1 < 1)
                return string.Empty;

            iPos1 += sStartKey.Length;
            var iPos2 = sData.IndexOf(sEndKey, iPos1 - 1) + 1;
            if (iPos2 == 0) return string.Empty;
            var sOut = sData.Substring(iPos1 - 1, iPos2 - iPos1);
            return sOut;
        }



        public static byte[] StringToByteArrayFastest(string hex)
        {
            if (hex.Length % 2 == 1)
                throw new Exception("The binary key cannot have an odd number of digits");

            byte[] arr = new byte[hex.Length >> 1];

            for (int i = 0; i < hex.Length >> 1; ++i)
            {
                arr[i] = (byte)((GetHexVal(hex[i << 1]) << 4) + (GetHexVal(hex[(i << 1) + 1])));
            }
            return arr;
        }

        public static string ByteArrayToHexString(byte[] arrInput)
        {
            StringBuilder sOutput = new StringBuilder(arrInput.Length);

            for (int i = 0; i < arrInput.Length; i++)
            {
                sOutput.Append(arrInput[i].ToString("X2"));
            }
            return sOutput.ToString().ToLower();
        }
        public static byte[] HexStringToByteArrayFastest(string hex)
        {
            if (hex.Length % 2 == 1)
                throw new Exception("The binary key cannot have an odd number of digits");

            byte[] arr = new byte[hex.Length >> 1];

            for (int i = 0; i < hex.Length >> 1; ++i)
            {
                arr[i] = (byte)((GetHexVal(hex[i << 1]) << 4) + (GetHexVal(hex[(i << 1) + 1])));
            }

            return arr;
        }

        public static string StringToHex(string hexstring)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char t in hexstring)
            {
                //Note: X for upper, x for lower case letters
                sb.Append(Convert.ToInt32(t).ToString("x"));
            }
            return sb.ToString();
        }
        public static string FromHexString(string hexString)
        {
            var bytes = new byte[hexString.Length / 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            }

            return Encoding.UTF8.GetString(bytes); 
        }

        public static bool ResizeAllImages()
        {
            string sSource = "E:\\SAN\\wells2";
            string sDest = "E:\\SAN\\wells3";
            for (int i = 20; i < 39; i++)
            {
                string s1 = Path.Combine(sSource, "well" + i.ToString() + "_handover1.jpg");
                string s2 = Path.Combine(sSource, "well" + i.ToString() + "_handover2.jpg");
                string s3 = Path.Combine(sSource, "well" + i.ToString() + "_location.jpg");
                string s4 = Path.Combine(sSource, "well" + i.ToString() + "_plaque.jpg");

                ResizeJpg(s1, 800, 600);
                ResizeJpg(s2, 800, 600);
                ResizeJpg(s3, 800, 600);
                ResizeJpg(s4, 800, 600);
                
            }
            return true;
        }
        public static void ResizeJpg(string path, int nWidth, int nHeight)
        {
            using (var result = new Bitmap(nWidth, nHeight))
            {
                using (var input = new Bitmap(path))
                {
                    using (Graphics g = Graphics.FromImage((System.Drawing.Image)result))
                    {
                        g.DrawImage(input, 0, 0, nWidth, nHeight);
                    }
                }

                var ici = ImageCodecInfo.GetImageEncoders().FirstOrDefault(ie => ie.MimeType == "image/jpeg");
                var eps = new EncoderParameters(1);
                eps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 75L);
                result.Save(path, ici, eps);
            }
        }
    }
}
