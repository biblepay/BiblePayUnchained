using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Scan tab, stage 1. TastyTrade has no market-wide screener, so a scan takes a list (a TastyTrade public watchlist
    // or one of the user's own) and asks /market-metrics for every symbol in it, in batches; the page filters and sorts.
    // Per-symbol results are cached for a few minutes (TastyTrade updates IV rank and friends a few times an hour), so
    // rescanning, or scanning overlapping lists, costs little.
    public static class ScannerService
    {
        public const int MaxSymbols = 3500;         // Russell 2000 and 3000 fit whole
        private const int Batch = 100;              // symbols per /market-metrics call
        private const int Parallel = 4;             // calls in flight at once
        private static readonly TimeSpan RowTtl = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan ListTtl = TimeSpan.FromHours(1);

        private static readonly ConcurrentDictionary<string, (DateTime At, QuantScanRow Row)> _rows = new();
        private static (DateTime At, List<(string Name, List<string> Symbols)> Lists)? _public;
        private static readonly SemaphoreSlim _publicLock = new(1, 1);

        // TastyTrade's public watchlists (stocks, ETFs and indexes only), then the user's own.
        public static async Task<QuantScanUniversesResponse> GetUniverses(bool fTestNet, string sUserId)
        {
            var resp = new QuantScanUniversesResponse();
            foreach (var w in WatchlistStore.GetAll(sUserId))
            {
                resp.Universes.Add(new QuantScanUniverse { Key = "wl:" + w.Id, Name = w.Name, Group = "My watchlists", Count = w.Symbols.Count });
            }
            foreach (var p in (await PublicLists(fTestNet)).Where(p => p.Symbols.Count > 0).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
            {
                resp.Universes.Add(new QuantScanUniverse { Key = "pub:" + p.Name, Name = p.Name, Group = "TastyTrade", Count = p.Symbols.Count });
            }
            return resp;
        }

        public static async Task<QuantScanResponse> Run(bool fTestNet, string sUserId, string sKey)
        {
            var resp = new QuantScanResponse { Universe = sKey, AtUtc = DateTime.UtcNow };
            var (symbols, sName, nSkipped) = await Resolve(fTestNet, sUserId, sKey);
            resp.UniverseName = sName;
            resp.Skipped = nSkipped;
            if (symbols == null)
            {
                resp.Error = "That list no longer exists; please pick another.";
                return resp;
            }
            resp.Asked = symbols.Count;

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var (rows, nFetched, nFailed, sLastError) = await RowsFor(fTestNet, symbols);
            resp.Rows = rows;
            if (resp.Rows.Count == 0 && nFailed > 0) resp.Error = "Market metrics service error (" + sLastError + ").";
            BMSCommon.Common.Log("Quant scan " + resp.UniverseName + ": " + resp.Rows.Count + "/" + symbols.Count + " rows, "
                + nFetched + " fetched, " + nFailed + " batches failed, " + sw.ElapsedMilliseconds + " ms");
            return resp;
        }

        // A list key's symbols (null: no such list), its name, and how many of its symbols were left out (futures,
        // crypto, past the cap).
        internal static async Task<(List<string>? Symbols, string Name, int Skipped)> Resolve(bool fTestNet, string sUserId, string sKey)
        {
            List<string>? symbols = null;
            string sName = "";
            int nSkipped = 0;
            if (sKey.StartsWith("wl:"))
            {
                var w = WatchlistStore.GetAll(sUserId).FirstOrDefault(x => "wl:" + x.Id == sKey);
                if (w != null) { symbols = w.Symbols.Where(Scannable).ToList(); sName = w.Name; nSkipped = w.Symbols.Count - symbols.Count; }
            }
            else if (sKey.StartsWith("pub:"))
            {
                var p = (await PublicLists(fTestNet)).FirstOrDefault(x => "pub:" + x.Name == sKey);
                if (p.Symbols != null) { symbols = p.Symbols; sName = p.Name; }
            }
            if (symbols == null) return (null, sName, 0);
            symbols = symbols.Distinct().ToList();
            if (symbols.Count > MaxSymbols)
            {
                nSkipped += symbols.Count - MaxSymbols;
                symbols = symbols.Take(MaxSymbols).ToList();
            }
            return (symbols, sName, nSkipped);
        }

        // Market metrics for these symbols (cached a few minutes each), in their order; symbols without metrics are left out.
        internal static async Task<(List<QuantScanRow> Rows, int Fetched, int Failed, string LastError)> RowsFor(bool fTestNet, List<string> symbols)
        {
            DateTime now = DateTime.UtcNow;
            var need = symbols.Where(s => !_rows.TryGetValue(s, out var c) || now - c.At > RowTtl).ToList();
            int nFailed = 0;
            string sLastError = "";
            using (var gate = new SemaphoreSlim(Parallel))
            {
                var tasks = need.Chunk(Batch).Select(async chunk =>
                {
                    await gate.WaitAsync();
                    try
                    {
                        JToken j = await TastyClient.GetMarketMetrics(fTestNet, chunk);
                        DateTime at = DateTime.UtcNow;
                        foreach (JToken item in (j["data"]?["items"] as JArray) ?? new JArray())
                        {
                            QuantScanRow r = ToRow(item, at);
                            if (r.Symbol != "") _rows[r.Symbol] = (at, r);
                        }
                    }
                    catch (Exception ex)
                    {
                        Interlocked.Increment(ref nFailed);
                        sLastError = ex is TastyApiException t ? "TastyTrade error " + t.StatusCode : ex.Message;
                        BMSCommon.Common.Log("Quant scan batch: " + ex.Message);
                    }
                    finally
                    {
                        gate.Release();
                    }
                }).ToList();
                await Task.WhenAll(tasks);
            }

            var rows = new List<QuantScanRow>();
            foreach (string s in symbols)
            {
                if (_rows.TryGetValue(s, out var c)) rows.Add(c.Row);
            }
            return (rows, need.Count, nFailed, sLastError);
        }

        // Futures (/ES), crypto (BTC/USD) and other symbols with a slash have no equity option metrics.
        private static bool Scannable(string s) => !string.IsNullOrWhiteSpace(s) && !s.Contains('/');

        private static async Task<List<(string Name, List<string> Symbols)>> PublicLists(bool fTestNet)
        {
            var c = _public;
            if (c.HasValue && DateTime.UtcNow - c.Value.At < ListTtl) return c.Value.Lists;
            await _publicLock.WaitAsync();
            try
            {
                c = _public;
                if (c.HasValue && DateTime.UtcNow - c.Value.At < ListTtl) return c.Value.Lists;
                JToken j = await TastyClient.GetPublicWatchlists(fTestNet);
                var lists = new List<(string Name, List<string> Symbols)>();
                foreach (JToken w in (j["data"]?["items"] as JArray) ?? new JArray())
                {
                    string sName = w.Value<string>("name") ?? "";
                    if (sName == "") continue;
                    var syms = ((w["watchlist-entries"] as JArray) ?? new JArray())
                        .Where(e => { string t = e.Value<string>("instrument-type") ?? "Equity"; return t == "Equity" || t == "Index"; })
                        .Select(e => (e.Value<string>("symbol") ?? "").Trim().ToUpperInvariant())
                        .Where(Scannable)
                        .Distinct()
                        .ToList();
                    lists.Add((sName, syms));
                }
                _public = (DateTime.UtcNow, lists);
                return lists;
            }
            finally
            {
                _publicLock.Release();
            }
        }

        private static QuantScanRow ToRow(JToken j, DateTime atUtc)
        {
            var r = new QuantScanRow
            {
                Symbol = (j.Value<string>("symbol") ?? "").Trim().ToUpperInvariant(),
                IvIndex = Pct(Num(j, "implied-volatility-index")),
                IvRank = Pct(Num(j, "implied-volatility-index-rank") ?? Num(j, "tw-implied-volatility-index-rank")),
                IvPercentile = Pct(Num(j, "implied-volatility-percentile")),
                Iv5dChange = Pct(Num(j, "implied-volatility-index-5-day-change")),
                Hv30 = Num(j, "historical-volatility-30-day"),         // already in percent
                IvHv = Num(j, "iv-hv-30-day-difference"),              // already in vol points
                Beta = Num(j, "beta"),
                CorrSpy = Num(j, "corr-spy-3month"),
                DividendYield = Pct(Num(j, "dividend-yield")),
                MarketCap = Num(j, "market-cap"),
                Sector = j.Value<string>("sector") ?? "",
                Lendability = j.Value<string>("lendability") ?? "",
                BorrowRate = Num(j, "borrow-rate"),
            };
            if (j["earnings"] is JObject eps)
            {
                r.EpsActual = Num(eps, "actual-eps");
                r.EpsConsensus = Num(eps, "consensus-estimate");
            }
            if (r.MarketCap <= 0) r.MarketCap = null;
            if (j["liquidity-rating"] != null && int.TryParse(j["liquidity-rating"]!.ToString(), out int nLiq)) r.Liquidity = nLiq;

            JToken? e = j["earnings"];
            if (e != null && e.Type == JTokenType.Object && (e.Value<bool?>("visible") ?? false)
                && DateTime.TryParse(e.Value<string>("expected-report-date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dEarn)
                && dEarn.Date >= atUtc.Date.AddDays(-1))
            {
                r.EarningsDate = dEarn.Date;
                r.EarningsEstimated = e.Value<bool?>("estimated") ?? false;
            }

            // Term structure from the per-expiration IVs: total variance (iv^2 * t) interpolated linearly in days.
            var pts = new List<(double Days, double Iv)>();
            foreach (JToken x in (j["option-expiration-implied-volatilities"] as JArray) ?? new JArray())
            {
                string sType = x.Value<string>("option-chain-type") ?? "Standard";
                if (!sType.Equals("Standard", StringComparison.OrdinalIgnoreCase)) continue;
                if (!DateTime.TryParse(x.Value<string>("expiration-date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) continue;
                double? iv = Num(x, "implied-volatility");
                double days = (d.Date - atUtc.Date).TotalDays;
                if (iv == null || iv <= 0 || iv > 5 || days < 5) continue;   // the last few days are noise
                pts.Add((days, iv.Value));
            }
            pts = pts.GroupBy(p => p.Days).Select(g => g.First()).OrderBy(p => p.Days).ToList();
            r.Iv30 = Pct(IvAt(pts, 30));
            r.Iv90 = Pct(IvAt(pts, 90));
            if (r.Iv30.HasValue && r.Iv90.HasValue) r.Term = r.Iv90 - r.Iv30;
            return r;
        }

        private static double? IvAt(List<(double Days, double Iv)> pts, double t)
        {
            if (pts.Count == 0) return null;
            if (t <= pts[0].Days) return pts[0].Days - t > 20 ? null : pts[0].Iv;
            if (t >= pts[^1].Days) return t - pts[^1].Days > 30 ? null : pts[^1].Iv;
            for (int i = 1; i < pts.Count; i++)
            {
                if (pts[i].Days < t) continue;
                var (t0, v0) = (pts[i - 1].Days, pts[i - 1].Iv * pts[i - 1].Iv * pts[i - 1].Days);
                var (t1, v1) = (pts[i].Days, pts[i].Iv * pts[i].Iv * pts[i].Days);
                double v = v0 + (v1 - v0) * (t - t0) / (t1 - t0);
                return v > 0 ? Math.Sqrt(v / t) : null;
            }
            return null;
        }

        private static double? Pct(double? d) => d.HasValue ? Math.Round(d.Value * 100, 2) : null;

        private static double? Num(JToken j, string sKey)
        {
            string? s = j[sKey]?.ToString();
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : null;
        }
    }
}
