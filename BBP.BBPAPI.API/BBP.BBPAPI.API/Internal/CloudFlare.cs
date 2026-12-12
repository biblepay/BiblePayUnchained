using Newtonsoft.Json;
using System.Net;

namespace BBP.CORE.API.Internal
{
    public class CloudFlare
    {

            public static bool ChangeARecord()
            {
                string CF_ApiUrl = "https://api.cloudflare.com/client/v4/";
                string CF_AuthEmail = "";
                string CF_AuthKey = "";
                string CF_DNS_ZONE_ID = "";
                string CF_DNS_RECORD_ID = "";
                string publicIpAddress = GetIPAddress(); // This server's public IP
                // Build a JSON string to PUT to CloudFlare API
                Dictionary<string, string> jsonData = new Dictionary<string, string>();
                jsonData.Add("type", "A");
                jsonData.Add("name", "test.bbp.click");
                string sMyAddress = GetIPAddress();
                jsonData.Add("content", ""); // Trim Public IP Address Variable
                string jsonPostData = JsonConvert.SerializeObject(jsonData);
                PutJsonDataToApi(CF_ApiUrl, CF_AuthEmail, CF_AuthKey, CF_DNS_ZONE_ID, CF_DNS_RECORD_ID, jsonPostData);  
                return true;
            }

            public static string GetIPAddress()
            {
                #pragma warning disable 
                WebClient webClient = new WebClient();
                return webClient.DownloadString("https://icanhazip.com/");
            }

            public static void PutJsonDataToApi(string apiUrl, string authEmail, string authKey, string dnsZoneId, string dnsRecordId, string jsonData)
            {

                var httpWebRequest = (HttpWebRequest)WebRequest.Create(apiUrl + "/zones/" + dnsZoneId + "/dns_records/" + dnsRecordId);
                httpWebRequest.ReadWriteTimeout = 100000;
                httpWebRequest.ContentType = "application/json";
                httpWebRequest.Accept = "*/*";
                httpWebRequest.Method = "PUT";
                httpWebRequest.Headers.Add("X-Auth-Email", authEmail);
                httpWebRequest.Headers.Add("X-Auth-Key", authKey);

                using (var streamWriter = new StreamWriter(httpWebRequest.GetRequestStream()))
                {
                    jsonData = jsonData.Replace("\n", "");
                    jsonData = jsonData.Replace("\r", "");
                    streamWriter.Write(jsonData);
                    streamWriter.Flush();
                    streamWriter.Close();
                }

                try
                {
                    HttpWebResponse resp = (HttpWebResponse)httpWebRequest.GetResponse();
                    string respStr = new StreamReader(resp.GetResponseStream()).ReadToEnd();
                    BMSCommon.Common.Log("Response : " + respStr);
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log(ex.ToString());
                }
            }
    
    }
}
