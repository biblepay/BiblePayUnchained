using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Summary tab: every position in every account the token can see, grouped by underlying, with live Greeks, marks
    // and P/L from MarketDataHub. Options and shares count; futures and other instruments are only counted in a note.
    // Lots of one option opened at different times are merged per account (average open price weighted by size).
    public static class SummaryService
    {
        private static readonly TimeSpan QuoteWait = TimeSpan.FromSeconds(6);

        internal class Holding
        {
            public string Account = "", Underlying = "", Symbol = "", Kind = QuantSummaryLeg.Option;
            public QuantOrderLeg? Leg;
            public int Qty;              // signed
            public int Mult = 1;
            public double OpenCost;      // sum of open price x |qty| (for the weighted average)
            public int OpenQty;
            public bool American;        // Equity Option (index options are European-style)
        }

        // Early assignment: a short American put deep enough in the money that little time value is left. The owner
        // then gains by exercising, so assignment can come any day. Thresholds are per share.
        private const double ExtrinsicAlert = 0.25, ExtrinsicAlertHighPrice = 2.50, HighPrice = 1000;

        // Stress test: every underlying moved -50% .. +50% in 2.5% steps, right now, each option repriced with its own
        // model (American / European) at the volatility that reproduces its mark (held constant: sticky strike). The
        // Analyzer's defaults for rate and fallback volatility.
        private const double StressStep = 0.025, StressRange = 0.50, StressRate = 0.0375, StressDefaultVol = 0.30;

        public static async Task<QuantSummaryResponse> Get(bool fTestNet)
        {
            var resp = new QuantSummaryResponse { AtUtc = DateTime.UtcNow };
            int nSteps = (int)Math.Round(StressRange / StressStep);
            for (int i = -nSteps; i <= nSteps; i++) resp.StressMoves.Add(i * StressStep);
            var (hold, nOther) = await ReadHoldings(fTestNet);
            DateTime today = Data.AnalysisStore.TodayInNewYork();

            // Live quotes: option legs (Greeks and marks) and the underlyings (price; marks for shares).
            var hub = MarketDataHub.Instance;
            var optSyms = hold.Values.Where(h => h.Leg != null && h.Leg.StreamerSymbol != "").Select(h => h.Leg!.StreamerSymbol).Distinct().ToList();
            var undSyms = hold.Values.Select(h => h.Underlying).Distinct().ToList();
            var quotes = new Dictionary<string, QuantQuote>(StringComparer.Ordinal);
            if (hub != null && hold.Count > 0)
            {
                var all = optSyms.Concat(undSyms).Distinct().ToList();
                DateTime until = DateTime.UtcNow + QuoteWait;
                while (true)
                {
                    quotes = hub.GetQuotes(all).GroupBy(q => q.Symbol).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
                    bool fDone = optSyms.All(s => quotes.TryGetValue(s, out var q) && q.Delta.HasValue && q.Theta.HasValue && MarkOf(q).HasValue)
                        && undSyms.All(s => quotes.TryGetValue(s, out var q) && PriceOf(q).HasValue);
                    if (fDone || DateTime.UtcNow > until) break;
                    await Task.Delay(300);
                }
            }

            foreach (var g in hold.Values.GroupBy(h => h.Underlying).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                quotes.TryGetValue(g.Key, out var uq);
                var pos = new QuantSummaryPosition
                {
                    Underlying = g.Key,
                    Price = uq == null ? null : PriceOf(uq),
                    Accounts = string.Join(", ", g.Select(h => h.Account).Distinct().OrderBy(a => a)),
                };
                if (pos.Price > 0) pos.Stress = resp.StressMoves.Select(_ => 0.0).ToList();
                foreach (var h in g.OrderBy(h => h.Kind == QuantSummaryLeg.Stock ? 0 : 1)
                    .ThenBy(h => h.Leg?.Expiration ?? "", StringComparer.Ordinal).ThenBy(h => h.Leg?.Strike ?? 0).ThenBy(h => h.Leg?.OptionType ?? ""))
                {
                    var l = new QuantSummaryLeg
                    {
                        Account = h.Account, Kind = h.Kind, Symbol = h.Symbol, Leg = h.Leg, Quantity = h.Qty,
                        OpenPrice = h.OpenQty > 0 && h.OpenCost > 0 ? h.OpenCost / h.OpenQty : null,
                    };
                    if (h.Leg != null)
                    {
                        l.Description = h.Leg.ExpirationLabel + " " + QuantOrderMath.Px(h.Leg.Strike) + " " + h.Leg.OptionType;
                        l.DaysToExpiration = Math.Max(0, (int)(Exp(h.Leg.Expiration) - today).TotalDays);
                        quotes.TryGetValue(h.Leg.StreamerSymbol, out var q);
                        double k = (double)h.Qty * h.Mult;
                        l.Mark = q == null ? null : MarkOf(q);
                        if (q?.Delta != null) l.Delta = q.Delta.Value * k;
                        if (q?.Gamma != null) l.Gamma = q.Gamma.Value * k;
                        if (q?.Theta != null) l.Theta = q.Theta.Value * k;
                        if (q?.Vega != null) l.Vega = q.Vega.Value * k;
                        l.American = h.American;
                        if (l.Mark.HasValue && pos.Price.HasValue)
                        {
                            double dStrike = (double)h.Leg.Strike, dSpot = pos.Price.Value;
                            bool fPut = h.Leg.OptionType == QuantOrderLeg.Put;
                            double dIntrinsic = Math.Max(0, fPut ? dStrike - dSpot : dSpot - dStrike);
                            l.Extrinsic = Math.Max(0, l.Mark.Value - dIntrinsic);
                            double dLimit = dSpot > HighPrice ? ExtrinsicAlertHighPrice : ExtrinsicAlert;
                            if (h.Qty < 0 && fPut && h.American && dIntrinsic > 0 && l.Extrinsic < dLimit)
                            {
                                l.Alert = "Early assignment risk: short American put " + QuantOrderMath.Px(h.Leg.Strike) + " is "
                                    + dIntrinsic.ToString("0.00", CultureInfo.InvariantCulture) + " in the money with only "
                                    + l.Extrinsic.Value.ToString("0.00", CultureInfo.InvariantCulture) + " of time value left (alert under "
                                    + dLimit.ToString("0.00", CultureInfo.InvariantCulture) + "). Close or roll it.";
                                pos.Alerts++;
                            }
                        }
                        if (pos.Stress.Count > 0) StressOption(pos, resp.StressMoves, h, q, l.Mark, resp.AtUtc);
                        pos.Contracts += Math.Abs(h.Qty);
                        if (l.Delta == null || l.Theta == null) pos.MissingGreeks++;
                        if (pos.DaysToNextExpiration == null || l.DaysToExpiration < pos.DaysToNextExpiration)
                        {
                            pos.DaysToNextExpiration = l.DaysToExpiration;
                            pos.NextExpiration = h.Leg.ExpirationLabel;
                        }
                    }
                    else
                    {
                        l.Description = "Shares";
                        l.Mark = pos.Price;
                        l.Delta = h.Qty;
                        l.Gamma = 0; l.Theta = 0; l.Vega = 0;
                        pos.Shares += h.Qty;
                        for (int i = 0; i < pos.Stress.Count; i++) pos.Stress[i] += h.Qty * pos.Price!.Value * resp.StressMoves[i];
                    }
                    if (l.Mark.HasValue && l.OpenPrice.HasValue) l.PnL = (l.Mark.Value - l.OpenPrice.Value) * h.Qty * h.Mult;
                    else pos.MissingMarks++;
                    if (l.OpenPrice.HasValue) pos.OpenValue += l.OpenPrice.Value * h.Qty * h.Mult;
                    pos.Delta += l.Delta ?? 0;
                    pos.Gamma += l.Gamma ?? 0;
                    pos.Theta += l.Theta ?? 0;
                    pos.Vega += l.Vega ?? 0;
                    pos.PnL += l.PnL ?? 0;
                    pos.Legs.Add(l);
                }
                resp.Positions.Add(pos);
            }

            var notes = new List<string>();
            if (hub == null) notes.Add("Live quotes aren't running on this API server: no Greeks or P/L.");
            int nMissing = resp.Positions.Sum(p => p.MissingGreeks);
            if (nMissing > 0) notes.Add(nMissing + " option leg" + (nMissing == 1 ? " has" : "s have") + " no live Greeks yet; refresh in a few seconds.");
            if (nOther > 0) notes.Add(nOther + " futures or other position" + (nOther == 1 ? " isn't" : "s aren't") + " shown.");
            int nAlerts = resp.Positions.Sum(p => p.Alerts);
            if (nAlerts > 0) notes.Insert(0, nAlerts + " short put" + (nAlerts == 1 ? " is" : "s are") + " at risk of early assignment.");
            resp.Note = string.Join("  ", notes);
            BMSCommon.Common.Log("Quant summary: " + resp.Positions.Count + " symbols, " + hold.Count + " holdings, " + nMissing + " without Greeks");
            return resp;
        }

        // Adds one option holding's P/L change at each stress move to its position. Volatility: the one at which the
        // model gives the leg's mark, else the streamed IV, else 30%. The change is measured from the model's value
        // today, so a 0% move is exactly 0.
        private static void StressOption(QuantSummaryPosition pos, List<double> moves, Holding h, QuantQuote? q, double? mark, DateTime nowUtc)
        {
            double s = pos.Price!.Value, k = (double)h.Leg!.Strike;
            bool fCall = h.Leg.OptionType == QuantOrderLeg.Call;
            double t = QuantOptionPricing.YearsToExpiration(h.Leg.Expiration, nowUtc);
            double? v = mark > 0 ? QuantOptionPricing.ImpliedVol(h.American, fCall, s, k, t, StressRate, 0, mark.Value) : null;
            if (v == null && q?.ImpliedVolatility > 0.001) v = q.ImpliedVolatility;
            double vol = v ?? StressDefaultVol;
            double v0 = QuantOptionPricing.Value(h.American, fCall, s, k, t, StressRate, vol);
            double n = (double)h.Qty * h.Mult;
            for (int i = 0; i < moves.Count; i++)
                pos.Stress[i] += (QuantOptionPricing.Value(h.American, fCall, s * (1 + moves[i]), k, t, StressRate, vol) - v0) * n;
        }

        // Each account's net liquidation value and option (derivative) buying power, only the ones asked for. An
        // account whose balances can't be read is left out (and logged).
        public static async Task<List<QuantAccountBalance>> Balances(bool fTestNet, bool fNetLiq, bool fOptionBp)
        {
            var list = new List<QuantAccountBalance>();
            foreach (string sAccount in await PositionService.Accounts(fTestNet))
            {
                try
                {
                    JToken j = await TastyClient.GetAsync(fTestNet, "/accounts/" + Uri.EscapeDataString(sAccount) + "/balances");
                    JToken d = j["data"] ?? new JObject();
                    list.Add(new QuantAccountBalance
                    {
                        Account = sAccount,
                        NetLiquidation = fNetLiq ? Money(d, "net-liquidating-value") : null,
                        OptionBuyingPower = fOptionBp ? Money(d, "derivative-buying-power") : null,
                    });
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("Quant summary balances " + sAccount + ": " + ex.Message);
                }
            }
            return list;
        }

        private static decimal? Money(JToken d, string sKey) =>
            decimal.TryParse(d.Value<string>(sKey), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal v) ? v : null;

        // Every account's open options and shares (expired legs dropped), merged per account and symbol; nOther counts
        // futures and other instruments that aren't shown.
        internal static async Task<(Dictionary<string, Holding> Hold, int Other)> ReadHoldings(bool fTestNet)
        {
            var hold = new Dictionary<string, Holding>(StringComparer.Ordinal);
            int nOther = 0;
            DateTime today = Data.AnalysisStore.TodayInNewYork();
            foreach (string sAccount in await PositionService.Accounts(fTestNet))
            {
                JToken j = await TastyClient.GetAsync(fTestNet, "/accounts/" + Uri.EscapeDataString(sAccount) + "/positions");
                foreach (JToken p in (j["data"]?["items"] as JArray) ?? new JArray())
                {
                    string sType = p.Value<string>("instrument-type") ?? "";
                    string sUnd = (p.Value<string>("underlying-symbol") ?? p.Value<string>("symbol") ?? "").Trim().ToUpperInvariant();
                    double.TryParse(p.Value<string>("average-open-price"), NumberStyles.Float, CultureInfo.InvariantCulture, out double dOpen);
                    if (sType == "Equity Option" || sType == "Index Option")
                    {
                        QuantOrderLeg? leg = PositionService.ToLeg(p, sUnd);
                        if (leg == null) continue;
                        if (Exp(leg.Expiration) < today) continue;   // expired, waiting for TastyTrade to remove it
                        var h = Add(hold, sAccount, sUnd, leg.Symbol, QuantSummaryLeg.Option, leg, leg.SignedQuantity, leg.Multiplier, dOpen);
                        h.American = sType == "Equity Option";
                    }
                    else if (sType == "Equity")
                    {
                        if (!decimal.TryParse(p.Value<string>("quantity"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal dQty)) continue;
                        int nQty = (int)Math.Abs(dQty);
                        if (nQty == 0) continue;
                        bool fShort = (p.Value<string>("quantity-direction") ?? "") == "Short" || dQty < 0;
                        Add(hold, sAccount, sUnd, sUnd, QuantSummaryLeg.Stock, null, fShort ? -nQty : nQty, 1, dOpen);
                    }
                    else nOther++;
                }
            }
            foreach (string k in hold.Where(x => x.Value.Qty == 0).Select(x => x.Key).ToList()) hold.Remove(k);
            return (hold, nOther);
        }

        private static Holding Add(Dictionary<string, Holding> hold, string sAccount, string sUnd, string sSymbol, string sKind,
            QuantOrderLeg? leg, int nSigned, int nMult, double dOpen)
        {
            string sKey = sAccount + "|" + sSymbol;
            if (!hold.TryGetValue(sKey, out var h))
            {
                h = new Holding { Account = sAccount, Underlying = sUnd, Symbol = sSymbol, Kind = sKind, Leg = leg, Mult = nMult };
                hold[sKey] = h;
            }
            h.Qty += nSigned;
            if (dOpen > 0) { h.OpenCost += dOpen * Math.Abs(nSigned); h.OpenQty += Math.Abs(nSigned); }
            if (h.Leg != null)
            {
                h.Leg.Quantity = Math.Abs(h.Qty);
                h.Leg.Side = h.Qty < 0 ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
            }
            return h;
        }

        private static double? MarkOf(QuantQuote q) =>
            q.Bid > 0 && q.Ask > 0 ? (q.Bid + q.Ask) / 2 : q.Mid ?? q.Mark ?? q.Last;

        private static double? PriceOf(QuantQuote q) => q.Last ?? q.Mark ?? q.Mid ?? (q.Bid > 0 && q.Ask > 0 ? (q.Bid + q.Ask) / 2 : null);

        internal static DateTime Exp(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : DateTime.MinValue;
    }
}
