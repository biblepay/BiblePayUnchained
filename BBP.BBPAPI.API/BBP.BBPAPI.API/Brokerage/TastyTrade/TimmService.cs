using BBPModelShared.Quant;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // TIMM snapshot for the Analyzer's orange line: real mids of the expirations nearest the times the client needs
    // (see QuantTimm in BBP.Model.Shared for how they are used).
    //
    // The nearest expiration (its strikes near the money only: it anchors the spot the options imply), and for each
    // number of days asked for, the last expiration at or before it and the first one after it (one per date:
    // the weekly root, e.g. SPXW over SPX on a shared date). Strikes inside the asked band: all of those near the legs'
    // strikes, the rest thinned evenly (see Thin) so a whole SPX chain doesn't flood the feed. Mids come from
    // MarketDataHub (subscribed on the first call; it waits a few seconds for them), and the answer is cached briefly
    // per underlying and expirations so the Analyzer's redraws don't each wait.
    public static class TimmService
    {
        private const bool TestNet = OrderService.TestNet;
        private const int MaxStrikes = 90;          // fewer than this in the band: all of them
        private const int MaxNear = 80, MaxFar = 50;
        private const double FocusPct = 0.03;
        private const int MaxSeries = 6;
        private const int MaxFront = 30;
        private const int MaxCarry = 40, MaxCarrySeries = 4;
        private const double CarryPct = 0.08;
        private const double FrontPct = 0.02;
        private static readonly TimeSpan Wait = TimeSpan.FromSeconds(8);
        private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(20);
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (DateTime At, QuantTimmResponse R)> Cache = new();

        public static async Task<QuantTimmResponse> Get(QuantTimmRequest? req)
        {
            string sUnd = (req?.Underlying ?? "").Trim().ToUpperInvariant();
            if (sUnd == "") throw new OrderException("Pick a symbol.");
            var hub = MarketDataHub.Instance ?? throw new OrderException("Live quotes aren't running on this API server.");
            var days = (req!.Days ?? new List<double>()).Where(d => d > 0 && d < 3650).Distinct().Take(8).ToList();
            if (days.Count == 0) throw new OrderException("No time to price for.");

            var clock = System.Diagnostics.Stopwatch.StartNew();
            var chain = await OptionChainService.Get(TestNet, sUnd, "");
            if (!string.IsNullOrEmpty(chain.Error)) throw new OrderException(chain.Error);
            // One expiration per date, still in the future.
            var exps = chain.Expirations.Where(e => e.DaysToExpiration > 0)
                .GroupBy(e => e.Date).Select(g => g.OrderByDescending(e => e.Root.EndsWith("W") ? 1 : 0).First())
                .OrderBy(e => e.DaysToExpiration).ToList();
            if (exps.Count == 0) throw new OrderException("No " + sUnd + " expirations to price from.");

            // The underlying's price now: where "near the money" is (the Analyzer streams it, so it's usually there).
            double spot = hub.GetQuotes(new[] { sUnd }).Select(MidOf).FirstOrDefault() ?? 0;
            var focus = (req.Focus ?? new List<double>()).Where(f => f > 0).ToList();
            if (spot <= 0 && focus.Count > 0) spot = focus.OrderBy(f => f).ElementAt(focus.Count / 2);

            // The nearest expiration anchors the spot the options imply (QuantTimm); then the brackets of each time.
            var front = exps[0];
            var pick = new List<QuantOptionExpiration> { front };
            foreach (double d in days)
            {
                var lo = exps.LastOrDefault(e => e.DaysToExpiration <= d);
                var hi = exps.FirstOrDefault(e => e.DaysToExpiration > d);
                if (lo != null) pick.Add(lo);
                if (hi != null) pick.Add(hi);
            }
            pick = pick.Distinct().OrderBy(e => e.DaysToExpiration).Take(MaxSeries).ToList();
            // The evaluation date's and the legs' own expirations, for the forward-to-forward carry between them.
            var carry = (req.CarryDates ?? new List<string>()).Distinct().Select(d => exps.FirstOrDefault(e => e.Date == d))
                .Where(e => e != null && !pick.Contains(e)).Select(e => e!).Take(MaxCarrySeries).ToList();

            string sCacheKey = sUnd + "|" + string.Join(",", pick.Concat(carry).Select(e => e.Key)) + "|" + Math.Round(req.StrikeLow) + "|" + Math.Round(req.StrikeHigh)
                + "|" + string.Join(",", focus.Distinct().OrderBy(f => f));
            if (Cache.TryGetValue(sCacheKey, out var hit) && DateTime.UtcNow - hit.At < CacheFor) return hit.R;

            // Strikes of each expiration (the chain call returns them only for the one selected), and which sides to
            // quote: both near the money and near the legs (parity needs pairs), only the OTM side further out.
            var near = spot > 0 ? focus.Append(spot).ToList() : focus;
            var series = new List<(QuantOptionExpiration Exp, bool CarryOnly, List<(QuantOptionStrike K, bool Call, bool Put)> Strikes)>();
            foreach (var e in pick.Concat(carry))
            {
                bool fCarry = carry.Contains(e);
                var c = await OptionChainService.Get(TestNet, sUnd, e.Key);
                var x = c.Expirations.FirstOrDefault(y => y.Key == c.SelectedKey);
                if (x == null || x.Key != e.Key) continue;
                List<QuantOptionStrike> strikes;
                if (e == front && spot > 0)
                    strikes = x.Strikes.Where(s => Math.Abs((double)s.Strike / spot - 1) <= FrontPct)
                        .OrderBy(s => Math.Abs((double)s.Strike - spot)).Take(MaxFront).OrderBy(s => s.Strike).ToList();
                else if (fCarry && spot > 0)
                {
                    // Near the money only, both sides (enough for the parity fit), thinned evenly.
                    strikes = x.Strikes.Where(s => Math.Abs((double)s.Strike / spot - 1) <= CarryPct).ToList();
                    if (strikes.Count > MaxCarry)
                    {
                        double step = (strikes.Count - 1) / (double)(MaxCarry - 1);
                        var all = strikes;
                        strikes = Enumerable.Range(0, MaxCarry).Select(i => all[(int)Math.Round(i * step)]).Distinct().ToList();
                    }
                }
                else
                {
                    strikes = x.Strikes.Where(s => (req.StrikeLow <= 0 || (double)s.Strike >= req.StrikeLow)
                                                && (req.StrikeHigh <= 0 || (double)s.Strike <= req.StrikeHigh)).ToList();
                    if (strikes.Count == 0) strikes = x.Strikes.ToList();
                    strikes = Thin(strikes, near);
                }
                series.Add((e, fCarry, strikes.Select(s =>
                {
                    bool fNear = e == front || fCarry || IsNear((double)s.Strike, near);
                    bool fCallOtm = spot <= 0 || (double)s.Strike >= spot;
                    return (s, fNear || fCallOtm, fNear || !fCallOtm);
                }).ToList()));
            }

            var syms = new List<string>();
            foreach (var s in series)
                foreach (var k in s.Strikes)
                {
                    if (k.Call && k.K.CallStreamerSymbol != "") syms.Add(k.K.CallStreamerSymbol);
                    if (k.Put && k.K.PutStreamerSymbol != "") syms.Add(k.K.PutStreamerSymbol);
                }
            syms = syms.Distinct().ToList();

            // Wait for the mids: all of them, or most once a few seconds have gone by (far strikes may never quote).
            // Asked again within the feed's lease (the Analyzer refreshes every 30 s) they are already there.
            long msChains = clock.ElapsedMilliseconds;
            var started = DateTime.UtcNow;
            Dictionary<string, QuantQuote> got;
            int nHave;
            while (true)
            {
                got = hub.GetQuotes(syms.Append(sUnd)).GroupBy(q => q.Symbol).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
                nHave = syms.Count(s => got.TryGetValue(s, out var q) && MidOf(q).HasValue);
                double elapsed = (DateTime.UtcNow - started).TotalSeconds;
                if (nHave >= syms.Count * 0.97 || (elapsed > 3 && nHave >= syms.Count * 0.85) || elapsed > Wait.TotalSeconds) break;
                await Task.Delay(300);
            }

            double und = got.TryGetValue(sUnd, out var uq) ? MidOf(uq) ?? spot : spot;
            var resp = new QuantTimmResponse { Underlying = sUnd, Price = und, AtUtc = DateTime.UtcNow, Asked = syms.Count, Quoted = nHave };
            foreach (var s in series)
            {
                var ts = new QuantTimmSeries { Key = s.Exp.Key, Date = s.Exp.Date, CarryOnly = s.CarryOnly };
                foreach (var k in s.Strikes)
                {
                    QuantQuote? qc = null, qp = null;
                    if (k.Call) got.TryGetValue(k.K.CallStreamerSymbol, out qc);
                    if (k.Put) got.TryGetValue(k.K.PutStreamerSymbol, out qp);
                    double? c = qc == null ? null : MidOf(qc), p = qp == null ? null : MidOf(qp);
                    if (c.HasValue || p.HasValue) ts.Strikes.Add(new QuantTimmStrike { Strike = (double)k.K.Strike, CallMid = c, PutMid = p });
                }
                if (ts.Strikes.Count > 0) resp.Series.Add(ts);
            }
            if (resp.Series.Count == 0)
                throw new OrderException("No option quotes for " + sUnd + " yet (" + nHave + " of " + syms.Count + "). Try again in a few seconds.");
            BMSCommon.Common.Log("TIMM " + sUnd + ": " + resp.Series.Count + " series, " + nHave + "/" + syms.Count + " quoted, chains " + msChains
                + " ms, quotes " + (clock.ElapsedMilliseconds - msChains) + " ms");
            Cache[sCacheKey] = (DateTime.UtcNow, resp);
            if (Cache.Count > 200) foreach (var kv in Cache) if (DateTime.UtcNow - kv.Value.At > CacheFor) Cache.TryRemove(kv.Key, out _);
            return resp;
        }

        // Every strike within FocusPct of a leg's strike (up to MaxNear, nearest first): the value near the money curves
        // too much for coarse steps (50-point SPX steps put a 7275 call ~1.3 off). The rest thinned evenly to MaxFar.
        private static List<QuantOptionStrike> Thin(List<QuantOptionStrike> strikes, List<double> focus)
        {
            if (strikes.Count <= MaxStrikes) return strikes;
            var near = focus.Count == 0 ? new List<QuantOptionStrike>()
                : strikes.Select(s => (S: s, D: focus.Min(f => Math.Abs((double)s.Strike - f) / Math.Max(1e-9, f))))
                    .Where(t => t.D <= FocusPct).OrderBy(t => t.D).Take(MaxNear).Select(t => t.S).ToList();
            var far = strikes.Except(near).ToList();
            if (far.Count > MaxFar)
            {
                double step = (far.Count - 1) / (double)(MaxFar - 1);
                far = Enumerable.Range(0, MaxFar).Select(i => far[(int)Math.Round(i * step)]).Distinct().ToList();
            }
            return near.Concat(far).OrderBy(s => s.Strike).ToList();
        }

        private static bool IsNear(double k, List<double> near) => near.Any(f => Math.Abs(k - f) / f <= FocusPct);

        // The mid when there is a two-sided market (a zero bid counts: far OTM options), else the mark.
        private static double? MidOf(QuantQuote q)
        {
            if (q.Bid.HasValue && q.Ask.HasValue && q.Ask.Value > 0 && q.Ask.Value >= q.Bid.Value) return (q.Bid.Value + q.Ask.Value) / 2;
            if (q.Mid.HasValue && q.Mid.Value > 0) return q.Mid;
            return q.Mark ?? q.Last;
        }
    }
}
