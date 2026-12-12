using BBP.OPTIONS.API.Utilities.TastyTrade;
using Newtonsoft.Json.Linq;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Thin REST client for the TastyTrade API, for the Quant product.
    // Kept apart from BBP code on purpose: it only needs an OAuth access token (from TastyTradeOAuth) and returns
    // TastyTrade's own JSON. Typed models come later, once we know which fields the Quant UI needs.
    // Note: /market-data and /market-metrics are not served by the cert sandbox, so these calls target production.
    public static class TastyClient
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private const string UserAgent = "bbp-quant/1.0";

        public static string BaseUrl(bool fTestNet) => fTestNet ? TastyTradeOAuth.TTAPIBaseURL_TEST : TastyTradeOAuth.TTAPIBaseURL;

        // GET a TastyTrade path and return the parsed JSON. Throws TastyApiException with TastyTrade's error body on failure.
        public static Task<JToken> GetAsync(bool fTestNet, string sPathAndQuery) =>
            SendAsync(fTestNet, HttpMethod.Get, sPathAndQuery, null);

        // POST / PUT / DELETE (orders). jBody is sent as JSON. Throws TastyApiException with TastyTrade's error body.
        public static async Task<JToken> SendAsync(bool fTestNet, HttpMethod method, string sPathAndQuery, JToken? jBody)
        {
            var ck = await TastyTradeOAuth.GetRefreshToken(fTestNet);
            if (ck == null || string.IsNullOrEmpty(ck.Value))
            {
                throw new TastyApiException(401, "No TastyTrade access token (refresh failed; see the log).");
            }

            using var req = new HttpRequestMessage(method, BaseUrl(fTestNet) + sPathAndQuery);
            req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + ck.Value);
            req.Headers.TryAddWithoutValidation("Accept", "application/json");
            req.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
            if (jBody != null)
            {
                req.Content = new StringContent(jBody.ToString(Newtonsoft.Json.Formatting.None), System.Text.Encoding.UTF8, "application/json");
            }

            using var resp = await _http.SendAsync(req);
            string sBody = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode)
            {
                throw new TastyApiException((int)resp.StatusCode, sBody);
            }
            return string.IsNullOrWhiteSpace(sBody) ? new JObject() : JToken.Parse(sBody);
        }

        private static string Csv(IEnumerable<string> symbols) =>
            string.Join(",", symbols.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => Uri.EscapeDataString(s.Trim())));

        // Quote snapshot (bid/ask/mid/mark/last/volume, day high/low...). Max 100 symbols in all. Funded accounts only.
        public static Task<JToken> GetQuotes(bool fTestNet, IEnumerable<string> equities, IEnumerable<string>? equityOptions = null, IEnumerable<string>? indexes = null)
        {
            var parts = new List<string>();
            if (equities.Any()) parts.Add("equity=" + Csv(equities));
            if (equityOptions != null && equityOptions.Any()) parts.Add("equity-option=" + Csv(equityOptions));
            if (indexes != null && indexes.Any()) parts.Add("index=" + Csv(indexes));
            return GetAsync(fTestNet, "/market-data/by-type?" + string.Join("&", parts));
        }

        // Chain grouped by expiration, then strike (call/put OCC symbols and streamer symbols per strike): fits a strike picker.
        public static Task<JToken> GetOptionChainNested(bool fTestNet, string sSymbol) =>
            GetAsync(fTestNet, "/option-chains/" + Uri.EscapeDataString(sSymbol) + "/nested");

        // Equity instrument details, including its streamer-symbol for DXLink.
        public static Task<JToken> GetEquity(bool fTestNet, string sSymbol) =>
            GetAsync(fTestNet, "/instruments/equities/" + Uri.EscapeDataString(sSymbol));

        // IV rank / IV percentile / liquidity / earnings, per underlying.
        public static Task<JToken> GetMarketMetrics(bool fTestNet, IEnumerable<string> symbols) =>
            GetAsync(fTestNet, "/market-metrics?symbols=" + Csv(symbols));

        // Symbol lookup for the symbol picker.
        public static Task<JToken> SearchSymbols(bool fTestNet, string sText) =>
            GetAsync(fTestNet, "/symbols/search/" + Uri.EscapeDataString(sText));

        // The user's own watchlists, and TastyTrade's public ones: candidates for the left-hand symbol list.
        public static Task<JToken> GetWatchlists(bool fTestNet) => GetAsync(fTestNet, "/watchlists");
        public static Task<JToken> GetPublicWatchlists(bool fTestNet) => GetAsync(fTestNet, "/public-watchlists");

        // DXLink credentials: { token, dxlink-url, level }. Valid 24 hours.
        public static async Task<(string Token, string Url, string Level)> GetQuoteToken(bool fTestNet)
        {
            JToken j = await GetAsync(fTestNet, "/api-quote-tokens");
            JToken d = j["data"] ?? j;
            return (d.Value<string>("token") ?? "", d.Value<string>("dxlink-url") ?? "", d.Value<string>("level") ?? "");
        }
    }

    public class TastyApiException : Exception
    {
        public int StatusCode { get; }
        public string Body { get; }
        public TastyApiException(int nStatus, string sBody) : base("TastyTrade API error " + nStatus + ": " + sBody)
        {
            StatusCode = nStatus;
            Body = sBody;
        }

        // TastyTrade's own words for the user: {"error":{"message":..., "errors":[{"message":...}]}}.
        public string BrokerMessage
        {
            get
            {
                try
                {
                    JToken e = JToken.Parse(Body)["error"] ?? new JObject();
                    var parts = new List<string>();
                    string? s = e.Value<string>("message");
                    if (!string.IsNullOrEmpty(s)) parts.Add(s);
                    foreach (JToken x in (e["errors"] as JArray) ?? new JArray())
                    {
                        string? m = x.Value<string>("message") ?? x.Value<string>("reason");
                        if (!string.IsNullOrEmpty(m) && !parts.Contains(m)) parts.Add(m);
                    }
                    if (parts.Count > 0) return string.Join(" ", parts);
                }
                catch (Exception) { /* not the usual error JSON: use the generic message below */ }
                return "TastyTrade error " + StatusCode + ".";
            }
        }
    }
}
