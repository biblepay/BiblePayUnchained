using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Toolbox, Lighten Position: one order of up to 4 legs that trims the position held in one symbol.
    //
    // The user asks for three things, each as a % (see QuantLightenRequest):
    //   size  - trade about Q% of every leg held (the example: 25/25/24/26 held at 10% -> 3/3/3/3 = 12 contracts),
    //   delta - change the position's share delta by D% of today's total (1200 at -10% -> -120),
    //   theta - change the position's theta by T% of today's total.
    // Only the legs held can be traded unless AllowNewStrikes, which adds nearby strikes of the same expirations as
    // candidates. Without them the targets often can't all be met, so the trade is the closest one found.
    //
    // Solver: integer local search. Each candidate leg i has a trade quantity t_i (buy +, sell -) inside its bounds
    // (a held leg can only be closed, or only added to when Q is negative; a new strike either way), with at most 4
    // legs non-zero. The cost is the squared, scaled miss on contracts, delta and theta (a 5% of the position's delta
    // miss weighs as much as a 25% miss on size), plus a tiny charge per leg and per new contract so the simplest
    // trade wins a tie. It climbs from a few starting points with single-leg and two-leg moves of several sizes.
    // Greeks are the live ones from MarketDataHub (dxFeed), per share; the trade uses the account orders go to.
    public static class LightenService
    {
        private const bool TestNet = OrderService.TestNet;
        private const int MaxLegs = 4;
        private const int StrikesAround = 6;        // new-strike candidates: this many strikes past the held ones each side
        private const int MaxNewCandidates = 40;
        private static readonly TimeSpan GreeksWait = TimeSpan.FromSeconds(8);

        private class Cand
        {
            public QuantOrderLeg Leg = new QuantOrderLeg();
            public int Held;          // signed
            public bool New;
            public double D, T;       // per contract: delta x multiplier, theta x multiplier
            public int Lo, Hi;        // bounds on the signed trade quantity
            public QuantQuote? Q;
        }

        public static async Task<QuantLightenResponse> Build(QuantLightenRequest? req)
        {
            if (req == null) throw new OrderException("Nothing asked for.");
            string sUnd = (req.Underlying ?? "").Trim().ToUpperInvariant();
            if (sUnd == "") throw new OrderException("Pick a symbol.");
            double pQ = Math.Clamp(req.QuantityPercent, -100, 100);
            double pD = Math.Clamp(req.DeltaPercent, -100, 100);
            double pT = Math.Clamp(req.ThetaPercent, -100, 100);
            if (pQ == 0 && pD == 0 && pT == 0) throw new OrderException("Move at least one slider.");

            var hub = MarketDataHub.Instance ?? throw new OrderException("Live quotes aren't running on this API server.");
            string sAccount = await OrderService.TradeAccount();
            DateTime today = AnalysisStore.TodayInNewYork();

            // The legs held in the trading account, one per option (lots opened at different times merged).
            var held = new Dictionary<string, Cand>(StringComparer.Ordinal);
            foreach (var pos in (await PositionService.Get(TestNet, sUnd)).Where(p => p.Account == sAccount))
            {
                foreach (var l in pos.Legs)
                {
                    if (Exp(l.Expiration) < today) continue;
                    if (!held.TryGetValue(l.Symbol, out var c))
                    {
                        var leg = l.Clone();
                        leg.OpenPrice = null;
                        leg.Action = "";
                        c = new Cand { Leg = leg };
                        held[l.Symbol] = c;
                    }
                    c.Held += l.SignedQuantity;
                }
            }
            var cands = held.Values.Where(c => c.Held != 0).OrderBy(c => c.Leg.Expiration, StringComparer.Ordinal).ThenBy(c => c.Leg.Strike).ToList();
            if (cands.Count == 0) throw new OrderException("Account " + sAccount + " holds no " + sUnd + " options.");

            int nMaxHeld = cands.Max(c => Math.Abs(c.Held));
            foreach (var c in cands)
            {
                int h = c.Held;
                if (pQ >= 0) { c.Lo = Math.Min(0, -h); c.Hi = Math.Max(0, -h); }   // close only
                else { c.Lo = Math.Min(0, h); c.Hi = Math.Max(0, h); }             // add only, up to doubling it
            }

            if (req.AllowNewStrikes) cands.AddRange(await NewStrikes(sUnd, cands, nMaxHeld));

            // Live Greeks: subscribing happens on the first call; wait for them to arrive.
            var bySym = await Greeks(hub, cands);
            foreach (var c in cands)
            {
                bySym.TryGetValue(c.Leg.StreamerSymbol, out var q);
                c.Q = q;
                if (q?.Delta != null && q.Theta != null)
                {
                    c.D = q.Delta.Value * c.Leg.Multiplier;
                    c.T = q.Theta.Value * c.Leg.Multiplier;
                }
            }
            var missing = cands.Where(c => !c.New && (c.Q?.Delta == null || c.Q.Theta == null)).ToList();
            if (missing.Count > 0)
                throw new OrderException("No live Greeks yet for " + string.Join(", ", missing.Select(Label)) + ". Try again in a few seconds.");
            cands = cands.Where(c => !c.New || (c.Q?.Delta != null && c.Q.Theta != null)).ToList();

            Plan p = Targets(cands, pQ, pD, pT);
            int[] best = Solve(cands, p, pQ);

            var resp = new QuantLightenResponse
            {
                Account = sAccount, Underlying = sUnd,
                PositionDelta = p.PosD, PositionTheta = p.PosT, PositionContracts = p.PosN,
                TargetDelta = p.TgtD, TargetTheta = p.TgtT, TargetContracts = p.TgtN,
            };
            for (int i = 0; i < cands.Count; i++)
            {
                if (best[i] == 0) continue;
                var c = cands[i];
                var leg = c.Leg.Clone();
                leg.Side = best[i] > 0 ? QuantOrderLeg.Buy : QuantOrderLeg.Sell;
                leg.Quantity = Math.Abs(best[i]);
                leg.DaysToExpiration = Math.Max(0, (int)(Exp(leg.Expiration) - today).TotalDays);
                resp.Legs.Add(leg);
                resp.Lines.Add(new QuantLightenLine
                {
                    Leg = leg, Held = c.Held, NewStrike = c.New,
                    Delta = c.Q?.Delta ?? 0, Theta = c.Q?.Theta ?? 0,
                    Bid = c.Q?.Bid, Ask = c.Q?.Ask, Mid = c.Q?.Mid,
                });
                resp.TradeDelta += best[i] * c.D;
                resp.TradeTheta += best[i] * c.T;
                resp.TradeContracts += Math.Abs(best[i]);
            }
            if (resp.Legs.Count == 0) throw new OrderException("No trade of the legs held gets closer to those targets than doing nothing.");

            var quotes = resp.Lines.ToDictionary(l => l.Leg.Symbol, l => l, StringComparer.Ordinal);
            resp.Mid = QuantOrderMath.NetPrice(resp.Legs, l => quotes[l.Symbol].Mid);
            resp.NaturalPay = QuantOrderMath.NetPrice(resp.Legs, l => l.Side == QuantOrderLeg.Buy ? quotes[l.Symbol].Ask : quotes[l.Symbol].Bid);
            resp.NaturalGet = QuantOrderMath.NetPrice(resp.Legs, l => l.Side == QuantOrderLeg.Buy ? quotes[l.Symbol].Bid : quotes[l.Symbol].Ask);

            var notes = new List<string>();
            bool fMissD = Math.Abs(resp.TradeDelta - p.TgtD) > p.SD;
            bool fMissT = Math.Abs(resp.TradeTheta - p.TgtT) > p.ST;
            string sWhat = fMissD && fMissT ? "delta and theta targets" : fMissD ? "delta target" : "theta target";
            if ((fMissD || fMissT) && !req.AllowNewStrikes)
                notes.Add("The legs held can't hit the " + sWhat + " exactly; this is the closest. Tick \"Allow me to open new strikes\" to get nearer.");
            else if (fMissD || fMissT)
                notes.Add("Closest trade found within 4 legs; the " + sWhat + " is not met exactly.");
            // An even close (the same % of every leg) moves delta and theta by about that % too; say where the sliders
            // would need to be for one, when they're somewhere else.
            if (pQ > 0 && heldCount(cands) <= MaxLegs && (p.PosD != 0 || p.PosT != 0))
            {
                double evenD = 0, evenT = 0;
                for (int i = 0; i < cands.Count; i++)
                {
                    if (cands[i].New) continue;
                    int k = -Math.Sign(cands[i].Held) * p.K[i];
                    evenD += k * cands[i].D; evenT += k * cands[i].T;
                }
                int nEvenD = p.PosD == 0 ? 0 : (int)Math.Round(evenD / p.PosD * 100);
                int nEvenT = p.PosT == 0 ? 0 : (int)Math.Round(evenT / p.PosT * 100);
                if (Math.Abs(nEvenD - pD) >= 2 || Math.Abs(nEvenT - pT) >= 2)
                    notes.Add("For an even close (" + string.Join("/", cands.Where(c => !c.New).Select(c => p.K[cands.IndexOf(c)])) + ") set Delta to "
                        + (nEvenD > 0 ? "+" : "") + nEvenD + "% and Theta to " + (nEvenT > 0 ? "+" : "") + nEvenT + "%.");
            }
            resp.Note = string.Join("  ", notes);
            return resp;
        }

        private static int heldCount(List<Cand> c) => c.Count(x => !x.New);

        private static double Sq(double x) => x * x;

        // ---------------- solver ----------------

        // The position, the targets and how much a miss of each weighs.
        private class Plan
        {
            public double PosD, PosT, TgtD, TgtT, SD, ST, SN;
            public int PosN, TgtN;
            public int[] K = new int[0];   // per candidate: contracts for an even close of that leg (0 for new strikes)
        }

        private static Plan Targets(List<Cand> c, double pQ, double pD, double pT)
        {
            var held = c.Where(x => !x.New).ToList();
            var p = new Plan
            {
                PosD = held.Sum(x => x.Held * x.D),
                PosT = held.Sum(x => x.Held * x.T),
                PosN = held.Sum(x => Math.Abs(x.Held)),
                K = c.Select(x => x.New || pQ == 0 ? 0 : (int)Math.Ceiling(Math.Abs(pQ) / 100.0 * Math.Abs(x.Held) - 1e-9)).ToArray(),
            };
            p.TgtD = p.PosD * pD / 100.0;
            p.TgtT = p.PosT * pT / 100.0;
            p.TgtN = p.K.Sum();
            // A miss of 2% of the position's delta (or theta) weighs as much as a 25% miss on size. For a nearly hedged
            // position the scale is taken from the legs' gross delta / theta, so a tiny net doesn't make it impossible.
            p.SD = Math.Max(1, Math.Max(Math.Abs(p.PosD), held.Sum(x => Math.Abs(x.Held * x.D)) / 4)) * 0.02;
            p.ST = Math.Max(0.01, Math.Max(Math.Abs(p.PosT), held.Sum(x => Math.Abs(x.Held * x.T)) / 4)) * 0.02;
            // No size asked for (only a delta / theta change): size barely matters.
            p.SN = p.TgtN == 0 ? Math.Max(1, p.PosN) : Math.Max(1, p.TgtN * 0.25);
            return p;
        }

        private static int[] Solve(List<Cand> c, Plan p, double pQ)
        {
            int n = c.Count;
            int tgtN = p.TgtN; double tgtD = p.TgtD, tgtT = p.TgtT, sN = p.SN, sD = p.SD, sT = p.ST;
            int Legs(int[] t) { int k = 0; foreach (int v in t) if (v != 0) k++; return k; }
            // Tie-breaker: stay near an even close of each leg held (so 3/3/3/3 beats 0/1/7/4 when both hit the targets).
            double Shape(int i, int v) => c[i].New ? 0 : Sq((Math.Abs(v) - p.K[i]) / (p.K[i] + 1.0)) * 0.1;

            var starts = new List<int[]>();
            // 1) Proportional on the (up to 4) biggest legs held.
            var s1 = new int[n];
            foreach (int i in Enumerable.Range(0, n).Where(i => !c[i].New).OrderByDescending(i => Math.Abs(c[i].Held)).Take(MaxLegs))
                s1[i] = Math.Clamp(Math.Sign(pQ >= 0 ? -c[i].Held : c[i].Held) * p.K[i], c[i].Lo, c[i].Hi);
            starts.Add(s1);
            starts.Add(new int[n]);   // 2) nothing
            // 3) One held leg alone at its proportional size.
            for (int i = 0; i < n; i++)
            {
                if (c[i].New || s1[i] == 0) continue;
                var s = new int[n];
                s[i] = s1[i];
                starts.Add(s);
            }

            int[] steps = { 1, 2, 5, 10, 25, 50, 100 };
            int[] pairSteps = { -5, -1, 1, 5 };
            int[]? best = null; double bestCost = double.MaxValue;
            foreach (var start in starts)
            {
                int[] t = (int[])start.Clone();
                if (Legs(t) > MaxLegs) continue;
                // Running totals of t, so a move is priced in O(1).
                double d = 0, th = 0, shape = 0; int nAll = 0, nLegs = 0, nNew = 0;
                for (int i = 0; i < n; i++)
                {
                    shape += Shape(i, t[i]);
                    if (t[i] == 0) continue;
                    d += t[i] * c[i].D; th += t[i] * c[i].T; nAll += Math.Abs(t[i]); nLegs++;
                    if (c[i].New) nNew += Math.Abs(t[i]);
                }
                double Score(double dd, double tt, int na, int nl, int nn, double sh)
                {
                    double eN = (na - tgtN) / sN, eD = (dd - tgtD) / sD, eT = (tt - tgtT) / sT;
                    return eN * eN + eD * eD + eT * eT + 0.01 * nl + 0.001 * nn + sh;
                }
                double cur = Score(d, th, nAll, nLegs, nNew, shape);

                for (int iter = 0; iter < 2000; iter++)
                {
                    double moveCost = cur - 1e-12;
                    int bi = -1, bvi = 0, bj = -1, bvj = 0;
                    // Price changing leg i to vi (and leg j to vj when j >= 0).
                    void Try(int i, int vi, int j, int vj)
                    {
                        double dd = d + (vi - t[i]) * c[i].D, tt = th + (vi - t[i]) * c[i].T;
                        int na = nAll + Math.Abs(vi) - Math.Abs(t[i]);
                        int nl = nLegs + (vi != 0 ? 1 : 0) - (t[i] != 0 ? 1 : 0);
                        int nn = nNew + (c[i].New ? Math.Abs(vi) - Math.Abs(t[i]) : 0);
                        double sh = shape + Shape(i, vi) - Shape(i, t[i]);
                        if (j >= 0)
                        {
                            dd += (vj - t[j]) * c[j].D; tt += (vj - t[j]) * c[j].T;
                            na += Math.Abs(vj) - Math.Abs(t[j]);
                            nl += (vj != 0 ? 1 : 0) - (t[j] != 0 ? 1 : 0);
                            nn += c[j].New ? Math.Abs(vj) - Math.Abs(t[j]) : 0;
                            sh += Shape(j, vj) - Shape(j, t[j]);
                        }
                        if (nl > MaxLegs) return;
                        double v = Score(dd, tt, na, nl, nn, sh);
                        if (v < moveCost) { moveCost = v; bi = i; bvi = vi; bj = j; bvj = vj; }
                    }
                    // Single-leg moves.
                    for (int i = 0; i < n; i++)
                    {
                        foreach (int s in steps)
                        {
                            if (t[i] + s <= c[i].Hi) Try(i, t[i] + s, -1, 0);
                            if (t[i] - s >= c[i].Lo) Try(i, t[i] - s, -1, 0);
                        }
                        if (t[i] != 0) Try(i, 0, -1, 0);
                    }
                    // Two-leg moves (shift size between legs, or swap one leg out for another).
                    for (int i = 0; i < n; i++)
                    {
                        for (int j = i + 1; j < n; j++)
                        {
                            foreach (int a in pairSteps)
                            {
                                int vi = t[i] + a;
                                if (vi < c[i].Lo || vi > c[i].Hi) continue;
                                foreach (int b in pairSteps)
                                {
                                    int vj = t[j] + b;
                                    if (vj < c[j].Lo || vj > c[j].Hi) continue;
                                    Try(i, vi, j, vj);
                                }
                                if (t[j] != 0) Try(i, vi, j, 0);   // move i, drop j
                            }
                            if (t[i] != 0)
                            {
                                foreach (int b in pairSteps)   // drop i, move j
                                {
                                    int vj = t[j] + b;
                                    if (vj >= c[j].Lo && vj <= c[j].Hi) Try(i, 0, j, vj);
                                }
                            }
                        }
                    }
                    if (bi < 0) break;
                    void Apply(int i, int v)
                    {
                        d += (v - t[i]) * c[i].D; th += (v - t[i]) * c[i].T;
                        nAll += Math.Abs(v) - Math.Abs(t[i]);
                        nLegs += (v != 0 ? 1 : 0) - (t[i] != 0 ? 1 : 0);
                        if (c[i].New) nNew += Math.Abs(v) - Math.Abs(t[i]);
                        shape += Shape(i, v) - Shape(i, t[i]);
                        t[i] = v;
                    }
                    Apply(bi, bvi);
                    if (bj >= 0) Apply(bj, bvj);
                    cur = moveCost;
                }
                if (cur < bestCost) { bestCost = cur; best = t; }
            }
            return best ?? new int[n];
        }

        // ---------------- candidates and Greeks ----------------

        // Nearby strikes (calls and puts) in the expirations held, not already held: either side, up to the biggest leg.
        private static async Task<List<Cand>> NewStrikes(string sUnd, List<Cand> held, int nMax)
        {
            var list = new List<Cand>();
            var heldSyms = new HashSet<string>(held.Select(h => h.Leg.Symbol), StringComparer.Ordinal);
            foreach (var g in held.GroupBy(h => h.Leg.ExpirationKey))
            {
                var chain = await OptionChainService.Get(TestNet, sUnd, g.Key);
                var exp = chain.Expirations.FirstOrDefault(e => e.Key == chain.SelectedKey);
                if (exp == null || exp.Key != g.Key || exp.Strikes.Count == 0) continue;
                var strikes = exp.Strikes;
                int lo = int.MaxValue, hi = -1;
                foreach (var h in g)
                {
                    int ix = strikes.FindIndex(s => s.Strike == h.Leg.Strike);
                    if (ix < 0) continue;
                    lo = Math.Min(lo, ix); hi = Math.Max(hi, ix);
                }
                if (hi < 0) continue;
                var any = g.First().Leg;
                for (int ix = Math.Max(0, lo - StrikesAround); ix <= Math.Min(strikes.Count - 1, hi + StrikesAround); ix++)
                {
                    var s = strikes[ix];
                    foreach (bool fCall in new[] { true, false })
                    {
                        string sSym = fCall ? s.CallSymbol : s.PutSymbol;
                        string sStream = fCall ? s.CallStreamerSymbol : s.PutStreamerSymbol;
                        if (sSym == "" || sStream == "" || heldSyms.Contains(sSym)) continue;
                        list.Add(new Cand
                        {
                            New = true,
                            Lo = -nMax, Hi = nMax,
                            Leg = new QuantOrderLeg
                            {
                                Underlying = sUnd, Root = exp.Root, Expiration = exp.Date, DaysToExpiration = exp.DaysToExpiration,
                                SettlementType = exp.SettlementType, Strike = s.Strike,
                                OptionType = fCall ? QuantOrderLeg.Call : QuantOrderLeg.Put,
                                Symbol = sSym, StreamerSymbol = sStream,
                                Multiplier = exp.SharesPerContract > 0 ? exp.SharesPerContract : any.Multiplier,
                            },
                        });
                    }
                }
            }
            // Nearest to the held strikes first, if there are too many.
            return list.OrderBy(c => held.Min(h => Math.Abs(h.Leg.Strike - c.Leg.Strike))).Take(MaxNewCandidates).ToList();
        }

        private static async Task<Dictionary<string, QuantQuote>> Greeks(MarketDataHub hub, List<Cand> cands)
        {
            var syms = cands.Select(c => c.Leg.StreamerSymbol).Where(s => s != "").Distinct().ToList();
            var need = cands.Where(c => !c.New).Select(c => c.Leg.StreamerSymbol).ToHashSet(StringComparer.Ordinal);
            var until = DateTime.UtcNow + GreeksWait;
            var started = DateTime.UtcNow;
            Dictionary<string, QuantQuote> got = new(StringComparer.Ordinal);
            while (true)
            {
                got = hub.GetQuotes(syms).Where(q => q.Delta.HasValue && q.Theta.HasValue).ToDictionary(q => q.Symbol, q => q, StringComparer.Ordinal);
                bool fHeld = need.All(got.ContainsKey);
                bool fAll = got.Count >= syms.Count;
                // New strikes are optional: give them a couple of seconds once the held legs are in.
                if (fAll || (fHeld && DateTime.UtcNow - started > TimeSpan.FromSeconds(3)) || DateTime.UtcNow > until) return got;
                await Task.Delay(300);
            }
        }

        private static string Label(Cand c) =>
            c.Leg.ExpirationLabel + " " + QuantOrderMath.Px(c.Leg.Strike) + " " + c.Leg.OptionType;

        private static DateTime Exp(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : DateTime.MinValue;
    }
}
