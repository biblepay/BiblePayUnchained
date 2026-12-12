using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using BBPModelShared.Quant;

namespace BBP.CORE.API.Brokerage.News
{
    // News for the Quant Home widget: headlines per symbol (cached briefly) and a readable copy of an article.
    // Most news sites send X-Frame-Options/frame-ancestors, so the Widget can't frame the original page; instead the API
    // fetches it and keeps only headings, paragraphs and list items as encoded text (no scripts, styles, links or images).
    // Only links this service handed out in a headline list can be fetched, so it can't be used to reach arbitrary
    // (or internal) addresses; each hop of a redirect is checked too.
    public static class ArticleReader
    {
        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(15),
            MaxResponseContentBufferSize = 4 * 1024 * 1024,
        };

        private static readonly TimeSpan HeadlineTtl = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ArticleTtl = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan LinkTtl = TimeSpan.FromHours(12);

        private static readonly ConcurrentDictionary<string, (DateTime At, List<QuantNewsItem> Items)> _headlines = new();
        private static readonly ConcurrentDictionary<string, (DateTime At, QuantArticleResponse Article)> _articles = new();
        private static readonly ConcurrentDictionary<string, DateTime> _servedLinks = new();

        public static async Task<List<QuantNewsItem>> GetHeadlines(string sSymbol, int nMax = 25)
        {
            if (_headlines.TryGetValue(sSymbol, out var c) && DateTime.UtcNow - c.At < HeadlineTtl) return c.Items;

            List<NewsItem> raw = await RssNewsProvider.GetHeadlines(sSymbol, nMax);
            var items = raw
                .Where(n => IsHttp(n.Link) && n.Title.Trim() != "")
                .Select(n => new QuantNewsItem
                {
                    Title = WebUtility.HtmlDecode(n.Title).Trim(),
                    Link = n.Link.Trim(),
                    Published = n.Published,
                    Summary = Clean(StripTags(n.Summary)),
                    Source = SiteOf(n.Link),
                })
                .OrderByDescending(n => n.Published ?? DateTime.MinValue)
                .ToList();

            DateTime now = DateTime.UtcNow;
            foreach (var n in items) _servedLinks[n.Link] = now;
            _headlines[sSymbol] = (now, items);
            Prune();
            return items;
        }

        public static async Task<QuantArticleResponse> GetArticle(string sUrl)
        {
            sUrl = (sUrl ?? "").Trim();
            var resp = new QuantArticleResponse { Url = sUrl, Site = SiteOf(sUrl) };
            if (!_servedLinks.TryGetValue(sUrl, out DateTime served) || DateTime.UtcNow - served > LinkTtl)
            {
                resp.Error = "That article is no longer in the headline list; please refresh the news.";
                return resp;
            }
            if (_articles.TryGetValue(sUrl, out var c) && DateTime.UtcNow - c.At < ArticleTtl) return c.Article;

            string sHtml = await Fetch(sUrl);
            resp.Title = Clean(StripTags(
                Match1(sHtml, @"<meta[^>]+property=[""']og:title[""'][^>]+content=[""']([^""']*)[""']")
                ?? Match1(sHtml, @"<title[^>]*>(.*?)</title>") ?? ""));
            resp.Html = Extract(sHtml);
            if (resp.Html == "") resp.Error = "Couldn't capture this article's text; use Open original.";
            _articles[sUrl] = (DateTime.UtcNow, resp);
            return resp;
        }

        // Follows up to 5 redirects by hand, checking that every hop is http(s) on a public address.
        private static async Task<string> Fetch(string sUrl)
        {
            Uri uri = new Uri(sUrl);
            for (int nHop = 0; nHop < 6; nHop++)
            {
                if (!await IsPublic(uri)) throw new InvalidOperationException("Blocked address: " + uri.Host);
                using var req = new HttpRequestMessage(HttpMethod.Get, uri);
                req.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120 Safari/537.36");
                req.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml");
                using var r = await _http.SendAsync(req);
                int nCode = (int)r.StatusCode;
                if (nCode >= 300 && nCode < 400 && r.Headers.Location != null)
                {
                    uri = r.Headers.Location.IsAbsoluteUri ? r.Headers.Location : new Uri(uri, r.Headers.Location);
                    continue;
                }
                r.EnsureSuccessStatusCode();
                return await r.Content.ReadAsStringAsync();
            }
            throw new InvalidOperationException("Too many redirects.");
        }

        private static async Task<bool> IsPublic(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return false;
            IPAddress[] addrs;
            try { addrs = await Dns.GetHostAddressesAsync(uri.DnsSafeHost); }
            catch { return false; }
            return addrs.Length > 0 && addrs.All(a => !IsPrivate(a));
        }

        private static bool IsPrivate(IPAddress a)
        {
            if (IPAddress.IsLoopback(a)) return true;
            if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
            if (a.AddressFamily == AddressFamily.InterNetworkV6)
                return a.IsIPv6LinkLocal || a.IsIPv6SiteLocal || a.IsIPv6Multicast || a.Equals(IPAddress.IPv6None)
                    || (a.GetAddressBytes()[0] & 0xFE) == 0xFC;   // fc00::/7 unique local
            byte[] b = a.GetAddressBytes();
            return b[0] == 10 || b[0] == 127 || b[0] == 0
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 169 && b[1] == 254)
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127)
                || b[0] >= 224;
        }

        // Keeps the article's headings, paragraphs, list items and quotes as encoded text.
        private static string Extract(string sHtml)
        {
            const RegexOptions O = RegexOptions.IgnoreCase | RegexOptions.Singleline;
            string s = Regex.Replace(sHtml, @"<!--.*?-->", " ", O);
            s = Regex.Replace(s, @"<(script|style|noscript|svg|nav|header|footer|aside|form|figure|iframe|button)\b.*?</\1\s*>", " ", O);

            // The longest <article> (or <main>) is usually the story; fall back to the whole body.
            string region = Regex.Matches(s, @"<article\b.*?</article\s*>", O).Select(m => m.Value).OrderByDescending(v => v.Length).FirstOrDefault()
                ?? Regex.Match(s, @"<main\b.*?</main\s*>", O).Value;
            if (region.Length < 500) region = s;

            var sb = new StringBuilder();
            int nBlocks = 0, nChars = 0;
            foreach (Match m in Regex.Matches(region, @"<(p|h1|h2|h3|h4|li|blockquote)\b[^>]*>(.*?)</\1\s*>", O))
            {
                string sTag = m.Groups[1].Value.ToLowerInvariant();
                string sText = Clean(StripTags(m.Groups[2].Value));
                if (sTag == "p" && sText.Length < 25) continue;      // bylines, share buttons, captions
                if (sText.Length < 3) continue;
                if (sTag == "h1") sTag = "h2";
                sb.Append('<').Append(sTag).Append('>').Append(WebUtility.HtmlEncode(sText)).Append("</").Append(sTag).Append('>');
                nChars += sText.Length;
                if (++nBlocks >= 250 || nChars > 60000) break;
            }
            return nChars < 200 ? "" : sb.ToString();
        }

        private static string StripTags(string s) => Regex.Replace(s ?? "", @"<[^>]*>", " ");

        private static string Clean(string s) => Regex.Replace(WebUtility.HtmlDecode(s ?? ""), @"\s+", " ").Trim();

        private static string? Match1(string s, string sPattern)
        {
            Match m = Regex.Match(s, sPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return m.Success ? m.Groups[1].Value : null;
        }

        private static bool IsHttp(string s) =>
            Uri.TryCreate(s?.Trim(), UriKind.Absolute, out Uri? u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

        private static string SiteOf(string s) =>
            Uri.TryCreate(s?.Trim(), UriKind.Absolute, out Uri? u) ? Regex.Replace(u.Host, @"^www\.", "") : "";

        private static void Prune()
        {
            DateTime now = DateTime.UtcNow;
            foreach (var kv in _servedLinks) if (now - kv.Value > LinkTtl) _servedLinks.TryRemove(kv.Key, out _);
            foreach (var kv in _articles) if (now - kv.Value.At > ArticleTtl) _articles.TryRemove(kv.Key, out _);
            foreach (var kv in _headlines) if (now - kv.Value.At > HeadlineTtl) _headlines.TryRemove(kv.Key, out _);
        }
    }
}
