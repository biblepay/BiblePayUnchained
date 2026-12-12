using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBPModelShared.Analysis;
using System.Text;
using static Options.DB;

namespace BBP.OPTIONS.API.Utilities.TastyTrade
{
    public class TastyTradeAccessToken
    {
        public string access_token { get; set; } = String.Empty;
        // Only present when TastyTrade rotates the refresh token; otherwise keep the one we have.
        public string? refresh_token { get; set; }
        public int expires_in { get; set; }
    }
    public class TastyTradeOAuth
    {
        public static string TTAPIBaseURL_TEST = "https://api.cert.tastyworks.com";
        public static string TTAPIBaseURL = "https://api.tastyworks.com";
        // The account the legacy endpoints use, chosen the same way as Quant's trading account (never in source):
        // bms.conf "quant_trade_account" (live only), else the first open account the TastyTrade login can see.
        public static string GetAcctNum(bool fTestNet)
        {
            string s = fTestNet ? "" : BBP.CORE.API.Brokerage.QuantSettings.TradeAccount;
            if (s != "") return s;
            var accounts = BBP.CORE.API.Brokerage.TastyTrade.PositionService.Accounts(fTestNet).GetAwaiter().GetResult();   // cached 10 minutes
            return accounts.Count > 0 ? accounts[0] : "";
        }
        public async static Task<ConfigKey> GetRefreshToken(bool fTestNet)
        {
            /* So to understand the flow from a noob perspective:
             * We obtain the Oauth grant from Tastys web site Once and seed it into refresh_token_prod.
             * This is a Long Lasting token that gets re-sent as refresh_token - during each refresh - and comes back Null in the reply.
             * The access_token is what provides access to data.  We store the 15 min access_token_prod in the config table.
             * 
             */
            
            TastyTradeAccessToken ttat = new TastyTradeAccessToken();
            string sBaseURL = fTestNet ? TTAPIBaseURL_TEST:TTAPIBaseURL;
            ConfigKey ckCliSec = Financial.GetKeyValue("client_secret", fTestNet);
            ConfigKey ckAccessToken = Financial.GetKeyValue("access_token", fTestNet);
            // The long-lived token from the TastyTrade OAuth grant. Seed it into Config as refresh_token_prod / refresh_token_test.
            ConfigKey ckRefreshToken = Financial.GetKeyValue("refresh_token", fTestNet);
            if (ckAccessToken.Value != String.Empty && ckAccessToken.Age.TotalSeconds < (60*10))
            {
                return ckAccessToken;
            }

            try
            {
                var httpClient = new HttpClient();
                httpClient.BaseAddress = new Uri(sBaseURL);
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Content-Type", "application/json");
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "chupeAPI/1.0");
                var nvc = new List<KeyValuePair<string, string>>();
                nvc.Add(new KeyValuePair<string, string>("grant_type", "refresh_token"));
                nvc.Add(new KeyValuePair<string, string>("client_secret", ckCliSec.Value));
                nvc.Add(new KeyValuePair<string, string>("refresh_token", ckRefreshToken.Value));

                var req = new HttpRequestMessage(HttpMethod.Post, "/oauth/token");
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                string sDebugSend = Newtonsoft.Json.JsonConvert.SerializeObject(nvc);
                ttat = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyTradeAccessToken>(content);
                if (ttat != null && ttat.access_token.Length > 10)
                {
                    Financial.SetKeyValue("access_token", ttat.access_token, fTestNet);
                    // Never overwrite the refresh token with the access token; only store a rotated refresh token.
                    if (!String.IsNullOrEmpty(ttat.refresh_token))
                    {
                        // Note this usually returns back as null, but for future proofness we can re-write it if it does come back.
                        Financial.SetKeyValue("refresh_token", ttat.refresh_token, fTestNet);
                    }

                    ckAccessToken = Financial.GetKeyValue("access_token", fTestNet);
                    return ckAccessToken;
                }
                else
                {
                    BMSCommon.Common.Log("TastyTrade refresh failed (" + (int)response.StatusCode + "): " + content);
                    return null;
                }
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("TastyTrade refresh error: " + ex.Message);
                return null;
            }
        }


        public async static Task<ConfigKey> GetAccessToken(bool fTestNet)
        {
            TastyTradeAccessToken ttat = new TastyTradeAccessToken();
            string sBaseURL = fTestNet ? TTAPIBaseURL_TEST : TTAPIBaseURL;
            ConfigKey ckCliSec = Financial.GetKeyValue("client_secret", fTestNet);
            ConfigKey ckCliId = Financial.GetKeyValue("client_id", fTestNet);
            ConfigKey ckAuthCode = Financial.GetKeyValue("auth_code", fTestNet);
            string sURL = "https://localhost/myredirect";
            try
            {
                var httpClient = new HttpClient();
                httpClient.BaseAddress = new Uri(sBaseURL);
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "chupeAPI/1.0");
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Content-Type", "application/json");
                var nvc = new List<KeyValuePair<string, string>>();
                nvc.Add(new KeyValuePair<string, string>("grant_type", "authorization_code"));
                nvc.Add(new KeyValuePair<string, string>("code", ckAuthCode.Value));
                nvc.Add(new KeyValuePair<string, string>("client_id", ckCliId.Value));
                nvc.Add(new KeyValuePair<string, string>("client_secret", ckCliSec.Value));
                nvc.Add(new KeyValuePair<string, string>("redirect_uri", sURL));
                var req = new HttpRequestMessage(HttpMethod.Post, "/oauth/token");
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                ttat = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyTradeAccessToken>(content);
                if (ttat.access_token.Length > 10)
                {
                    Financial.SetKeyValue("access_token", ttat.access_token, fTestNet);
                }
                return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }



        public async static Task<TastyTradeAccessToken> GetListOfAccounts(bool fTestNet)
        {
            TastyTradeAccessToken ttat = new TastyTradeAccessToken();
            try
            {
                var httpClient = GetHttpClient(fTestNet);
                var nvc = new List<KeyValuePair<string, string>>();
                nvc.Add(new KeyValuePair<string, string>("Accept", "application/json"));
                var req = new HttpRequestMessage(HttpMethod.Post, "/customers/me/accounts");
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                ttat = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyTradeAccessToken>(content);
                return ttat;
            }
            catch (Exception ex)
            {
                return ttat;
            }
        }


        public async static Task<CustomerAccount> GetAccountInfo(bool fTestNet, string sAcctNum)
        {
            CustomerAccount ca = new CustomerAccount();
            try
            {
                var httpClient = GetHttpClient(fTestNet);
                var nvc = new List<KeyValuePair<string, string>>();
                var req = new HttpRequestMessage(HttpMethod.Get, "/customers/me/accounts/" + sAcctNum);
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                CustomerAccountRoot car = Newtonsoft.Json.JsonConvert.DeserializeObject<CustomerAccountRoot>(content);
                return car.data;
            }
            catch (Exception ex)
            {
                return ca;
            }
        }



        public async static Task<AccountBalance> GetAccountBalance(bool fTestNet, string sAcctNum)
        {
            AccountBalance ca = new AccountBalance();
            try
            {
                var httpClient = GetHttpClient(fTestNet);
                var nvc = new List<KeyValuePair<string, string>>();
                var req = new HttpRequestMessage(HttpMethod.Get, "/accounts/" + sAcctNum + "/balances/USD");
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                AccountBalanceRoot car = Newtonsoft.Json.JsonConvert.DeserializeObject<AccountBalanceRoot>(content);
                return car.data;
            }
            catch (Exception ex)
            {
                return ca;
            }
        }

        public async static Task<TastyPositionData> GetAccountPositions(bool fTestNet, string sAcctNum)
        {
            // Note that this endpoint can get marks, filter by symbol, and return Closed positions too.
            TastyPositionData tp = new TastyPositionData();
            try
            {
                HttpClient httpClient = GetHttpClient(fTestNet);
                var nvc = new List<KeyValuePair<string, string>>();
                var req = new HttpRequestMessage(HttpMethod.Get, "/accounts/" + sAcctNum + "/positions");
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                TastyPositionRoot tpr = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyPositionRoot>(content);
                return tpr.data;
            }
            catch (Exception ex)
            {
                return tp;
            }
        }

        private Dictionary<string, TastyChain> dictChains = new Dictionary<string, TastyChain>();
        public async Task<TastyChain> GetOptionChain_Cached(bool fTestNet, string sSymbol)
        {
            TastyChain t = new TastyChain();
            bool fGot = dictChains.TryGetValue(sSymbol, out t);
            TimeSpan  tsElapsed = DateTime.Now - t.dtCacheTime;
            if (fGot && tsElapsed.TotalSeconds < 300)
            {
                return t;
            }
            t = await GetOptionChain(fTestNet, sSymbol);
            if (t != null)
            {
                dictChains.Add(sSymbol, t);
            }

            return t;
        }
        public async static Task<TastyChain> GetOptionChain(bool fTestNet, string sSymbol)
        {
            // Note that this endpoint can get marks, filter by symbol, and return Closed positions too.
            TastyChain ca = new TastyChain();
            try
            {
                HttpClient httpClient = GetHttpClient(fTestNet);
                var nvc = new List<KeyValuePair<string, string>>();
                var req = new HttpRequestMessage(HttpMethod.Get, "/option-chains/" + sSymbol);
                req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                TastyChainRoot car = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyChainRoot>(content);
                return car.data;
            }
            catch (Exception ex)
            {
                return ca;
            }
        }



        public static int GetQty(int qty, string sDirection)
        {
            int nMultiplier = sDirection.ToLower() == "long" ? 1 : -1;
            int nOut = nMultiplier * qty;
            return nOut;
        }

        public static async Task<bool> ApplyMarketDataToAccountPositions(List<TastyPositionItem> l)
        {
            List<OptionRequest> lor = new List<OptionRequest>();

            foreach (TastyPositionItem tpi in l)
            {
                OptionRequest or = new OptionRequest();
                or.Symbol = tpi.symbol;
                lor.Add(or);
                OptionRequest orDummy = lor.Where(a => a.Symbol == tpi.underlyingsymbol).FirstOrDefault();
                if (orDummy == null)
                {
                    OptionRequest or2 = new OptionRequest();
                    or2.Symbol = tpi.underlyingsymbol;
                    lor.Add(or2);
                }
            }
            TastyMarketData tmd = await TastyTradeOAuth.GetMarketData(false, lor);
            
            for (int i = 0; i < l.Count; i++)
            {
                TastyPositionItem tpi = l[i];
                TastyMarketDataItem tmdiUL = tmd.items.Where(a => a.symbol == tpi.underlyingsymbol && a.instrumenttype == "Equity").FirstOrDefault();

                TastyMarketDataItem tdmi = tmd.items.Where(a => a.symbol == tpi.symbol).FirstOrDefault();
                if (tdmi != null)
                {
                    tpi.priceb = tdmi.GetPriceB();

                    tpi.priceb.MidPrice = tdmi.mid.ToDouble2();
                    tpi.priceb.Volatility = tdmi.volatility.ToDouble2();
                    tpi.priceb.UnderlyingPrice = tmdiUL.mid.ToDouble2();
                    tpi.priceb.RiskFreeRate = .05;

                    tpi.priceb.Quantity = GetQty(tpi.quantity, tpi.quantitydirection);
                }
            }
            return true;
        }

        public async static Task<TastyMarketData> GetMarketData(bool fTestNet, List<OptionRequest> l)
        {
            TastyMarketData ca = new TastyMarketData();
            try
            {
                string e = "equity=";
                foreach(OptionRequest or in l)
                {
                    e = e + or.Symbol + ",";
                }
                e = e.Substring(0,e.Length - 1);

                HttpClient httpClient = GetHttpClient(fTestNet);
               // var nvc = new List<KeyValuePair<string, string>>();
                var req = new HttpRequestMessage(HttpMethod.Get, "/market-data/by-type?" + e);
                //req.Content = new FormUrlEncodedContent(nvc);
                var response = await httpClient.SendAsync(req);
                var content = await response.Content.ReadAsStringAsync();
                TastyMarketDataRoot car = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyMarketDataRoot>(content);
                return car.data;
            }
            catch (Exception ex)
            {
                return ca;
            }
        }


        private static HttpClient GetHttpClient(bool fTestNet)
        {
            TastyTradeAccessToken ttat = new TastyTradeAccessToken();
            string sBaseURL = fTestNet ? TTAPIBaseURL_TEST : TTAPIBaseURL;
            ConfigKey ckCliSec = Financial.GetKeyValue("client_secret", fTestNet);
            ConfigKey ckAccessToken = Financial.GetKeyValue("access_token", fTestNet);
            var httpClient = new HttpClient();
            httpClient.BaseAddress = new Uri(sBaseURL);
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Content-Type", "application/json");
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + ckAccessToken.Value.ToString());
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "chupeAPI/1.0");
            return httpClient;
        }


        public async static Task<TastyBuyingPowerEffect> PostOrder(bool fTestNet, TastyOrder tto, string sAcctNum)
        {

            TastyBuyingPowerEffect tbpe = new TastyBuyingPowerEffect();

            try
            {
                HttpClient httpClient = GetHttpClient(fTestNet);
                string sURI = "/accounts/" + sAcctNum + "/orders";
                var req = new HttpRequestMessage(HttpMethod.Post, sURI);
                string sPostData = Newtonsoft.Json.JsonConvert.SerializeObject(tto, Newtonsoft.Json.Formatting.Indented);
                req.Content = new StringContent(sPostData, Encoding.UTF8, "application/json");
                HttpContent hc = JsonContent.Create(sPostData);
                var response = await httpClient.PostAsync(sURI, req.Content);
                var content = await response.Content.ReadAsStringAsync();
                TastyBuyingPowerEffectRoot tbperoot = Newtonsoft.Json.JsonConvert.DeserializeObject<TastyBuyingPowerEffectRoot>(content);
                tbpe = tbperoot.data;
                return tbpe;
            }
            catch (Exception ex)
            {
                return tbpe;
            }
        }




    }
}
