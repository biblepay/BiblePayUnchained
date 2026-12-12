using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Calendar tab: the dates that need attention for what is held.
    //   Expiration  every date a held option expires (dailies included), per underlying, with the legs. Critical when
    //               short legs expire, or when it leaves other legs open (the short leg of a calendar or diagonal).
    //   Earnings    the next report TastyTrade knows (estimated or confirmed, BMO / AMC). Critical when held options
    //               are still open after the report.
    //   ExDividend  TastyTrade only keeps the last ex-date, so the next one is projected quarterly (marked estimated).
    //               Critical when short calls are open over it (early assignment the day before).
    // Earnings can also be added for the symbols in the user's watchlists.
    public static class CalendarService
    {
        private const int MaxSymbols = 400;
        private static readonly TimeSpan MetricsTtl = TimeSpan.FromMinutes(30);
        private static readonly ConcurrentDictionary<string, (DateTime At, JToken Item)> _metrics = new();

        public static async Task<QuantCalendarResponse> Get(bool fTestNet, string sUserId, bool fWatchlists)
        {
            DateTime today = AnalysisStore.TodayInNewYork();
            var resp = new QuantCalendarResponse { Today = today, AtUtc = DateTime.UtcNow, IncludeWatchlists = fWatchlists };
            var (hold, nOther) = await SummaryService.ReadHoldings(fTestNet);
            var opts = hold.Values.Where(h => h.Leg != null).ToList();
            var held = new HashSet<string>(hold.Values.Select(h => h.Underlying), StringComparer.Ordinal);

            // Underlying prices if the quote feed already has them (no waiting): used to flag short legs in the money.
            var price = new Dictionary<string, double>(StringComparer.Ordinal);
            var hub = MarketDataHub.Instance;
            if (hub != null && held.Count > 0)
            {
                foreach (var q in hub.GetQuotes(held))
                {
                    double? p = q.Last ?? q.Mark ?? q.Mid;
                    if (p > 0) price[q.Symbol] = p.Value;
                }
            }

            // ---- expirations ----
            foreach (var g in opts.GroupBy(h => (h.Underlying, h.Leg!.Expiration, Am: AmSettled(h.Leg!.Root))))
            {
                DateTime d = SummaryService.Exp(g.Key.Expiration);
                var legs = g.OrderBy(h => h.Leg!.OptionType).ThenBy(h => h.Leg!.Strike).ToList();
                // AM-settled: the last chance to trade is the session before; the event goes on that day.
                DateTime dLast = g.Key.Am ? PreviousWeekday(d) : d;
                if (dLast < today) dLast = d;   // settlement morning: trading already stopped; show it today
                var e = new QuantCalendarEvent
                {
                    Date = dLast,
                    DaysAway = (int)(dLast - today).TotalDays,
                    AmSettled = g.Key.Am,
                    SettlesOn = g.Key.Am ? d : null,
                    Kind = QuantCalendarEvent.Expiration,
                    Underlying = g.Key.Underlying,
                    Contracts = legs.Sum(h => Math.Abs(h.Qty)),
                    ShortContracts = legs.Where(h => h.Qty < 0).Sum(h => -h.Qty),
                };
                e.Title = legs.Count + " leg" + (legs.Count == 1 ? "" : "s") + (g.Key.Am ? " stop trading" : " expire" + (legs.Count == 1 ? "s" : ""))
                    + (e.ShortContracts > 0 ? " (" + e.ShortContracts + " short)" : "")
                    + (g.Key.Am ? " - AM-settled" : "");
                foreach (var h in legs)
                {
                    e.Legs.Add((h.Qty > 0 ? "+" : "") + h.Qty + " " + QuantOrderMath.Px(h.Leg!.Strike) + " " + h.Leg.OptionType + "   " + h.Account);
                }

                var warn = new List<string>();
                if (g.Key.Am && dLast == d)
                {
                    warn.Add("AM-settled: trading stopped yesterday; it settles on this morning's opening prices.");
                }
                else if (g.Key.Am)
                {
                    warn.Add("AM-settled: last trading day is " + dLast.ToString("ddd MMM d", CultureInfo.InvariantCulture)
                        + "; it settles on the " + d.ToString("ddd MMM d", CultureInfo.InvariantCulture) + " opening prices, with no way out in between.");
                }
                var later = opts.Where(h => h.Underlying == g.Key.Underlying && SummaryService.Exp(h.Leg!.Expiration) > d).ToList();
                if (later.Count > 0)
                {
                    string sNext = SummaryService.Exp(later.Select(h => h.Leg!.Expiration).Min()!).ToString("MMM d", CultureInfo.InvariantCulture);
                    int nShortLater = later.Where(h => h.Qty < 0).Sum(h => -h.Qty);
                    bool fShortHere = legs.Any(h => h.Qty < 0), fLongHere = legs.Any(h => h.Qty > 0);
                    bool fLongLater = later.Any(h => h.Qty > 0);
                    if (fLongHere && nShortLater > 0)
                    {
                        // Short calendar / diagonal: the long front leg covers the later shorts until it expires.
                        warn.Add("Long front leg of a short calendar / diagonal: once it expires, " + nShortLater + " later short contract"
                            + (nShortLater == 1 ? " is" : "s are") + " uncovered (next expiry " + sNext + "). Close or roll the position by "
                            + dLast.ToString("ddd MMM d", CultureInfo.InvariantCulture) + ".");
                    }
                    if (fShortHere && fLongLater)
                    {
                        warn.Add("Short leg of a calendar / diagonal: the later legs stay open (next expiry " + sNext + ").");
                    }
                    if (!(fLongHere && nShortLater > 0) && !(fShortHere && fLongLater))
                    {
                        warn.Add(later.Count + " other leg" + (later.Count == 1 ? " stays" : "s stay") + " open (next expiry " + sNext + ").");
                    }
                }
                bool fItmShort = false;
                if (price.TryGetValue(g.Key.Underlying, out double px))
                {
                    foreach (var h in legs.Where(h => h.Qty < 0))
                    {
                        double k = (double)h.Leg!.Strike;
                        bool fItm = h.Leg.OptionType == QuantOrderLeg.Call ? px > k : px < k;
                        if (!fItm) continue;
                        fItmShort = true;
                        warn.Add("Short " + QuantOrderMath.Px(h.Leg.Strike) + " " + h.Leg.OptionType + " is in the money ("
                            + g.Key.Underlying + " " + px.ToString("0.00", CultureInfo.InvariantCulture) + "): assignment risk.");
                    }
                }
                Flag(e, e.ShortContracts > 0 || later.Count > 0, fItmShort);
                e.Warning = string.Join("  ", warn);
                resp.Events.Add(e);
            }

            // ---- earnings and dividends ----
            var syms = held.ToList();
            int nCut = 0;
            if (fWatchlists)
            {
                var extra = WatchlistStore.GetAll(sUserId).SelectMany(w => w.Symbols)
                    .Select(s => (s ?? "").Trim().ToUpperInvariant())
                    .Where(s => s != "" && !s.Contains('/') && !held.Contains(s)).Distinct().ToList();
                nCut = Math.Max(0, syms.Count + extra.Count - MaxSymbols);
                syms.AddRange(extra.Take(MaxSymbols - syms.Count));
            }
            var metrics = await Metrics(fTestNet, syms);

            foreach (string s in syms)
            {
                if (!metrics.TryGetValue(s, out JToken? m)) continue;
                bool fHeld = held.Contains(s);
                var mine = opts.Where(h => h.Underlying == s).ToList();

                JToken? earn = m["earnings"];
                if (earn != null && earn.Type == JTokenType.Object && (earn.Value<bool?>("visible") ?? false)
                    && DateTime.TryParse(earn.Value<string>("expected-report-date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dEarn)
                    && dEarn.Date >= today)
                {
                    string sTod = (earn.Value<string>("time-of-day") ?? "").Trim().ToUpperInvariant();
                    var e = new QuantCalendarEvent
                    {
                        Date = dEarn.Date,
                        DaysAway = (int)(dEarn.Date - today).TotalDays,
                        Kind = QuantCalendarEvent.Earnings,
                        Underlying = s,
                        Held = fHeld,
                        Estimated = earn.Value<bool?>("estimated") ?? false,
                        Title = "Earnings" + (sTod == "BMO" ? " before the open" : sTod == "AMC" ? " after the close" : ""),
                    };
                    string sEps = earn.Value<string>("consensus-estimate") ?? "";
                    if (sEps != "") e.Legs.Add("Consensus EPS " + sEps);
                    // Options expiring on report day survive a BMO report but not an AMC one.
                    var through = mine.Where(h => { DateTime x = SummaryService.Exp(h.Leg!.Expiration); return x > e.Date || (x == e.Date && sTod != "AMC"); }).ToList();
                    if (through.Count > 0)
                    {
                        Flag(e, true, false);
                        e.Contracts = through.Sum(h => Math.Abs(h.Qty));
                        e.Warning = through.Count + " option leg" + (through.Count == 1 ? " is" : "s are") + " held through this report (IV crush, gap risk).";
                    }
                    resp.Events.Add(e);
                }

                if (!fHeld) continue;
                DateTime? dEx = NextExDate(m, today, out bool fProjected, out double dRate);
                if (dEx.HasValue && dEx.Value <= today.AddDays(120))
                {
                    var e = new QuantCalendarEvent
                    {
                        Date = dEx.Value,
                        DaysAway = (int)(dEx.Value - today).TotalDays,
                        Kind = QuantCalendarEvent.ExDividend,
                        Underlying = s,
                        Estimated = fProjected,
                        Title = "Ex-dividend" + (dRate > 0 ? " $" + dRate.ToString("0.00##", CultureInfo.InvariantCulture) : ""),
                    };
                    var shortCalls = mine.Where(h => h.Qty < 0 && h.Leg!.OptionType == QuantOrderLeg.Call && SummaryService.Exp(h.Leg.Expiration) >= e.Date).ToList();
                    if (shortCalls.Count > 0)
                    {
                        Flag(e, true, false);
                        e.Contracts = shortCalls.Sum(h => -h.Qty);
                        e.Warning = "Short calls open over the ex-date can be assigned early the day before.";
                    }
                    resp.Events.Add(e);
                }
            }

            resp.Events = resp.Events.OrderBy(e => e.Date).ThenBy(e => e.Kind == QuantCalendarEvent.Expiration ? 0 : 1)
                .ThenBy(e => e.Underlying, StringComparer.Ordinal).ToList();
            var notes = new List<string>();
            if (nOther > 0) notes.Add(nOther + " futures or other position" + (nOther == 1 ? " isn't" : "s aren't") + " shown.");
            if (nCut > 0) notes.Add(nCut + " watchlist symbols past " + MaxSymbols + " left out.");
            resp.Note = string.Join("  ", notes);
            BMSCommon.Common.Log("Quant calendar: " + resp.Events.Count + " events, " + syms.Count + " symbols, " + held.Count + " held");
            return resp;
        }

        // Standard (monthly) index options that settle on the expiration morning's opening prices. Their PM-settled
        // twins (SPXW, NDXP, RUTW, VIXW) trade through the expiration day.
        private static readonly HashSet<string> AmRoots = new(StringComparer.OrdinalIgnoreCase) { "SPX", "NDX", "RUT", "VIX", "DJX" };

        private static bool AmSettled(string? sRoot) => AmRoots.Contains((sRoot ?? "").Trim());

        // The trading day before an expiration (weekends skipped; exchange holidays aren't known here).
        private static DateTime PreviousWeekday(DateTime d)
        {
            d = d.AddDays(-1);
            while (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday) d = d.AddDays(-1);
            return d;
        }

        // A risky date is Critical (red) within CriticalDays, or at any distance when it is urgent anyway (a short leg in
        // the money); further out it is Watch (amber).
        private static void Flag(QuantCalendarEvent e, bool fRisk, bool fUrgent)
        {
            if (!fRisk && !fUrgent) return;
            e.Critical = fUrgent || e.DaysAway <= QuantCalendarEvent.CriticalDays;
            e.Watch = !e.Critical;
        }

        // The ex-date TastyTrade has if it is still ahead; otherwise the last one rolled forward a quarter at a time.
        private static DateTime? NextExDate(JToken m, DateTime today, out bool fProjected, out double dRate)
        {
            fProjected = false;
            double.TryParse(m.Value<string>("dividend-rate-per-share"), NumberStyles.Float, CultureInfo.InvariantCulture, out dRate);
            if (!DateTime.TryParse(m.Value<string>("dividend-ex-date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dLast)) return null;
            dLast = dLast.Date;
            if (dLast >= today) return dLast;
            if (dRate <= 0 || dLast < today.AddDays(-200)) return null;   // no dividend, or stopped paying
            DateTime d = dLast;
            while (d < today) d = d.AddMonths(3);
            fProjected = true;
            return d;
        }

        private static async Task<Dictionary<string, JToken>> Metrics(bool fTestNet, List<string> syms)
        {
            DateTime now = DateTime.UtcNow;
            var need = syms.Where(s => !_metrics.TryGetValue(s, out var c) || now - c.At > MetricsTtl).ToList();
            foreach (var chunk in need.Chunk(100))
            {
                try
                {
                    JToken j = await TastyClient.GetMarketMetrics(fTestNet, chunk);
                    foreach (JToken item in (j["data"]?["items"] as JArray) ?? new JArray())
                    {
                        string s = (item.Value<string>("symbol") ?? "").Trim().ToUpperInvariant();
                        if (s != "") _metrics[s] = (DateTime.UtcNow, item);
                    }
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("Quant calendar metrics: " + ex.Message);
                }
            }
            var result = new Dictionary<string, JToken>(StringComparer.Ordinal);
            foreach (string s in syms) if (_metrics.TryGetValue(s, out var c)) result[s] = c.Item;
            return result;
        }
    }
}
