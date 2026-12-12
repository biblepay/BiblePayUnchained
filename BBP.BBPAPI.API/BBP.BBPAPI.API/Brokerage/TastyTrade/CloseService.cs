using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Toolbox, Close Entire Position ("get me out of here"): the closing orders for everything held in one symbol in
    // the trading account, 4 legs each for as long as 4 legs are left (see QuantCloseAllRequest). Sends nothing: the
    // Widget reviews and sends them, then auto-works them.
    //
    // Each round picks the best 4 of the legs still open (every combination is tried) and how many of each to close:
    //   Delta neutral (default): per combination, the most contracts whose closing deltas cancel. Closing a contract
    //     changes the position's delta by c = -sign(held) x delta x multiplier; the longs (c > 0) and shorts (c < 0)
    //     each fill a budget of the smaller side's total, the legs with the least delta first (so the most contracts
    //     fit), rounded down. All 4 legs must close at least one. Score: contracts minus the delta left (100 shares
    //     weighs as one contract).
    //   Even: the same number of every leg (the smallest left of the 4), longs paired with shorts of the same type
    //     (a 2 long / 2 short order scores 16 per contract, 3/1 scores 4, all one way 0).
    // When no 4 legs can be balanced any more, the rest is closed in even orders. With 4 legs or fewer left, one
    // last order closes all of them.
    public static class CloseService
    {
        private const bool TestNet = OrderService.TestNet;
        private const int MaxLegs = 4;
        private const int MaxOrders = 40;
        private const int MaxCombinationLegs = 24;   // legs looked at per round (the biggest): C(24,4) = 10,626 tries
        private static readonly TimeSpan QuoteWait = TimeSpan.FromSeconds(8);

        private class Leg
        {
            public QuantOrderLeg Template = new QuantOrderLeg();
            public int Held;           // signed, held now
            public int Left;           // contracts still to close (after working closing orders and earlier rounds)
            public double C;           // position delta change per contract closed (shares)
            public double T;           // position theta change per contract closed ($/day)
            public QuantQuote? Q;
        }

        public static async Task<QuantCloseAllResponse> Build(string sUserId, QuantCloseAllRequest? req)
        {
            if (req == null) throw new OrderException("Nothing asked for.");
            string sUnd = (req.Underlying ?? "").Trim().ToUpperInvariant();
            if (sUnd == "") throw new OrderException("Pick a symbol.");
            var hub = MarketDataHub.Instance ?? throw new OrderException("Live quotes aren't running on this API server.");
            string sAccount = await OrderService.TradeAccount();
            DateTime today = AnalysisStore.TodayInNewYork();

            // Held legs, one per option.
            var legs = new Dictionary<string, Leg>(StringComparer.Ordinal);
            foreach (var pos in (await PositionService.Get(TestNet, sUnd)).Where(p => p.Account == sAccount))
            {
                foreach (var l in pos.Legs)
                {
                    if (Exp(l.Expiration) < today) continue;
                    if (!legs.TryGetValue(l.Symbol, out var x))
                    {
                        var t = l.Clone();
                        t.OpenPrice = null;
                        t.Action = "";
                        x = new Leg { Template = t };
                        legs[l.Symbol] = x;
                    }
                    x.Held += l.SignedQuantity;
                }
            }
            var all = legs.Values.Where(x => x.Held != 0).ToList();
            if (all.Count == 0) throw new OrderException("Account " + sAccount + " holds no " + sUnd + " options.");

            // Leave out what working orders already close (the unfilled part of each).
            int nWorking = 0;
            foreach (var w in (await OrderService.Sync(sUserId)).Where(w => w.Working && w.Account == sAccount))
            {
                int nUnits = Math.Max(1, w.Quantity);
                double dLeft = Math.Max(0, w.Quantity - w.FilledQuantity) / (double)nUnits;
                foreach (var wl in w.Legs)
                {
                    if (!legs.TryGetValue(wl.Symbol, out var x) || x.Held == 0) continue;
                    bool fCloses = wl.Side == QuantOrderLeg.Buy ? x.Held < 0 : x.Held > 0;
                    if (!fCloses) continue;
                    int n = (int)Math.Round(wl.Quantity * dLeft);
                    x.Left -= n;   // applied below, after Left is set
                    nWorking += n;
                }
            }
            foreach (var x in all) x.Left = Math.Max(0, Math.Abs(x.Held) + x.Left);

            // Quotes and Greeks for every leg.
            var quotes = await Quotes(hub, all.Select(x => x.Template.StreamerSymbol));
            foreach (var x in all)
            {
                quotes.TryGetValue(x.Template.StreamerSymbol, out var q);
                x.Q = q;
                int s = -Math.Sign(x.Held);
                x.C = s * (q?.Delta ?? 0) * x.Template.Multiplier;
                x.T = s * (q?.Theta ?? 0) * x.Template.Multiplier;
            }
            var noDelta = all.Where(x => x.Left > 0 && x.Q?.Delta == null).ToList();
            if (req.DeltaNeutral && noDelta.Count > 0)
                throw new OrderException("No live delta yet for " + string.Join(", ", noDelta.Select(Label)) + ". Try again in a few seconds, or untick Delta neutral.");

            var resp = new QuantCloseAllResponse
            {
                Account = sAccount, Underlying = sUnd,
                PositionContracts = all.Sum(x => Math.Abs(x.Held)),
                WorkingContracts = nWorking,
                PositionDelta = all.Sum(x => -x.C * Math.Abs(x.Held)),
                PositionTheta = all.Sum(x => -x.T * Math.Abs(x.Held)),
            };

            bool fNeutral = req.DeltaNeutral;
            int nPlain = 0;
            while (resp.Orders.Count < MaxOrders)
            {
                var open = all.Where(x => x.Left > 0).ToList();
                if (open.Count == 0) break;
                int[]? q = null;
                List<Leg> pick;
                bool fThisNeutral = false;
                if (open.Count <= MaxLegs)
                {
                    // The last order closes whatever is left. It counts as neutral when its delta is small next to the
                    // delta its legs close (within 10%, or under 10 shares): e.g. GLD 4 legs closing to -6.
                    pick = open;
                    q = open.Select(x => x.Left).ToArray();
                    double gross = 0;
                    for (int i = 0; i < pick.Count; i++) gross += q[i] * Math.Abs(pick[i].C);
                    double net = Math.Abs(Net(pick, q));
                    fThisNeutral = net <= Math.Max(10, gross * 0.10);
                }
                else
                {
                    var cand = open.OrderByDescending(x => x.Left * Math.Max(1, Math.Abs(x.C))).Take(MaxCombinationLegs).ToList();
                    (pick, q) = fNeutral ? BestNeutral(cand) : (new List<Leg>(), null);
                    if (q == null)
                    {
                        fNeutral = false;   // nothing balances any more: the rest in even orders
                        (pick, q) = BestEven(cand);
                    }
                    else fThisNeutral = true;
                }
                if (q == null || q.Sum() == 0) break;

                var order = new QuantCloseAllOrder { Neutral = fThisNeutral };
                for (int i = 0; i < pick.Count; i++)
                {
                    if (q[i] <= 0) continue;
                    var x = pick[i];
                    var leg = x.Template.Clone();
                    leg.Side = x.Held > 0 ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
                    leg.Quantity = q[i];
                    leg.DaysToExpiration = Math.Max(0, (int)(Exp(leg.Expiration) - today).TotalDays);
                    order.Legs.Add(leg);
                    order.Delta += q[i] * x.C;
                    order.Theta += q[i] * x.T;
                    order.Contracts += q[i];
                    x.Left -= q[i];
                }
                var bySym = pick.ToDictionary(x => x.Template.Symbol, x => x.Q, StringComparer.Ordinal);
                order.Mid = QuantOrderMath.NetPrice(order.Legs, l => bySym[l.Symbol]?.Mid);
                order.NaturalPay = QuantOrderMath.NetPrice(order.Legs, l => l.Side == QuantOrderLeg.Buy ? bySym[l.Symbol]?.Ask : bySym[l.Symbol]?.Bid);
                order.NaturalGet = QuantOrderMath.NetPrice(order.Legs, l => l.Side == QuantOrderLeg.Buy ? bySym[l.Symbol]?.Bid : bySym[l.Symbol]?.Ask);
                if (!fThisNeutral) nPlain++;
                resp.Orders.Add(order);
            }

            var notes = new List<string>();
            int nLeft = all.Sum(x => x.Left);
            if (nLeft > 0) notes.Add(nLeft + " contracts are not in these " + MaxOrders + " orders: run it again once they're working.");
            if (nWorking > 0) notes.Add(nWorking + " contracts already in working closing orders are left out.");
            if (req.DeltaNeutral && nPlain > 0)
                notes.Add(nPlain + " order" + (nPlain == 1 ? "" : "s") + " at the end can't be balanced (the legs left all lean one way): watch their delta.");
            resp.Note = string.Join("  ", notes);
            if (resp.Orders.Count == 0)
                throw new OrderException(nWorking > 0 ? "Everything held in " + sUnd + " is already in working closing orders." : "Nothing left to close.");
            BMSCommon.Common.Log("Quant close-all " + sUnd + ": " + resp.Orders.Count + " orders, " + resp.Orders.Sum(o => o.Contracts) + " contracts, "
                + nWorking + " already working, neutral " + req.DeltaNeutral);
            return resp;
        }

        // ---------------- fill cost report ----------------

        // The Widget, right after a run's orders were sent: remember them as one batch. Only the user's own trades.
        public static void Record(string sUserId, QuantCloseBatchRequest? req)
        {
            if (req == null || !Guid.TryParse(req.BatchId, out Guid batchId)) throw new OrderException("Missing run id.");
            int nSeq = 0;
            foreach (var it in req.Items ?? new List<QuantCloseBatchItem>())
            {
                nSeq++;
                if (!Guid.TryParse(it.OrderId, out Guid orderId) || WorkingOrderStore.Get(sUserId, it.OrderId) == null) continue;
                CloseBatchStore.Insert(sUserId, batchId, (req.Underlying ?? "").Trim().ToUpperInvariant(), nSeq, orderId,
                    Math.Round((decimal)it.Mid, 4), it.Natural.HasValue ? Math.Round((decimal)it.Natural.Value, 4) : null, Math.Max(1, it.Multiplier));
            }
        }

        // How a run did: each of its trades (and only those), what filled at what price against the mid when sent.
        public static async Task<QuantCloseReportResponse> Report(string sUserId, QuantCloseReportRequest? req)
        {
            var resp = new QuantCloseReportResponse();
            var recent = CloseBatchStore.Recent(sUserId, 20);
            resp.Batches = recent.Select(b => new QuantCloseBatchInfo { BatchId = b.BatchId.ToString(), Underlying = b.Underlying, Created = b.Created, Orders = b.Orders }).ToList();
            Guid batchId;
            if (!Guid.TryParse(req?.BatchId ?? "", out batchId))
            {
                if (recent.Count == 0) throw new OrderException("No Get Me Out runs yet.");
                batchId = recent[0].BatchId;
            }
            var rows = CloseBatchStore.Get(sUserId, batchId);
            if (rows.Count == 0) throw new OrderException("That run wasn't found.");
            resp.BatchId = batchId.ToString();
            resp.Underlying = rows[0].Underlying;
            resp.Created = rows.Min(r => r.Created);

            // Statuses and fills up to date from the broker, then each trade of the run.
            if (rows.Any(r => r.FillPrice == null)) await OrderService.Sync(sUserId);
            double natCost = 0; bool fNat = true;
            foreach (var row in rows)
            {
                var w = WorkingOrderStore.Get(sUserId, row.OrderId.ToString());
                if (w == null) continue;
                var line = new QuantCloseReportLine
                {
                    Seq = row.Seq, OrderId = w.Id, SpreadName = w.SpreadName, Units = w.Quantity, FilledUnits = w.FilledQuantity,
                    Status = w.Status, Working = w.Working, AutoWork = w.AutoWork != null && w.AutoWork.Active,
                    MidAtSend = (double)row.MidAtSend, NaturalAtSend = (double?)row.NaturalAtSend,
                    LimitNow = (double)(w.PriceEffect == QuantOrder.Credit ? -w.LimitPrice : w.LimitPrice),
                };
                if (w.FilledQuantity > 0)
                {
                    decimal? fill = row.FillPrice;
                    if (fill == null)
                    {
                        fill = await OrderService.FillPrice(w);
                        // Kept once the trade is done filling (a part fill may still get better or worse).
                        if (fill.HasValue && !w.Working) CloseBatchStore.SetFillPrice(row.BatchId, row.OrderId, fill.Value);
                    }
                    if (fill.HasValue)
                    {
                        line.FillPrice = (double)fill.Value;
                        line.CostDollars = (line.FillPrice.Value - line.MidAtSend) * w.FilledQuantity * row.Multiplier;
                        line.MidDollars = Math.Abs(line.MidAtSend) * w.FilledQuantity * row.Multiplier;
                        if (line.NaturalAtSend.HasValue) natCost += (line.NaturalAtSend.Value - line.MidAtSend) * w.FilledQuantity * row.Multiplier;
                        else fNat = false;
                    }
                }
                if (w.Working) resp.OrdersWorking++;
                else if (w.Status == "Filled") resp.OrdersFilled++;
                else resp.OrdersOther++;
                resp.Lines.Add(line);
            }
            resp.CostDollars = resp.Lines.Sum(l => l.CostDollars);
            resp.MidDollars = resp.Lines.Sum(l => l.MidDollars);
            resp.CostPercent = resp.MidDollars > 0 ? resp.CostDollars / resp.MidDollars * 100 : 0;
            resp.NaturalCostDollars = fNat && resp.Lines.Any(l => l.FillPrice.HasValue) ? natCost : (double?)null;
            var notes = new List<string>();
            if (resp.OrdersWorking > 0) notes.Add(resp.OrdersWorking + " still working: the totals cover what has filled so far.");
            if (resp.OrdersOther > 0) notes.Add(resp.OrdersOther + " cancelled or rejected.");
            resp.Note = string.Join("  ", notes);
            return resp;
        }

        private static double Net(List<Leg> legs, int[] q)
        {
            double d = 0;
            for (int i = 0; i < legs.Count; i++) d += q[i] * legs[i].C;
            return d;
        }

        // ---------------- choosing 4 legs ----------------

        private static IEnumerable<int[]> Combinations(int n)
        {
            for (int a = 0; a < n; a++)
                for (int b = a + 1; b < n; b++)
                    for (int c = b + 1; c < n; c++)
                        for (int d = c + 1; d < n; d++)
                            yield return new[] { a, b, c, d };
        }

        // The 4 legs (and how many of each) that close the most contracts with their deltas cancelling; null when no
        // 4 legs can each close at least one that way.
        private static (List<Leg>, int[]?) BestNeutral(List<Leg> cand)
        {
            double bestScore = double.MinValue;
            List<Leg> best = new List<Leg>();
            int[]? bestQ = null;
            foreach (var ix in Combinations(cand.Count))
            {
                var legs = ix.Select(i => cand[i]).ToList();
                int[]? q = NeutralSize(legs);
                if (q == null) continue;
                double score = q.Sum() - Math.Abs(Net(legs, q)) / 100.0;
                if (score > bestScore) { bestScore = score; best = legs; bestQ = q; }
            }
            return (best, bestQ);
        }

        // Closing quantities for these legs with the delta closed on the long side matching the short side. The legs
        // with the least delta go first on each side (the most contracts per share of delta). Null unless all close >= 1.
        private static int[]? NeutralSize(List<Leg> legs)
        {
            const double Flat = 1;   // under 1 share of delta per contract: counts as no delta
            double up = legs.Where(x => x.C > Flat).Sum(x => x.Left * x.C);
            double down = legs.Where(x => x.C < -Flat).Sum(x => x.Left * -x.C);
            double budget = Math.Min(up, down);
            var q = new int[legs.Count];
            double upLeft = budget, downLeft = budget;
            foreach (int i in Enumerable.Range(0, legs.Count).OrderBy(i => Math.Abs(legs[i].C)))
            {
                var x = legs[i];
                if (Math.Abs(x.C) <= Flat) { q[i] = x.Left; continue; }
                if (x.C > 0) { q[i] = Math.Min(x.Left, (int)Math.Floor(upLeft / x.C + 1e-9)); upLeft -= q[i] * x.C; }
                else { q[i] = Math.Min(x.Left, (int)Math.Floor(downLeft / -x.C + 1e-9)); downLeft -= q[i] * -x.C; }
            }
            // Rounding down leaves up to a contract's delta over on one side: trim the side that's over by one when
            // that gets closer to zero (and still leaves every leg in).
            for (int pass = 0; pass < 4; pass++)
            {
                double net = Net(legs, q);
                int iTrim = -1; double bestNet = Math.Abs(net);
                for (int i = 0; i < legs.Count; i++)
                {
                    if (q[i] <= 1 || Math.Sign(legs[i].C) != Math.Sign(net)) continue;
                    double n2 = Math.Abs(net - legs[i].C);
                    if (n2 < bestNet) { bestNet = n2; iTrim = i; }
                }
                if (iTrim < 0) break;
                q[iTrim]--;
            }
            return q.All(v => v >= 1) ? q : null;
        }

        // The same number of every leg, longs paired with shorts of the same type, as many as possible.
        private static (List<Leg>, int[]?) BestEven(List<Leg> cand)
        {
            double bestScore = double.MinValue;
            List<Leg> best = new List<Leg>();
            int[]? bestQ = null;
            foreach (var ix in Combinations(cand.Count))
            {
                var legs = ix.Select(i => cand[i]).ToList();
                int n = legs.Min(x => x.Left);
                if (n <= 0) continue;
                int Bal(string sType) => Math.Abs(legs.Count(x => x.Template.OptionType == sType && x.Held > 0) - legs.Count(x => x.Template.OptionType == sType && x.Held < 0));
                int unpaired = Bal(QuantOrderLeg.Call) + Bal(QuantOrderLeg.Put);
                var q = legs.Select(x => n).ToArray();
                double score = n * Sq(MaxLegs - unpaired) + 0.01 * n - Math.Abs(Net(legs, q)) / 10000.0;
                if (score > bestScore) { bestScore = score; best = legs; bestQ = q; }
            }
            return (best, bestQ);
        }

        private static double Sq(double x) => x * x;

        // ---------------- quotes ----------------

        private static async Task<Dictionary<string, QuantQuote>> Quotes(MarketDataHub hub, IEnumerable<string> symbols)
        {
            var syms = symbols.Where(s => s != "").Distinct().ToList();
            var until = DateTime.UtcNow + QuoteWait;
            while (true)
            {
                var got = hub.GetQuotes(syms).GroupBy(q => q.Symbol).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
                bool fAll = syms.All(s => got.TryGetValue(s, out var q) && q.Delta.HasValue && q.Bid.HasValue && q.Ask.HasValue);
                if (fAll || DateTime.UtcNow > until) return got;
                await Task.Delay(300);
            }
        }

        private static string Label(Leg x) =>
            x.Template.ExpirationLabel + " " + QuantOrderMath.Px(x.Template.Strike) + " " + x.Template.OptionType;

        private static DateTime Exp(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : DateTime.MinValue;
    }
}
