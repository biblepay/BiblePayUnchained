using BBP.CORE.API;
using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BMSCommon.Model.BitcoinSyncModel;

namespace bbp.core.api.Controllers;


[ApiController]
public class CoreController 
{
    public CoreController()
    {
    }

    // Removed test endpoints (2026-11-16): GetAITest, BlockRewriter, TESTMultithreadedGetStorj.
    // They had no or fake auth and nothing calls them.

    [RequireUser]
    [HttpPost]
    [Route("api/core/GetAltcoinKeyPair")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<Encryption.BBPKeyPair> GetAltcoinKeyPair([FromHeader] string body)
    {
        SigSigner s = Des<SigSigner>(body);
		Encryption.BBPKeyPair b = Ethereum.DeriveAltcoinKey(s.Chain, s.PrivKey);
        return b;
	}

    // api/core/GetAltcoinBalance removed 2026-11-22: it took a PRIVATE KEY in the request body to look up a DOGE/XLM
    // balance (exchange design 1.0); nothing in WIDGET.UI called it.

    // api/core/SendEmail was removed (2026-11-17): it sent any message to any address from contact@biblepay.org
    // (an open relay) and logged the full message. Nothing in BBP.WIDGET.UI calls it; emails are now sent
    // server-side by the feature that needs them (e.g. api/user/RequestPasswordReset).

    [RequireUser]
    [HttpPost]
    [Route("api/core/GetPriceQuote")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> GetPriceQuote([FromHeader] string body)
    {
        string r1 = Utils.Deserialize<string>(body);
        OrderResult or = await PricingService.GetPriceQuote(r1);
        double dRes = or.Price;
        string d0 = Newtonsoft.Json.JsonConvert.SerializeObject(dRes);
        return d0;
    }


    private static async Task<string> CallEndpoint(string sURL, string sJson)
    {
        HttpClient _Client = new HttpClient();
        TimeSpan ts0 = new TimeSpan(0, 10, 0, 0);
        _Client.Timeout = ts0;

        _Client.DefaultRequestHeaders.TryAddWithoutValidation("x-temple-id", BMSCommon.Common.GetConfigKeyValue("sancpubkey"));


        HttpContent httpContent = new StringContent(sJson, Encoding.UTF8, "application/json");
        var oInitialResponse = await _Client.PostAsync(sURL, httpContent);
        string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();
        return sJsonResponse;
    }

    private static async Task<string> ReturnStringUsingBodyPost(string sEndPoint, string sData)
    {
        HeaderPack h = new HeaderPack();
        h.listKeys.Add("body");
        h.listValues.Add(sData);
        string sResp2 = await PostToWebAPIEndpoint(sEndPoint, sData, h, "POST");
        return sResp2;
    }

    private async static Task<string> PostToWebAPIEndpoint(string sURL, string sBody, HeaderPack h, string sMethod)
    {
        try
        {
            HttpContent content = new StringContent(sBody);
            var httpClient = new System.Net.Http.HttpClient(new HttpClientHandler
            {
                UseProxy = false
            });

            using (httpClient)
            {
                using (var request = new HttpRequestMessage(new HttpMethod(sMethod), sURL))
                {
                    httpClient.Timeout = new System.TimeSpan(0, 5, 00);
                    int iLoc = 0;
                    if (h != null)
                    {
                        foreach (string sKey in h.listKeys)
                        {
                            string sValue = h.listValues[iLoc];
                            httpClient.DefaultRequestHeaders.TryAddWithoutValidation(sKey, sValue);
                            iLoc++;
                        }
                    }

                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    request.Content = content;

                    // in case things break here, i just added this
                    content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                    // end of add

                    var oInitialResponse = await httpClient.PostAsync(sURL, content);
                    string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();
                    return sJsonResponse;
                }
            }
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    public static async Task<DACResult> InsertChainObjectsInternal(List<ChainObject> l)
    {
        DACResult dr = new DACResult();
        if (l.Count < 1)
        {
            return dr;
        }
        User u1 = new User();
        SanctuaryAuthority sa = new SanctuaryAuthority();
        sa.SanctuaryVotingAddressPrivateKey = BMSCommon.Common.GetConfigKeyValue("sancprivkey");
        string sTemp = BMSCommon.Common.GetConfigKeyValue("sancPrivKey");

        u1.Permissions.BBPPrivKey = sTemp;

        QuorumUtils.HashChainObjects(l, u1, sa);
        for (int i = 0; i < l.Count; i++)
        {
            ChainObject co = l[i];
        }

        string url = "https://api.biblepay.org/api/QuorumController/InsertChainObjectsExternal";
        bool fDebugging = System.Diagnostics.Debugger.IsAttached;

        if (fDebugging)
        {
            url = "http://localhost:9000/api/QuorumController/InsertChainObjectsExternal";
        }
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(l);
        string sJsonResult = await CallEndpoint(url, json);
        DACResult dr1 = Utils.Deserialize<DACResult>(sJsonResult);
        return dr1;
    }

}

