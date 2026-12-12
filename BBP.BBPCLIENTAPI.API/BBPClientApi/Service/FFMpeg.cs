using BMSCommon.Model;
using FFMpegCore;
using System;
using System.Data.SqlTypes;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using static BMSCommon.Common;
using static BMSCommon.Encryption;

namespace BBPAPI
{
    public class FFMpegUtils
    {

        public struct VideoObject
        {
            public string FilePath;
            public string BBPAddress;
            public string BBPPrivKey;
        };



    	public static string GetOneFrameFromMp4UsingFFMPEG(string sMP4, string sDestStoreFolder)
        {
            string sRootFolder = System.IO.Path.Combine(Global.msContentRootPath, "wwwroot", "bbp" );
            if (IsWindows())
            {
                GlobalFFOptions.Configure(new FFOptions { BinaryFolder = sRootFolder });
            }
            else
            {
                // Use the default linux system location.
            }
            string sHash = GetSha256String(sMP4);
            string sNewHLSPath = NormalizeFilePath(GetFolder("video") + GetPathDelimiter() + sMP4 + GetPathDelimiter() + sHash);
            try
            {
                string sF1 = sHash + ".jpg";
                string bitmapPath = Path.Combine(sDestStoreFolder, sF1);
                var bitmap = FFMpeg.Snapshot(sMP4, new Size(640, 480), TimeSpan.FromSeconds(15));
                bitmap.Save(bitmapPath, ImageFormat.Jpeg);
                return bitmapPath;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("FFMpeg snapshot failed for " + sMP4 + ": " + ex.Message);
            }
            return "";
        }

        /*
        internal async static Task<bool> UploadFileToSanc2(string sCDN, string sFilePath, string sURL, string sPrivKey)
        {
            try
            {
                string sEP = sCDN + "/api/web/bbpingress";
                HttpContent bytesContent = new ByteArrayContent(System.IO.File.ReadAllBytes(sFilePath));
                using (var httpClient = new System.Net.Http.HttpClient())
                {
                    using (var request = new HttpRequestMessage(new HttpMethod("POST"), sEP))
                    {
                        httpClient.Timeout = new System.TimeSpan(0, 60, 00);
                        httpClient.DefaultRequestHeaders.Acceptrade.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Key", sPrivKey);
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("url", sURL);
                        var multipartContent = new MultipartFormDataContent("Upload----" + DateTime.Now.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        multipartContentrade.Add(bytesContent, "file", System.IO.Path.GetFileName(sFilePath));
                        request.Content = multipartContent;
                        // the following line is not good, but OK for debugging:
                        var oInitialResponse = await httpClient.PostAsync(sEP, multipartContent);
                        string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();
                        Log("Uploaded " + sFilePath + " to " + sURL);
                        return true;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
        }
        */


    }
}
