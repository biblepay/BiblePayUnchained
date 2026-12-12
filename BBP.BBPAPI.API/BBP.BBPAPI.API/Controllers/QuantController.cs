using BBP.CORE.API.Brokerage.News;
using BBP.CORE.API.Brokerage.TastyTrade;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static BBP.CORE.API.Internal.BaseApiController;

namespace bbp.core.api.Controllers;

// Groundwork for the Quant product (thinkorswim-style trade page): proves we can get each piece of data the first tab needs.
// Test endpoints only: [DebugLocalOnly] answers only with a debugger attached and a request from this machine (404 otherwise).
// All are read-only GETs against the production TastyTrade account; nothing here places or previews orders.
//   GET /api/quant/test/all/AAPL            one-stop check of everything below, with counts and a sample of each
//   GET /api/quant/test/quote/AAPL,SPY      REST quote snapshot
//   GET /api/quant/test/chain/AAPL?expirations=3
//   GET /api/quant/test/candles/AAPL?period=1d&days=180   (period: 1m, 5m, 15m, 1h, 1d, 1w)
//   GET /api/quant/test/stream/AAPL         DXLink live Quote/Trade/Summary snapshot
//   GET /api/quant/test/news/AAPL
//   GET /api/quant/test/search/APP
//   GET /api/quant/test/metrics/AAPL,SPY
//   GET /api/quant/test/watchlists
//   GET /api/quant/test/hub                 MarketDataHub status (connection, events/sec, leased symbols)
//   GET /api/quant/test/hubquote/SPY,QQQ?delay=0   quotes from the hub cache (subscribes them for 60s)
//   GET /api/quant/test/parity?universe=pub:Liquid%20Symbols&easy=0   hard-to-borrow put-call parity scan
[ApiController]
[Route("api/quant/test")]
[DebugLocalOnly]
public class QuantController : ControllerBase
{
    private const bool TestNet = false;   // the cert sandbox does not serve market data

    private static IEnumerable<string> SplitSymbols(string s) =>
        s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(x => x.ToUpperInvariant());

    private ContentResult Json(object o) =>
        Content(o is JToken j ? j.ToString(Formatting.Indented) : JsonConvert.SerializeObject(o, Formatting.Indented), "application/json");

    private async Task<IActionResult> Run(Func<Task<object>> f)
    {
        try
        {
            return Json(await f());
        }
        catch (TastyApiException ex)
        {
            return StatusCode(502, new { source = "tastytrade", status = ex.StatusCode, body = ex.Body });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.GetType().Name, message = ex.Message });
        }
    }

    //   GET /api/quant/test/chainsig     chain object signature rules (v2 content signature, freshness, cutover, duplicates)
    [HttpGet("chainsig")]
    public Task<IActionResult> ChainSig() =>
        Run(() => Task.FromResult(BBP.CORE.API.Utilities.QuorumUtils.TestChainSignatures()));

    [HttpGet("quote/{symbols}")]
    public Task<IActionResult> Quote(string symbols) =>
        Run(async () => await TastyClient.GetQuotes(TestNet, SplitSymbols(symbols)));

    [HttpGet("chain/{symbol}")]
    public Task<IActionResult> Chain(string symbol, int expirations = 3) =>
        Run(async () => TrimChain(await TastyClient.GetOptionChainNested(TestNet, symbol.ToUpperInvariant()), expirations));

    [HttpGet("candles/{symbol}")]
    public Task<IActionResult> Candles(string symbol, string period = "1d", int days = 180) =>
        Run(async () =>
        {
            long nFrom = DateTimeOffset.UtcNow.AddDays(-days).ToUnixTimeMilliseconds();
            var snap = await DxLinkClient.Snapshot(TestNet, new List<DxLinkClient.Subscription>
            {
                new() { Type = "Candle", Symbol = DxLinkClient.CandleSymbol(symbol.ToUpperInvariant(), period), FromTime = nFrom }
            }, nIdleMs: 2000, nMaxMs: 20000);
            var candles = snap.Events
                .Where(e => e.TryGetValue("time", out var t) && t != null)
                .OrderBy(e => Convert.ToInt64(e["time"]))
                .Select(e => new
                {
                    time = DateTimeOffset.FromUnixTimeMilliseconds(Convert.ToInt64(e["time"])).UtcDateTime,
                    open = e.GetValueOrDefault("open"),
                    high = e.GetValueOrDefault("high"),
                    low = e.GetValueOrDefault("low"),
                    close = e.GetValueOrDefault("close"),
                    volume = e.GetValueOrDefault("volume"),
                })
                .ToList();
            return new { snap.Level, count = candles.Count, first = candles.FirstOrDefault(), last = candles.LastOrDefault(), snap.Errors, snap.Protocol, candles };
        });

    [HttpGet("stream/{symbol}")]
    public Task<IActionResult> Stream(string symbol) =>
        Run(async () =>
        {
            string s = symbol.ToUpperInvariant();
            return await DxLinkClient.Snapshot(TestNet, new List<DxLinkClient.Subscription>
            {
                new() { Type = "Quote", Symbol = s },
                new() { Type = "Trade", Symbol = s },
                new() { Type = "Summary", Symbol = s },
            });
        });

    // Market data hub: connection state, event rate, and each leased symbol.
    [HttpGet("hub")]
    public IActionResult Hub() =>
        MarketDataHub.Instance == null ? StatusCode(503, "MarketDataHub not running")
            : Json(new { feed = MarketDataHub.Instance.GetStatus(), pushClients = BBP.CORE.API.Brokerage.Streaming.QuantStreamRegistry.GetStatus() });

    // Quotes from the hub's cache (this also subscribes them / extends their 60s lease). delay = seconds in the past.
    [HttpGet("hubquote/{symbols}")]
    public IActionResult HubQuote(string symbols, int delay = 0) =>
        MarketDataHub.Instance == null ? StatusCode(503, "MarketDataHub not running") : Json(MarketDataHub.Instance.GetQuotes(SplitSymbols(symbols), delay));

    // Weekly option quotes for Symbol2025 into dboptions.dbo.OptionsData (WeeklyOptionsService). Starts the whole load
    // in the background; outside Friday 4:30 - 8 PM New York it does nothing unless force=1 (then stamped today).
    //   GET /api/quant/test/weeklyoptions               GET /api/quant/test/weeklyoptions?force=1&symbol=SPY
    //   GET /api/quant/test/weeklyoptions/status
    [HttpGet("weeklyoptions")]
    public IActionResult WeeklyOptions(int force = 0, string symbol = "") =>
        Json(new { message = WeeklyOptionsService.Start(force == 1, symbol) });

    [HttpGet("weeklyoptions/status")]
    public IActionResult WeeklyOptionsStatus() => Json(new { status = WeeklyOptionsService.Status });

    //   GET /api/quant/test/canslim?universe=sec:all     CANSLIM growth scan (default minimums: 25/25/25/15, US only)
    [HttpGet("canslim")]
    public Task<IActionResult> Canslim(string universe = "sec:all", double epsq = 25, double salesq = 25, double epsy = 25, double roe = 15, int us = 1) =>
        Run(async () => await CanslimService.Run(TestNet, "", new BBPModelShared.Quant.QuantCanslimRequest
            { Universe = universe, EpsQMin = epsq, SalesQMin = salesq, EpsYMin = epsy, RoeMin = roe, UsOnly = us != 0 }));

    //   GET /api/quant/test/parity?universe=pub:Liquid%20Symbols&easy=0     hard-to-borrow parity scan of a public list
    [HttpGet("parity")]
    public Task<IActionResult> Parity(string universe = "pub:Liquid Symbols", int easy = 0, double minprice = 10) =>
        Run(async () => await ParityScanService.Run(TestNet, "", universe, easy != 0, minprice));

    [HttpGet("news/{symbol}")]
    public Task<IActionResult> News(string symbol) =>
        Run(async () => await RssNewsProvider.GetHeadlines(symbol.ToUpperInvariant()));

    [HttpGet("search/{text}")]
    public Task<IActionResult> Search(string text) =>
        Run(async () => await TastyClient.SearchSymbols(TestNet, text));

    [HttpGet("metrics/{symbols}")]
    public Task<IActionResult> Metrics(string symbols) =>
        Run(async () => await TastyClient.GetMarketMetrics(TestNet, SplitSymbols(symbols)));

    [HttpGet("watchlists")]
    public Task<IActionResult> Watchlists() =>
        Run(async () => new
        {
            mine = await TastyClient.GetWatchlists(TestNet),
            publicLists = await TastyClient.GetPublicWatchlists(TestNet),
        });

    // Runs every check for one symbol and reports pass/fail per piece, so one call shows what works.
    [HttpGet("all/{symbol}")]
    public async Task<IActionResult> All(string symbol)
    {
        string s = symbol.ToUpperInvariant();
        var report = new JObject { ["symbol"] = s, ["checkedAtUtc"] = DateTime.UtcNow };

        async Task Check(string sName, Func<Task<JToken>> f)
        {
            try
            {
                report[sName] = new JObject { ["ok"] = true, ["result"] = await f() };
            }
            catch (Exception ex)
            {
                report[sName] = new JObject { ["ok"] = false, ["error"] = ex is TastyApiException t ? t.Message : ex.GetType().Name + ": " + ex.Message };
            }
        }

        double? nUnderlying = null;
        JToken? chain = null;

        await Check("quote", async () =>
        {
            JToken q = await TastyClient.GetQuotes(TestNet, new[] { s });
            JToken? item = q["data"]?["items"]?.FirstOrDefault();
            nUnderlying = ToDouble(item?["mark"]) ?? ToDouble(item?["last"]);
            return item ?? q;
        });

        await Check("chain", async () =>
        {
            chain = await TastyClient.GetOptionChainNested(TestNet, s);
            var exps = Expirations(chain);
            return new JObject
            {
                ["expirationCount"] = exps.Count,
                ["firstExpiration"] = exps.FirstOrDefault()?["expiration-date"],
                ["strikesInFirstExpiration"] = (exps.FirstOrDefault()?["strikes"] as JArray)?.Count ?? 0,
            };
        });

        // A near-the-money call from the first expiration, to prove option quotes and greeks come back too.
        JToken? atm = PickAtmStrike(chain, nUnderlying);
        string? sCall = atm?.Value<string>("call");
        string? sCallStreamer = atm?.Value<string>("call-streamer-symbol");

        await Check("optionQuote", async () =>
        {
            if (sCall == null) throw new Exception("No strike found in the chain to test with.");
            JToken q = await TastyClient.GetQuotes(TestNet, Array.Empty<string>(), new[] { sCall });
            return q["data"]?["items"]?.FirstOrDefault() ?? q;
        });

        await Check("candles", async () =>
        {
            var snap = await DxLinkClient.Snapshot(TestNet, new List<DxLinkClient.Subscription>
            {
                new() { Type = "Candle", Symbol = DxLinkClient.CandleSymbol(s, "1d"), FromTime = DateTimeOffset.UtcNow.AddDays(-90).ToUnixTimeMilliseconds() }
            }, nIdleMs: 2000, nMaxMs: 20000);
            if (snap.Events.Count == 0) throw new Exception("No candles. " + string.Join(" | ", snap.Errors) + " Protocol: " + string.Join(",", snap.Protocol));
            return new JObject { ["level"] = snap.Level, ["dailyCandles"] = snap.Events.Count, ["sample"] = JToken.FromObject(snap.Events.Last()) };
        });

        await Check("streamGreeks", async () =>
        {
            if (sCallStreamer == null) throw new Exception("No option streamer symbol to test with.");
            var snap = await DxLinkClient.Snapshot(TestNet, new List<DxLinkClient.Subscription>
            {
                new() { Type = "Quote", Symbol = sCallStreamer },
                new() { Type = "Greeks", Symbol = sCallStreamer },
            });
            if (snap.Events.Count == 0) throw new Exception("No events. " + string.Join(" | ", snap.Errors));
            return JToken.FromObject(snap.Events);
        });

        await Check("metrics", async () =>
        {
            JToken m = await TastyClient.GetMarketMetrics(TestNet, new[] { s });
            return m["data"]?["items"]?.FirstOrDefault() ?? m;
        });

        await Check("search", async () =>
        {
            JToken r = await TastyClient.SearchSymbols(TestNet, s);
            return new JObject { ["matches"] = (r["data"]?["items"] as JArray)?.Count ?? 0, ["first"] = r["data"]?["items"]?.FirstOrDefault() };
        });

        await Check("watchlists", async () =>
        {
            JToken mine = await TastyClient.GetWatchlists(TestNet);
            JToken pub = await TastyClient.GetPublicWatchlists(TestNet);
            return new JObject
            {
                ["mine"] = new JArray(((mine["data"]?["items"] as JArray) ?? new JArray()).Select(w => w["name"])),
                ["public"] = new JArray(((pub["data"]?["items"] as JArray) ?? new JArray()).Select(w => w["name"])),
            };
        });

        await Check("news", async () =>
        {
            var news = await RssNewsProvider.GetHeadlines(s, 5);
            return JToken.FromObject(news.Select(n => new { n.Published, n.Title, n.Source }));
        });

        return Json(report);
    }

    // ----- helpers for the nested chain: data.items[0].expirations[].strikes[] -----

    private static List<JToken> Expirations(JToken? chain) =>
        (chain?["data"]?["items"]?.FirstOrDefault()?["expirations"] as JArray)?.ToList() ?? new List<JToken>();

    private static JToken? PickAtmStrike(JToken? chain, double? nUnderlying)
    {
        // Skip a same-day expiration if there is a later one: 0DTE quotes can be empty after the close.
        var exps = Expirations(chain);
        var exp = exps.FirstOrDefault(e => (e.Value<int?>("days-to-expiration") ?? 0) > 0) ?? exps.FirstOrDefault();
        var strikes = (exp?["strikes"] as JArray)?.ToList();
        if (strikes == null || strikes.Count == 0) return null;
        if (nUnderlying == null) return strikes[strikes.Count / 2];
        return strikes.OrderBy(k => Math.Abs((ToDouble(k["strike-price"]) ?? 0) - nUnderlying.Value)).First();
    }

    private static JToken TrimChain(JToken chain, int nExpirations)
    {
        if (chain["data"]?["items"] is JArray items)
        {
            foreach (var item in items)
            {
                if (item["expirations"] is JArray exps)
                {
                    item["expirationCountTotal"] = exps.Count;
                    item["expirations"] = new JArray(exps.Take(Math.Max(1, nExpirations)));
                }
            }
        }
        return chain;
    }

    private static double? ToDouble(JToken? t) =>
        t != null && double.TryParse(t.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
}
