using System.Xml.Linq;

namespace BBP.CORE.API.Brokerage.News
{
    public class NewsItem
    {
        public string Title { get; set; } = "";
        public string Link { get; set; } = "";
        public DateTime? Published { get; set; }
        public string Summary { get; set; } = "";
        public string Source { get; set; } = "";
    }

    // TastyTrade's API has no news/headlines endpoint, so news comes from elsewhere.
    // This reads a per-symbol RSS feed, which needs no key: enough to prove a news pane is possible.
    // Yahoo's feed is unofficial and can change or be withdrawn; for production, swap in a licensed source
    // (e.g. Finnhub, Alpaca/Benzinga, Polygon) behind the same GetHeadlines shape.
    public static class RssNewsProvider
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private const string FeedUrl = "https://feeds.finance.yahoo.com/rss/2.0/headline?s={0}&region=US&lang=en-US";

        public static async Task<List<NewsItem>> GetHeadlines(string sSymbol, int nMax = 25)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, string.Format(FeedUrl, Uri.EscapeDataString(sSymbol)));
            req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; bbp-quant/1.0)");
            using var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            string sXml = await resp.Content.ReadAsStringAsync();

            var doc = XDocument.Parse(sXml);
            return doc.Descendants("item")
                .Select(i => new NewsItem
                {
                    Title = (string?)i.Element("title") ?? "",
                    Link = (string?)i.Element("link") ?? "",
                    Summary = (string?)i.Element("description") ?? "",
                    Published = DateTime.TryParse((string?)i.Element("pubDate"), out var dt) ? dt.ToUniversalTime() : null,
                    Source = "Yahoo Finance RSS",
                })
                .Take(nMax)
                .ToList();
        }
    }
}
