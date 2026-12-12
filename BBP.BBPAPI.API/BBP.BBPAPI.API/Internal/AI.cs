
using BBPAPI;
using OpenAI.Responses;
using Org.BouncyCastle.Asn1.Ocsp;
#pragma warning disable OPENAI001

namespace BBP.CORE.API.Internal
{
    public class AI
    {
        public static async Task<bool> GrabRandomStockReport()
        {
            try
            {
                string sql = "Select top 1 Symbol from dboptions.dbo.Symbol2025 where liquid=1 and isnull(html,'')='';";
                string sTicker = SQLDatabase0.GetScalarString(sql, "Symbol");
                if (sTicker != String.Empty)
                {
                    await GetStockTickerReportAsHTML(sTicker);
                }
                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return false;
            }
        }
        public static async Task<string> GetStockTickerReportAsHTML(string sTicker)
        {
            string sAiKey = DB.BaseProcs.GetConfigKeyValue("aikey");
            ResponsesClient client = new(sAiKey);
            string sRequest = "Give me a one page HTML report on company ticker " + sTicker + ".  "
                + "First a summary of who they are and the main summary of the company metrics.  "
                +" Then the top 5 reasons we might invest in this company.  Then give me the 3 worst horror stories or negative things known about this company.  Feel free to be dramatic and a little funny also. ";
            CreateResponseOptions options = new() { Model = "gpt-6-astra" };
            options.Tools.Add(ResponseTool.CreateWebSearchTool());
            options.InputItems.Add(
                ResponseItem.CreateUserMessageItem(sRequest)
            );
            ResponseResult response = await client.CreateResponseAsync(options);
            string sOut = response.GetOutputText();


            string sExtracted = BMSCommon.Common.ExtractXML(sOut, "```html", "```");



            System.IO.File.WriteAllText("c:\\temp\\" + sTicker + ".htm", sExtracted);
            // fleece out the html armor here.

            DB.BaseProcs.SetStockReport(sTicker, sExtracted);
            return "";
        }




    }
}
