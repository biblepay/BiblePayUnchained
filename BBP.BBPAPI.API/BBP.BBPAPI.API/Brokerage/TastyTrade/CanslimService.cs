using BBP.CORE.API.Brokerage.Fundamentals;
using BBPModelShared.Quant;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Scan type 3: CANSLIM growth (see QuantCanslimRow). Steps:
    //   1. The symbols: a list (TastyTrade public list or the user's watchlist), or "sec:all" (every SEC filer's main ticker).
    //   2. SEC fundamentals for each (SecFundamentals, cached 12 h); keep those meeting the request's minimums.
    //   3. TastyTrade metrics for those (sector, market cap, liquidity, last EPS vs consensus); drop micro caps.
    //   4. Daily candles for the best MaxCharted by fundamentals (cached 6 h): average volume, 52-week high, relative strength.
    //   5. Score: the average percentile of EPS Q, sales Q, EPS Y, ROE and RS among the rows.
    public static class CanslimService
    {
        public const string AllKey = "sec:all";
        public const string AllName = "All US stocks (SEC filers)";
        private const int MaxCharted = 250;
        private const int SymbolsPerSnapshot = 40;
        private const double MinMarketCap = 300e6;          // only when known: below it the names are rarely liquid
        private static readonly TimeSpan BarsTtl = TimeSpan.FromHours(6);

        private class Bar { public double Close, High, Volume; }
        private static readonly ConcurrentDictionary<string, (DateTime At, List<Bar> Bars)> _bars = new(StringComparer.OrdinalIgnoreCase);
        private static readonly SemaphoreSlim _candleGate = new(1, 1);

        private class Fund
        {
            public string Symbol = "";
            public SecFundamentals.Company Co = null!;
            public QuantCanslimRow Row = new();
            public bool TurnQ, TurnY;    // turned profitable (no growth % to show)
            public bool RoeKnown;        // net income and equity were both in the SEC data (else ROE doesn't filter)
            public double Pre;           // fundamental pre-score, to pick which get candles
        }

        public static async Task<QuantCanslimResponse> Run(bool fTestNet, string sUserId, QuantCanslimRequest req)
        {
            string sKey = (req.Universe ?? "").Trim();
            if (sKey == "") sKey = AllKey;
            var resp = new QuantCanslimResponse { Universe = sKey, AtUtc = DateTime.UtcNow };
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var sec = await SecFundamentals.Get();
            resp.FundamentalsAtUtc = sec.AtUtc;
            if (sec.ByCik.Count == 0) { resp.Error = "SEC fundamentals are not available right now; please try again later."; return resp; }

            // 1. symbols, as TastyTrade writes them
            List<string> symbols;
            if (sKey == AllKey)
            {
                resp.UniverseName = AllName;
                symbols = sec.MainTicker.Where(kv => sec.ByCik.ContainsKey(kv.Key)).Select(kv => kv.Value.Replace('-', '/')).ToList();
            }
            else
            {
                var (list, sName, _) = await ScannerService.Resolve(fTestNet, sUserId, sKey);
                if (list == null) { resp.Error = "That list no longer exists; please pick another."; return resp; }
                resp.UniverseName = sName;
                symbols = list;
            }
            resp.Asked = symbols.Count;

            // 2. fundamentals
            var funds = new List<Fund>();
            foreach (string s in symbols)
            {
                if (!sec.CikByTicker.TryGetValue(SecFundamentals.SecTicker(s), out int nCik) || !sec.ByCik.TryGetValue(nCik, out var co)) continue;
                resp.WithFundamentals++;
                var f = Compute(s, co, sec);
                if (f != null && Passes(f, req)) funds.Add(f);
            }
            resp.PassedFundamentals = funds.Count;

            // 3. metrics
            if (funds.Count > 0)
            {
                var (rows, _, _, _) = await ScannerService.RowsFor(fTestNet, funds.Select(f => f.Symbol).ToList());
                var bySym = rows.ToDictionary(r => r.Symbol, r => r, StringComparer.OrdinalIgnoreCase);
                foreach (var f in funds)
                {
                    if (!bySym.TryGetValue(f.Symbol, out var m)) continue;
                    f.Row.Sector = m.Sector;
                    f.Row.MarketCap = m.MarketCap;
                    f.Row.Liquidity = m.Liquidity;
                    if (m.EpsActual.HasValue && m.EpsConsensus.HasValue && Math.Abs(m.EpsConsensus.Value) > 0.005)
                        f.Row.Surprise = R((m.EpsActual.Value - m.EpsConsensus.Value) / Math.Abs(m.EpsConsensus.Value) * 100);
                }
                funds = funds.Where(f => !(f.Row.MarketCap < MinMarketCap)).ToList();
            }

            // 4. candles for the best by fundamentals
            PreScore(funds);
            var charted = funds.OrderByDescending(f => f.Pre).Take(MaxCharted).ToList();
            resp.Charted = charted.Count;
            var bars = await Bars(fTestNet, charted.Select(f => f.Symbol).Append("SPY").ToList());
            double? spyRs = bars.TryGetValue("SPY", out var spy) ? Weighted(spy) : null;
            if (spy != null && spy.Count >= 200)
            {
                double last = spy[^1].Close, sma50 = spy.Skip(spy.Count - 50).Average(b => b.Close), sma200 = spy.Skip(spy.Count - 200).Average(b => b.Close);
                resp.Market = "SPY " + last.ToString("0.00", CultureInfo.InvariantCulture)
                    + (last > sma50 && last > sma200 ? " is above its 50- and 200-day averages: uptrend."
                       : last < sma50 && last < sma200 ? " is below its 50- and 200-day averages: downtrend (CANSLIM says wait)."
                       : " is between its 50-day (" + sma50.ToString("0", CultureInfo.InvariantCulture) + ") and 200-day ("
                         + sma200.ToString("0", CultureInfo.InvariantCulture) + ") averages: mixed.");
            }
            var weighted = new Dictionary<Fund, double>();
            foreach (var f in charted)
            {
                if (!bars.TryGetValue(f.Symbol, out var b) || b.Count == 0) continue;
                f.Row.Price = R(b[^1].Close);
                f.Row.AvgVolume = Math.Round(b.Skip(Math.Max(0, b.Count - 20)).Average(x => x.Volume));
                double hi = b.Skip(Math.Max(0, b.Count - 252)).Max(x => x.High);
                if (hi > 0) f.Row.FromHigh = R((1 - b[^1].Close / hi) * 100);
                double? w = Weighted(b);
                if (w.HasValue)
                {
                    weighted[f] = w.Value;
                    if (spyRs.HasValue) f.Row.VsSpy = R((w.Value - spyRs.Value) * 100);
                }
            }
            // RS rating: the percentile of the weighted return among the rows, 1-99
            var ranked = weighted.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToList();
            for (int i = 0; i < ranked.Count; i++) ranked[i].Row.Rs = ranked.Count == 1 ? 99 : 1 + (int)Math.Round(98.0 * i / (ranked.Count - 1));

            // 5. score
            Score(charted);
            resp.Rows = charted.Select(f => f.Row).OrderByDescending(r => r.Score).ToList();
            BMSCommon.Common.Log("Quant CANSLIM scan " + resp.UniverseName + ": " + resp.Asked + " asked, " + resp.WithFundamentals + " with SEC data, "
                + resp.PassedFundamentals + " passed, " + resp.Charted + " charted, " + sw.ElapsedMilliseconds + " ms");
            return resp;
        }

        // The fundamentals of one company: the latest quarter with a year-ago match among the last 3.
        private static Fund? Compute(string sSymbol, SecFundamentals.Company co, SecFundamentals.Snapshot sec)
        {
            var qs = sec.Quarters;
            var f = new Fund { Symbol = sSymbol, Co = co };
            var r = f.Row;
            r.Symbol = sSymbol;
            r.Name = co.Name;
            r.Location = co.Location;
            int L = -1;
            for (int i = 0; i <= 2 && i + 4 < qs.Count; i++)
            {
                if (Pair(co, qs[i], qs[i + 4]) != null) { L = i; break; }
            }
            if (L < 0) return null;
            var (cur, ago) = Pair(co, qs[L], qs[L + 4])!.Value;
            r.Eps = cur;
            r.EpsYearAgo = ago;
            r.EpsQ = Growth(cur, ago);
            f.TurnQ = ago <= 0 && cur > 0;
            if (co.PeriodEnd.TryGetValue(qs[L], out DateTime dEnd)) r.QuarterEnd = dEnd;
            if (L + 5 < qs.Count && Pair(co, qs[L + 1], qs[L + 5]) is (double c1, double a1)) r.EpsQPrior = Growth(c1, a1);
            r.SalesQ = SalesGrowth(co, qs[L], qs[L + 4]);

            // EPS Y: the last 12 months (4 quarters from L) against the 12 before, diluted else basic
            double? Ttm(Dictionary<string, double> d, int from) =>
                from + 3 < qs.Count && Enumerable.Range(from, 4).All(i => d.ContainsKey(qs[i])) ? Enumerable.Range(from, 4).Sum(i => d[qs[i]]) : null;
            double? t0 = Ttm(co.EpsDiluted, L), t1 = Ttm(co.EpsDiluted, L + 4);
            if (t0 == null || t1 == null) { t0 = Ttm(co.EpsBasic, L); t1 = Ttm(co.EpsBasic, L + 4); }

            // Fiscal years: the newest two the company has, then the two before (CANSLIM wants 3 up years)
            var ys = sec.Years;
            double? Y(int i) => i < ys.Count && co.EpsDiluted.TryGetValue(ys[i], out double v) ? v : null;
            int a = Enumerable.Range(0, ys.Count - 1).FirstOrDefault(i => Y(i).HasValue && Y(i + 1).HasValue, -1);
            bool fTurnFy = false;
            if (a >= 0)
            {
                r.EpsY1 = Growth(Y(a)!.Value, Y(a + 1)!.Value);
                fTurnFy = Y(a + 1) <= 0 && Y(a) > 0;
                if (Y(a + 2) is double y2) r.EpsY2 = Growth(Y(a + 1)!.Value, y2);
            }
            if (t0.HasValue && t1.HasValue) { r.EpsY = Growth(t0.Value, t1.Value); f.TurnY = t1 <= 0 && t0 > 0; }
            else { r.EpsY = r.EpsY1; f.TurnY = fTurnFy; }
            double? y3up = a >= 0 && Y(a + 3) is double y3 && Y(a + 2) is double y2c ? Growth(y2c, y3) : null;

            // ROE: the last 4 quarters' net income (annualized from 2 or 3 when one is missing) over the latest equity
            var niQ = Enumerable.Range(L, 4).Where(i => i < qs.Count && co.NetIncome.ContainsKey(qs[i])).Select(i => co.NetIncome[qs[i]]).ToList();
            double? eq = Enumerable.Range(L, 2).Concat(Enumerable.Range(0, 3)).Where(i => i < qs.Count && co.Equity.ContainsKey(qs[i]))
                .Select(i => (double?)co.Equity[qs[i]]).FirstOrDefault();
            if (niQ.Count >= 2 && eq.HasValue)
            {
                f.RoeKnown = true;
                r.Roe = eq > 0 ? R(niQ.Sum() * 4 / niQ.Count / eq.Value * 100) : null;
            }

            var notes = new List<string>();
            if (f.TurnQ) notes.Add("Quarter turned profitable");
            else if (r.EpsQ.HasValue && r.EpsQPrior.HasValue && r.EpsQ > r.EpsQPrior) notes.Add("EPS growth accelerating");
            if (f.TurnY) notes.Add("12 months turned profitable");
            if (r.EpsY1 > 0 && r.EpsY2 > 0 && y3up > 0) notes.Add("3 up years");
            if (!f.RoeKnown) notes.Add("ROE not in SEC data");
            r.Note = string.Join("; ", notes);
            return f;
        }

        // Diluted EPS for both periods, else basic for both.
        private static (double, double)? Pair(SecFundamentals.Company co, string a, string b)
        {
            if (co.EpsDiluted.TryGetValue(a, out double x) && co.EpsDiluted.TryGetValue(b, out double y)) return (x, y);
            if (co.EpsBasic.TryGetValue(a, out x) && co.EpsBasic.TryGetValue(b, out y)) return (x, y);
            return null;
        }

        // Below this, a year-ago quarter's revenue makes growth meaningless (a biotech's first license fee: +4,000%).
        private const double MinYearAgoRevenue = 10e6;

        // Null (fails a sales minimum) without both quarters, or when the year-ago quarter had under $10M of revenue.
        private static double? SalesGrowth(SecFundamentals.Company co, string a, string b)
        {
            double x, y;
            double? cur = null, ago = null;
            if (co.RevenueAsc606.TryGetValue(a, out x) && co.RevenueAsc606.TryGetValue(b, out y)) { cur = x; ago = y; }
            else if (co.Revenues.TryGetValue(a, out x) && co.Revenues.TryGetValue(b, out y)) { cur = x; ago = y; }
            else
            {
                cur = co.RevenueAsc606.TryGetValue(a, out x) ? x : co.Revenues.TryGetValue(a, out x) ? x : null;
                ago = co.RevenueAsc606.TryGetValue(b, out y) ? y : co.Revenues.TryGetValue(b, out y) ? y : null;
            }
            return cur.HasValue && ago >= MinYearAgoRevenue ? Growth(cur.Value, ago.Value) : null;
        }

        private static double? Growth(double cur, double prior) => prior > 0 ? R((cur / prior - 1) * 100) : null;

        // A minimum of 0 means "any". Turning profitable counts as passing an EPS minimum.
        private static bool Passes(Fund f, QuantCanslimRequest q)
        {
            var r = f.Row;
            if (q.UsOnly && !r.Location.StartsWith("US-", StringComparison.Ordinal)) return false;
            if (q.EpsQMin > 0 && !(f.TurnQ || r.EpsQ >= q.EpsQMin)) return false;
            if (q.SalesQMin > 0 && !(r.SalesQ >= q.SalesQMin)) return false;
            if (q.EpsYMin > 0 && !(f.TurnY || r.EpsY >= q.EpsYMin)) return false;
            if (q.RoeMin > 0 && f.RoeKnown && !(r.Roe >= q.RoeMin)) return false;
            return true;
        }

        private static double Cap(double? v, bool fTurn, double max) => fTurn ? max : Math.Min(max, v ?? double.MinValue);

        private static void PreScore(List<Fund> funds)
        {
            var pct = new Dictionary<Fund, List<double>>();
            foreach (var f in funds) pct[f] = new List<double>();
            AddPercentiles(funds, f => f.Row.EpsQ.HasValue || f.TurnQ ? Cap(f.Row.EpsQ, f.TurnQ, 500) : null, pct);
            AddPercentiles(funds, f => f.Row.SalesQ, pct);
            AddPercentiles(funds, f => f.Row.EpsY.HasValue || f.TurnY ? Cap(f.Row.EpsY, f.TurnY, 500) : null, pct);
            AddPercentiles(funds, f => f.Row.Roe.HasValue ? Math.Min(100, f.Row.Roe.Value) : null, pct);
            foreach (var f in funds) f.Pre = pct[f].Count == 0 ? 0 : pct[f].Average();
        }

        private static void Score(List<Fund> funds)
        {
            var pct = new Dictionary<Fund, List<double>>();
            foreach (var f in funds) pct[f] = new List<double>();
            AddPercentiles(funds, f => f.Row.EpsQ.HasValue || f.TurnQ ? Cap(f.Row.EpsQ, f.TurnQ, 500) : null, pct);
            AddPercentiles(funds, f => f.Row.SalesQ, pct);
            AddPercentiles(funds, f => f.Row.EpsY.HasValue || f.TurnY ? Cap(f.Row.EpsY, f.TurnY, 500) : null, pct);
            AddPercentiles(funds, f => f.Row.Roe.HasValue ? Math.Min(100, f.Row.Roe.Value) : null, pct);
            AddPercentiles(funds, f => f.Row.Rs, pct);
            // No candles (no trading, or not on the feed): RS counts as the bottom, so such names don't float to the top.
            foreach (var f in funds) if (!f.Row.Rs.HasValue) pct[f].Add(0);
            foreach (var f in funds) f.Row.Score = pct[f].Count == 0 ? 0 : Math.Round(pct[f].Average(), 1);
        }

        // Each fund's percentile (0-100) on one measure, among the funds that have it.
        private static void AddPercentiles(List<Fund> funds, Func<Fund, double?> get, Dictionary<Fund, List<double>> pct)
        {
            var have = funds.Select(f => (F: f, V: get(f))).Where(x => x.V.HasValue).OrderBy(x => x.V!.Value).ToList();
            for (int i = 0; i < have.Count; i++) pct[have[i].F].Add(have.Count == 1 ? 100 : 100.0 * i / (have.Count - 1));
        }

        // IBD-style weighted 12-month return: 40% the last 3 months, 20% each earlier quarter. Null under 3 months of bars.
        private static double? Weighted(List<Bar> b)
        {
            if (b.Count < 64) return null;
            double last = b[^1].Close;
            double Ret(int n) { var p = b[Math.Max(0, b.Count - 1 - n)].Close; return p > 0 ? last / p - 1 : 0; }
            return 0.4 * Ret(63) + 0.2 * Ret(126) + 0.2 * Ret(189) + 0.2 * Ret(252);
        }

        // Daily bars for a year, many symbols per DXLink snapshot, cached a few hours.
        private static async Task<Dictionary<string, List<Bar>>> Bars(bool fTestNet, List<string> symbols)
        {
            var result = new Dictionary<string, List<Bar>>(StringComparer.OrdinalIgnoreCase);
            DateTime now = DateTime.UtcNow;
            var need = new List<string>();
            foreach (string s in symbols.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (_bars.TryGetValue(s, out var c) && now - c.At < BarsTtl) result[s] = c.Bars;
                else need.Add(s);
            }
            if (need.Count == 0) return result;
            await _candleGate.WaitAsync();
            try
            {
                if (!_barsLoaded)
                {
                    // After a restart: the candles saved last time (still within BarsTtl) save the fetch.
                    _barsLoaded = true;
                    LoadBars();
                    need = need.Where(s =>
                    {
                        if (_bars.TryGetValue(s, out var c) && DateTime.UtcNow - c.At < BarsTtl) { result[s] = c.Bars; return false; }
                        return true;
                    }).ToList();
                    if (need.Count == 0) return result;
                }
                long nFrom = DateTimeOffset.UtcNow.AddDays(-372).ToUnixTimeMilliseconds();
                foreach (var chunk in need.Chunk(SymbolsPerSnapshot))
                {
                    var subs = chunk.Select(s => new DxLinkClient.Subscription { Type = "Candle", Symbol = DxLinkClient.CandleSymbol(s, "1d"), FromTime = nFrom }).ToList();
                    // Keyed by the plain symbol: dxFeed writes the candle symbol back normalized (NVDA{=d}, not NVDA{=1d}).
                    var got = chunk.ToDictionary(s => s, s => new SortedDictionary<long, Bar>(), StringComparer.OrdinalIgnoreCase);
                    bool fFeedUp = false;   // the feed answered: an empty result then means the name has no candles
                    try
                    {
                        // A batch whose names have no candles at all (not on the feed) gets no data and waits out nMaxMs.
                        var snap = await DxLinkClient.Snapshot(fTestNet, subs, nIdleMs: 2500, nMaxMs: 20000);
                        fFeedUp = snap.Events.Count > 0 || snap.Protocol.Contains("FEED_CONFIG");
                        if (snap.Errors.Count > 0) BMSCommon.Common.Log("Quant CANSLIM candles: " + string.Join("; ", snap.Errors.Take(3)));
                        foreach (var e in snap.Events)
                        {
                            string sSym = e.GetValueOrDefault("eventSymbol") as string ?? "";
                            int iBrace = sSym.IndexOf('{');
                            if (iBrace > 0) sSym = sSym.Substring(0, iBrace);
                            if (!got.TryGetValue(sSym, out var dict)) continue;
                            double? t = N(e, "time"), c = N(e, "close"), h = N(e, "high"), v = N(e, "volume");
                            if (t == null || c == null || c <= 0) continue;
                            dict[(long)t.Value] = new Bar { Close = c.Value, High = h ?? c.Value, Volume = v ?? 0 };
                        }
                    }
                    catch (Exception ex) { BMSCommon.Common.Log("Quant CANSLIM candles: " + ex.Message); }
                    DateTime at = DateTime.UtcNow;
                    foreach (string s in chunk)
                    {
                        var list = got[s].Values.ToList();
                        result[s] = list;
                        // Empty too when the feed was up: a name with no candles is not asked again for a few hours.
                        if (list.Count > 0 || fFeedUp) _bars[s] = (at, list);
                    }
                }
                SaveBars();
            }
            finally { _candleGate.Release(); }
            return result;
        }

        // ---- the candle cache on disk (canslim_bars.json in the BMS home folder), so a restart doesn't refetch ----
        private static bool _barsLoaded;
        private class SavedBars { public DateTime At; public List<Bar> Bars = new(); }
        private static string BarsFile() => Path.Combine(BMSCommon.Common.GetHomePath(), "canslim_bars.json");

        private static void LoadBars()
        {
            try
            {
                if (!File.Exists(BarsFile())) return;
                var saved = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, SavedBars>>(File.ReadAllText(BarsFile()));
                foreach (var kv in saved ?? new())
                    if (DateTime.UtcNow - kv.Value.At < BarsTtl) _bars.TryAdd(kv.Key, (kv.Value.At, kv.Value.Bars));
            }
            catch (Exception ex) { BMSCommon.Common.Log("Quant CANSLIM candle cache read: " + ex.Message); }
        }

        private static void SaveBars()
        {
            try
            {
                DateTime now = DateTime.UtcNow;
                var keep = _bars.Where(kv => now - kv.Value.At < BarsTtl).ToDictionary(kv => kv.Key, kv => new SavedBars { At = kv.Value.At, Bars = kv.Value.Bars });
                string sTmp = BarsFile() + ".tmp";
                File.WriteAllText(sTmp, Newtonsoft.Json.JsonConvert.SerializeObject(keep));
                File.Move(sTmp, BarsFile(), true);
            }
            catch (Exception ex) { BMSCommon.Common.Log("Quant CANSLIM candle cache write: " + ex.Message); }
        }

        private static double? R(double? d) => d.HasValue ? Math.Round(d.Value, 2) : null;

        private static double? N(Dictionary<string, object?> ev, string sKey)
        {
            object? o = ev.GetValueOrDefault(sKey);
            if (o == null) return null;
            if (o is string s) return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double p) && !double.IsNaN(p) ? p : null;
            double d = Convert.ToDouble(o, CultureInfo.InvariantCulture);
            return double.IsNaN(d) || double.IsInfinity(d) ? null : d;
        }
    }
}
