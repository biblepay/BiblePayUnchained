using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Scan type 2: hard-to-borrow put-call parity (see QuantParityRow in BBPModelShared/Quant/ScannerModels.cs).
    // From a list's market metrics (ScannerService, which also gives lendability, borrow rate and dividend yield), the
    // names that are not easy to borrow (or all, if asked) get: the 3 strikes nearest the money in the expirations
    // nearest 30, 60 and 90 days, quoted in one DXLink snapshot, and the borrow rate those quotes imply.
    // Results are cached per symbol for a few minutes, like the metrics.
    public static class ParityScanService
    {
        public const int MaxCandidates = 100;
        private const double Rate = 0.0375;                // risk-free rate, as the stress test uses
        private const int StrikesPerExpiry = 3;
        private const int SymbolsPerSnapshot = 30;         // 30 x 18 options plus the underlyings per DXLink snapshot
        private const int ChainParallel = 6;
        private static readonly int[] TargetDays = { 30, 60, 90 };
        private const int MainTargetDays = 45;
        private static readonly TimeSpan RowTtl = TimeSpan.FromMinutes(5);

        private static readonly ConcurrentDictionary<string, (DateTime At, QuantParityRow? Row)> _rows = new();

        private class Leg
        {
            public DateTime Exp;
            public int Days;
            public double Strike;
            public string Call = "", Put = "";
        }

        private class Plan
        {
            public QuantScanRow Metrics = new();
            public double RestPrice;
            public List<Leg> Legs = new();
        }

        private class Q { public double? Bid, Ask, Last; }

        public static async Task<QuantParityResponse> Run(bool fTestNet, string sUserId, string sKey, bool fIncludeEasy, double dPriceMin = 0)
        {
            var resp = new QuantParityResponse { Universe = sKey, AtUtc = DateTime.UtcNow, RatePct = Rate * 100 };
            QuantScanResponse metrics = await ScannerService.Run(fTestNet, sUserId, sKey);
            resp.UniverseName = metrics.UniverseName;
            resp.Asked = metrics.Asked;
            if (metrics.Error != "") { resp.Error = metrics.Error; return resp; }

            var cands = metrics.Rows.Where(r => fIncludeEasy || HardToBorrow(r)).ToList();
            resp.Candidates = cands.Count;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            // Prices for every candidate first (cheap: 50 a call), so the price floor applies before the cap: a big list's
            // hard-to-borrow names are mostly cheap small caps, whose wide option spreads make the implied borrow noise.
            var prices = await Prices(fTestNet, cands.Select(r => r.Symbol).ToList());
            if (dPriceMin > 0)
            {
                int n = cands.Count;
                cands = cands.Where(r => prices.TryGetValue(r.Symbol, out double px) && px >= dPriceMin).ToList();
                resp.BelowPrice = n - cands.Count;
            }
            if (cands.Count > MaxCandidates)
            {
                // The ones most likely to matter first: highest borrow rate, then hard-to-borrow before easy.
                int n = cands.Count;
                cands = cands.OrderByDescending(r => HardToBorrow(r)).ThenByDescending(r => r.BorrowRate ?? 0).Take(MaxCandidates).ToList();
                resp.Skipped = n - MaxCandidates;
            }

            DateTime now = DateTime.UtcNow;
            var need = cands.Where(r => !_rows.TryGetValue(r.Symbol, out var c) || now - c.At > RowTtl).ToList();
            if (need.Count > 0)
            {
                var plans = await Plans(fTestNet, need, prices);
                await Quote(fTestNet, plans);
            }
            foreach (var r in cands)
            {
                if (_rows.TryGetValue(r.Symbol, out var c) && c.Row != null) resp.Rows.Add(c.Row);
                else resp.NoOptions++;
            }
            BMSCommon.Common.Log("Quant parity scan " + resp.UniverseName + ": " + resp.Rows.Count + " rows of " + cands.Count
                + " candidates, " + need.Count + " fetched, " + sw.ElapsedMilliseconds + " ms");
            return resp;
        }

        private static bool HardToBorrow(QuantScanRow r) =>
            r.Lendability != "" && !r.Lendability.StartsWith("Easy", StringComparison.OrdinalIgnoreCase);

        // REST prices, 50 symbols a call.
        private static async Task<Dictionary<string, double>> Prices(bool fTestNet, List<string> symbols)
        {
            var prices = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            foreach (var chunk in symbols.Chunk(50))
            {
                try
                {
                    JToken j = await TastyClient.GetQuotes(fTestNet, chunk);
                    foreach (var item in (j.SelectToken("data.items") as JArray) ?? new JArray())
                    {
                        var q = TastyMappers.ToQuote(item);
                        double? d = q.Mid > 0 ? q.Mid : q.Last > 0 ? q.Last : q.Mark > 0 ? q.Mark : null;
                        if (d.HasValue && q.Symbol != "") prices[q.Symbol] = d.Value;
                    }
                }
                catch (Exception ex) { BMSCommon.Common.Log("Quant parity scan quotes: " + ex.Message); }
            }
            return prices;
        }

        // Each symbol's chain: legs for the 3 strikes nearest its price in the expirations nearest 30/60/90 days.
        private static async Task<List<Plan>> Plans(bool fTestNet, List<QuantScanRow> need, Dictionary<string, double> prices)
        {
            var plans = new ConcurrentBag<Plan>();
            DateTime today = DateTime.UtcNow.Date;
            using var gate = new SemaphoreSlim(ChainParallel);
            await Task.WhenAll(need.Select(async m =>
            {
                if (!prices.TryGetValue(m.Symbol, out double px) || px <= 0) { _rows[m.Symbol] = (DateTime.UtcNow, null); return; }
                await gate.WaitAsync();
                try
                {
                    var exps = (await OptionChainService.Load(fTestNet, m.Symbol))
                        .Where(e => e.SharesPerContract == 100 && e.Root.Equals(m.Symbol, StringComparison.OrdinalIgnoreCase))
                        .Select(e => (E: e, D: DateTime.TryParseExact(e.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : DateTime.MinValue))
                        .Where(x => x.D != DateTime.MinValue && (x.D - today).TotalDays >= 14 && (x.D - today).TotalDays <= 130)
                        .ToList();
                    var picked = TargetDays
                        .Select(t => exps.OrderBy(x => Math.Abs((x.D - today).TotalDays - t)).Cast<(QuantOptionExpiration E, DateTime D)?>().FirstOrDefault())
                        .Where(x => x.HasValue).Select(x => x!.Value)
                        .GroupBy(x => x.D).Select(g => g.First()).OrderBy(x => x.D).ToList();
                    var plan = new Plan { Metrics = m, RestPrice = px };
                    foreach (var (e, d) in picked)
                    {
                        foreach (var k in e.Strikes.Where(k => k.CallStreamerSymbol != "" && k.PutStreamerSymbol != "")
                                     .OrderBy(k => Math.Abs((double)k.Strike - px)).Take(StrikesPerExpiry))
                        {
                            plan.Legs.Add(new Leg { Exp = d, Days = (int)(d - today).TotalDays, Strike = (double)k.Strike, Call = k.CallStreamerSymbol, Put = k.PutStreamerSymbol });
                        }
                    }
                    if (plan.Legs.Count > 0) plans.Add(plan);
                    else _rows[m.Symbol] = (DateTime.UtcNow, null);
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("Quant parity scan " + m.Symbol + " chain: " + ex.Message);
                    _rows[m.Symbol] = (DateTime.UtcNow, null);
                }
                finally { gate.Release(); }
            }));
            return plans.ToList();
        }

        // DXLink snapshots, a few dozen symbols at a time (one session at a time: the account has few to spare).
        private static async Task Quote(bool fTestNet, List<Plan> plans)
        {
            foreach (var group in plans.Chunk(SymbolsPerSnapshot))
            {
                var subs = new List<DxLinkClient.Subscription>();
                var want = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in group)
                {
                    subs.Add(new DxLinkClient.Subscription { Type = "Quote", Symbol = p.Metrics.Symbol });
                    subs.Add(new DxLinkClient.Subscription { Type = "Trade", Symbol = p.Metrics.Symbol });
                    want.Add(p.Metrics.Symbol);
                    foreach (var l in p.Legs)
                    {
                        subs.Add(new DxLinkClient.Subscription { Type = "Quote", Symbol = l.Call });
                        subs.Add(new DxLinkClient.Subscription { Type = "Quote", Symbol = l.Put });
                        want.Add(l.Call);
                        want.Add(l.Put);
                    }
                }
                var quotes = new Dictionary<string, Q>(StringComparer.Ordinal);
                try
                {
                    var snap = await DxLinkClient.Snapshot(fTestNet, subs, nIdleMs: 3000, nMaxMs: 30000, fComplete: Complete(want));
                    foreach (var ev in snap.Events)
                    {
                        string sSym = ev.GetValueOrDefault("eventSymbol") as string ?? "";
                        string sType = ev.GetValueOrDefault("eventType") as string ?? "";
                        if (!quotes.TryGetValue(sSym, out var q)) quotes[sSym] = q = new Q();
                        if (sType == "Quote") { q.Bid = N(ev, "bidPrice") ?? q.Bid; q.Ask = N(ev, "askPrice") ?? q.Ask; }
                        else if (sType == "Trade") q.Last = N(ev, "price") ?? q.Last;
                    }
                    if (snap.Errors.Count > 0 && snap.Events.Count == 0)
                        BMSCommon.Common.Log("Quant parity scan snapshot: " + string.Join(" | ", snap.Errors.Take(3)));
                }
                catch (Exception ex) { BMSCommon.Common.Log("Quant parity scan snapshot: " + ex.Message); }

                DateTime at = DateTime.UtcNow;
                foreach (var p in group) _rows[p.Metrics.Symbol] = (at, Row(p, quotes));
            }
        }

        // Complete once every symbol has quoted, or once 4 seconds pass with nothing new (some strikes never quote).
        private static Func<List<Dictionary<string, object?>>, bool> Complete(HashSet<string> want)
        {
            var need = new HashSet<string>(want, StringComparer.Ordinal);
            int nSeen = 0, nBefore = int.MaxValue;
            DateTime lastNew = DateTime.UtcNow;
            return evs =>
            {
                for (; nSeen < evs.Count; nSeen++)
                {
                    if ((evs[nSeen].GetValueOrDefault("eventType") as string) == "Quote")
                        need.Remove(evs[nSeen].GetValueOrDefault("eventSymbol") as string ?? "");
                }
                if (need.Count < nBefore) { nBefore = need.Count; lastNew = DateTime.UtcNow; }
                return need.Count == 0 || (DateTime.UtcNow - lastNew).TotalSeconds > 4;
            };
        }

        private static QuantParityRow? Row(Plan p, Dictionary<string, Q> quotes)
        {
            var m = p.Metrics;
            // The underlying: the quote's mid while it is tight, else the last trade, else the REST price.
            double s = p.RestPrice;
            string sNote = "";
            if (quotes.TryGetValue(m.Symbol, out var u))
            {
                if (u.Bid > 0 && u.Ask >= u.Bid && (u.Ask - u.Bid) / ((u.Ask + u.Bid) / 2) < 0.005) s = (u.Bid.Value + u.Ask.Value) / 2;
                else if (u.Last > 0) s = u.Last.Value;
            }
            double q = (m.DividendYield ?? 0) / 100;
            // A hard-to-borrow name with a 0 (or no) rate: the broker doesn't publish it (it is not free to borrow).
            double? brKnown = m.BorrowRate > 0 || !HardToBorrow(m) ? m.BorrowRate : null;
            var row = new QuantParityRow
            {
                Symbol = m.Symbol, Price = Math.Round(s, 4), Lendability = m.Lendability, BorrowRate = brKnown,
                DividendYield = m.DividendYield, Liquidity = m.Liquidity,
            };

            foreach (var g in p.Legs.GroupBy(l => l.Exp).OrderBy(g => g.Key))
            {
                double t = Math.Max(1, g.First().Days) / 365.0;
                var mids = new List<double>(); var lows = new List<double>(); var highs = new List<double>();
                foreach (var l in g)
                {
                    if (!quotes.TryGetValue(l.Call, out var c) || !quotes.TryGetValue(l.Put, out var pq)) continue;
                    if (!(c.Bid > 0 && c.Ask >= c.Bid && pq.Bid > 0 && pq.Ask >= pq.Bid)) continue;
                    double pv = l.Strike * Math.Exp(-Rate * t);
                    double? b(double cp) { double a = (cp + pv) / s; return a > 0 ? (-Math.Log(a) / t - q) * 100 : null; }
                    double? mid = b((c.Bid.Value + c.Ask.Value) / 2 - (pq.Bid.Value + pq.Ask.Value) / 2);
                    double? lo = b(c.Ask.Value - pq.Bid.Value);   // the most call - put can cost: the lowest borrow
                    double? hi = b(c.Bid.Value - pq.Ask.Value);
                    if (mid.HasValue) mids.Add(mid.Value);
                    if (lo.HasValue) lows.Add(lo.Value);
                    if (hi.HasValue) highs.Add(hi.Value);
                }
                row.Expiries.Add(new QuantParityExpiry
                {
                    Expiration = g.Key, Days = g.First().Days, Strikes = mids.Count,
                    Implied = Median(mids), Low = Median(lows), High = Median(highs),
                });
            }

            // The headline expiration: the best-quoted one (most strikes two-sided, then the tightest spread range),
            // nearest 45 days among equals. After hours a near expiration with one strike quoted is mostly noise.
            var main = row.Expiries.Where(e => e.Implied.HasValue)
                .OrderByDescending(e => e.Strikes)
                .ThenBy(e => e.High.HasValue && e.Low.HasValue ? Math.Round((e.High.Value - e.Low.Value) / 25) : double.MaxValue)
                .ThenBy(e => Math.Abs(e.Days - MainTargetDays))
                .FirstOrDefault();
            if (main == null) return null;   // nothing two-sided: no options worth showing
            row.MainExpiration = main.Expiration;
            row.MainDays = main.Days;
            row.Implied = R(main.Implied);
            row.Low = R(main.Low);
            row.High = R(main.High);
            foreach (var e in row.Expiries) { e.Implied = R(e.Implied); e.Low = R(e.Low); e.High = R(e.High); }

            row.Range = R(row.High - row.Low);
            if (brKnown.HasValue)
            {
                double br = brKnown.Value;
                row.Gap = R(row.Implied - br);
                // The spread decides whether the gap can be traded: Low above the broker's rate = the options price
                // more borrow than you'd pay even after crossing the spread (a reversal: short stock, buy call, sell
                // put); High below it = calls rich against puts (a conversion: long stock, sell call, buy put).
                if (row.Low > br + 1) row.Edge = "Reversal";
                else if (row.High < br - 1) row.Edge = "Conversion";
                else if (Math.Abs(row.Gap ?? 0) > 1) row.Edge = "Within spread";
            }
            else sNote = "The broker publishes no borrow rate. ";
            if (main.Strikes < StrikesPerExpiry) sNote += main.Strikes + " of " + StrikesPerExpiry + " strikes quoted. ";
            row.Note = sNote.Trim();
            return row;
        }

        private static double? Median(List<double> v)
        {
            if (v.Count == 0) return null;
            v.Sort();
            return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
        }

        private static double? R(double? d) => d.HasValue ? Math.Round(d.Value, 2) : null;

        private static double? N(Dictionary<string, object?> ev, string sKey)
        {
            object? o = ev.GetValueOrDefault(sKey);
            if (o == null) return null;
            double d = Convert.ToDouble(o, CultureInfo.InvariantCulture);
            return double.IsNaN(d) || double.IsInfinity(d) ? null : d;
        }
    }
}
