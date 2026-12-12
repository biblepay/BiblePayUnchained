using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // History tab: filled option orders straight from TastyTrade (so fills from TastyTrade's own app show too), and
    // closing orders for them, optionally sized to everything the account still holds of that spread.
    public static class HistoryService
    {
        private const bool TestNet = OrderService.TestNet;
        private const int PerPage = 100;
        private const int MaxPages = 10;   // up to 1000 orders per account

        public static async Task<List<QuantWorkingOrder>> Filled(QuantOrderHistoryRequest? req)
        {
            req ??= new QuantOrderHistoryRequest();
            int nDays = Math.Max(1, Math.Min(365, req.Days));
            string sUnderlying = (req.Underlying ?? "").Trim().ToUpperInvariant();
            string sStart = AnalysisStore.TodayInNewYork().AddDays(-nDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var list = new List<QuantWorkingOrder>();

            foreach (string sAccount in await PositionService.Accounts(TestNet))
            {
                var held = req.OpenOnly ? await OrderService.Held(sAccount, sUnderlying) : null;
                for (int nPage = 0; nPage < MaxPages; nPage++)
                {
                    string sPath = "/accounts/" + Uri.EscapeDataString(sAccount) + "/orders?status[]=Filled&start-date=" + sStart
                        + "&per-page=" + PerPage + "&page-offset=" + nPage
                        + (sUnderlying != "" ? "&underlying-symbol=" + Uri.EscapeDataString(sUnderlying) : "");
                    JToken j = await TastyClient.GetAsync(TestNet, sPath);
                    var items = (j["data"]?["items"] as JArray) ?? new JArray();
                    foreach (JToken o in items)
                    {
                        if (!string.Equals(o.Value<string>("status"), "Filled", StringComparison.OrdinalIgnoreCase)) continue;
                        QuantWorkingOrder? w = OrderService.FromBroker(sAccount, o);   // null for stock / non-option orders
                        if (w == null) continue;
                        if (sUnderlying != "" && w.Underlying != sUnderlying) continue;
                        if (held != null && !StillOpen(w, held)) continue;
                        w.Updated = When(o.Value<string>("terminal-at")) ?? When(o.Value<string>("updated-at")) ?? w.Placed;
                        // The Quant trade (and its source) when Quant sent or adopted it.
                        var known = WorkingOrderStore.FindByBroker(sAccount, w.BrokerOrderId);
                        if (known.HasValue)
                        {
                            w.Id = known.Value.Order.Id;
                            w.Source = known.Value.Order.Source;
                            w.ReplaceCount = known.Value.Order.ReplaceCount;
                            w.AutoWork = known.Value.Order.AutoWork;
                        }
                        else
                        {
                            w.Id = "";
                            w.Source = "BROKER";
                        }
                        list.Add(w);
                    }
                    int nPages = j["pagination"]?.Value<int?>("total-pages") ?? 0;
                    if (items.Count < PerPage || (nPages > 0 && nPage + 1 >= nPages)) break;
                }
            }
            return list.OrderByDescending(w => w.Updated).ToList();
        }

        // Every leg flipped. MaxQuantity: k = the largest whole number of spreads the account holds in every leg
        // (in the same direction the filled order opened them), and each closing leg is k x its ratio.
        public static async Task<QuantClosingOrderResponse> Closing(QuantClosingOrderRequest? req)
        {
            if (req == null || req.Legs == null || req.Legs.Count == 0 || req.Legs.Count > 4) throw new OrderException("Pick a filled order of 1 to 4 legs.");
            var accounts = await PositionService.Accounts(TestNet);
            if (!accounts.Contains(req.Account ?? "")) throw new OrderException("That order's account isn't open on this login.");
            string sUnderlying = req.Legs[0].Underlying ?? "";
            if (req.Legs.Any(l => l.Underlying != sUnderlying || l.Quantity < 1 || string.IsNullOrEmpty(l.Symbol)))
                throw new OrderException("That order's legs can't be closed from here.");

            int g = QuantOrderMath.SpreadQuantity(req.Legs);
            var resp = new QuantClosingOrderResponse();
            int nUnits = g;   // a plain close: the same size as the fill
            if (req.MaxQuantity)
            {
                var held = await OrderService.Held(req.Account!, sUnderlying);
                nUnits = int.MaxValue;
                var parts = new List<string>();
                foreach (var l in req.Legs)
                {
                    int nRatio = l.Quantity / g;
                    held.TryGetValue(l.Symbol, out decimal h);
                    decimal dSame = l.Side == QuantOrderLeg.Buy ? Math.Max(0, h) : Math.Max(0, -h);   // still open the way it was opened
                    nUnits = Math.Min(nUnits, (int)Math.Floor(dSame / nRatio));
                    parts.Add((h > 0 ? "+" : "") + h.ToString("0", CultureInfo.InvariantCulture));
                }
                if (nUnits < 1)
                    throw new OrderException("Nothing left to close: account " + req.Account + " doesn't hold every leg of this spread the way it was opened ("
                        + string.Join(" / ", parts) + ").");
                resp.Note = "Closes x" + nUnits + ": account " + req.Account + " holds " + string.Join(" / ", parts)
                    + ". Other positions sharing these options would be closed too; check before you send it.";
            }

            foreach (var l in req.Legs)
            {
                var c = l.Clone();
                c.Side = l.Side == QuantOrderLeg.Buy ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
                c.Quantity = l.Quantity / g * nUnits;
                c.Action = "";        // Review decides (to Close, from the positions)
                c.OpenPrice = null;
                c.DaysToExpiration = Math.Max(0, (int)(Exp(c.Expiration) - AnalysisStore.TodayInNewYork()).TotalDays);
                resp.Legs.Add(c);
            }
            if (resp.Legs.Any(l => Exp(l.Expiration) < AnalysisStore.TodayInNewYork()))
                throw new OrderException("That order has an expired leg.");
            return resp;
        }

        // Open positions only: the order opened at least one leg that the account still holds the same way
        // (bought and still long, or sold and still short). Closing orders and expired/closed trades drop out.
        private static bool StillOpen(QuantWorkingOrder w, Dictionary<string, decimal> held) =>
            w.Legs.Any(l => (l.Action ?? "").EndsWith("Open", StringComparison.OrdinalIgnoreCase)
                && held.TryGetValue(l.Symbol, out decimal h)
                && (l.Side == QuantOrderLeg.Buy ? h > 0 : h < 0));

        private static DateTime Exp(string s) =>
            DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d : DateTime.MinValue;

        private static DateTime? When(string? s) =>
            DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime d) ? d : null;
    }
}
