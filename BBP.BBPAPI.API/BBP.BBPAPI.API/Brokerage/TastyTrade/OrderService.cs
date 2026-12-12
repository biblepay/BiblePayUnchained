using BBP.CORE.API.Brokerage.Data;
using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Real option orders at TastyTrade: Preview (dry run), Place, Replace (new price), Cancel, and Sync (the user's
    // trades with their current status at the broker). Every trade is stored in brokerage.WorkingOrder under a GUID
    // that stays the same across replacements, with a history row per action, so an algorithm can work it later.
    // Opening vs closing is decided per leg from the account's positions (Buy to Close when the account is short it).
    // All calls are serialized: a sync can't adopt an order that Place is about to record.
    public static class OrderService
    {
        public const bool TestNet = false;
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);
        private static readonly Regex SymbolPattern = new Regex(@"^[A-Z0-9 ./]{1,64}$");
        private static readonly HashSet<string> Done = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Filled", "Cancelled", "Expired", "Rejected", "Removed" };

        public static async Task<QuantOrderPreviewResponse> Preview(QuantOrder? order)
        {
            Validate(order);
            await Gate.WaitAsync();
            try
            {
                string sAccount = await TradeAccount();
                var legs = await WithActions(sAccount, order!.Legs);
                JToken j = await TastyClient.SendAsync(TestNet, HttpMethod.Post,
                    "/accounts/" + Uri.EscapeDataString(sAccount) + "/orders/dry-run", Body(legs, order.LimitPrice, order.PriceEffect, order.TimeInForce));
                JToken d = j["data"] ?? new JObject();
                var resp = new QuantOrderPreviewResponse { Account = sAccount, Legs = legs };
                JToken? bp = d["buying-power-effect"];
                if (bp != null) resp.BuyingPowerChange = Signed(bp, "change-in-buying-power");
                JToken? fee = d["fee-calculation"];
                if (fee != null) resp.Fees = Dec(fee.Value<string>("total-fees"));
                foreach (JToken w in (d["warnings"] as JArray) ?? new JArray())
                {
                    string? s = w.Value<string>("message");
                    if (!string.IsNullOrEmpty(s)) resp.Warnings.Add(s);
                }
                return resp;
            }
            finally
            {
                Gate.Release();
            }
        }

        // Sends the order. sClientOrderId (made by the client at Review) becomes the trade's id; a second Place with
        // the same id is refused. A broker rejection is recorded too (Status = Rejected) and returned as an error.
        public static async Task<QuantWorkingOrder> Place(string sUserId, string sClientOrderId, QuantOrder? order)
        {
            Validate(order);
            if (!Guid.TryParse(sClientOrderId, out Guid id)) throw new OrderException("Missing order id: please Review again.");
            await Gate.WaitAsync();
            try
            {
                if (WorkingOrderStore.Exists(id)) throw new OrderException("This order was already sent.");
                string sAccount = await TradeAccount();
                var legs = await WithActions(sAccount, order!.Legs);
                var w = new QuantWorkingOrder
                {
                    Id = id.ToString(),
                    Account = sAccount,
                    Underlying = legs[0].Underlying,
                    SpreadName = QuantOrderMath.SpreadName(legs),
                    Quantity = QuantOrderMath.SpreadQuantity(legs),
                    LimitPrice = order.LimitPrice,
                    PriceEffect = order.PriceEffect,
                    TimeInForce = order.TimeInForce,
                    Source = "QUANT",
                    Placed = DateTime.UtcNow,
                    Legs = legs,
                };
                try
                {
                    JToken j = await TastyClient.SendAsync(TestNet, HttpMethod.Post,
                        "/accounts/" + Uri.EscapeDataString(sAccount) + "/orders", Body(legs, w.LimitPrice, w.PriceEffect, w.TimeInForce));
                    ApplyBroker(w, OrderOf(j));
                }
                catch (TastyApiException ex)
                {
                    BMSCommon.Common.Log("Quant Place rejected: " + ex.Message);
                    w.Status = "Rejected";
                    w.Working = false;
                    w.Message = ex.BrokerMessage;
                    WorkingOrderStore.Insert(sUserId, w, "PLACE");
                    throw new OrderException("TastyTrade refused the order: " + ex.BrokerMessage);
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
                {
                    // No answer: the order may or may not be live. Burn the id (no blind resend); the next sync adopts
                    // it from the broker if it went through.
                    BMSCommon.Common.Log("Quant Place: no answer from TastyTrade: " + ex.Message);
                    w.Status = "Unknown";
                    w.Working = false;
                    w.Message = "No answer from TastyTrade. Check the Orders tab before sending it again.";
                    WorkingOrderStore.Insert(sUserId, w, "PLACE");
                    throw new OrderException(w.Message);
                }
                WorkingOrderStore.Insert(sUserId, w, "PLACE");
                BMSCommon.Common.Log("Quant Place: user " + sUserId + " trade " + w.Id + " broker order " + w.BrokerOrderId + " " + w.Status);
                return w;
            }
            finally
            {
                Gate.Release();
            }
        }

        // Cancel-replace at a new limit price (same legs, same debit / credit). The trade keeps its id.
        // sAction: REPLACE (the user) or AUTO (auto-work); a manual replace turns auto-work off.
        public static async Task<QuantWorkingOrder> Replace(string sUserId, string sId, decimal dNewPrice, string sAction = "REPLACE")
        {
            dNewPrice = Math.Round(dNewPrice, 2);
            if (dNewPrice <= 0 || dNewPrice > 100000) throw new OrderException("The new price must be above zero.");
            await Gate.WaitAsync();
            try
            {
                QuantWorkingOrder w = Owned(sUserId, sId);
                // An auto-work step must not land after the user took over (or stopped it) in the meantime.
                if (sAction == "AUTO" && (w.AutoWork == null || !w.AutoWork.Active)) throw new AutoWorkStoppedException();
                if (dNewPrice == w.LimitPrice) throw new OrderException("That's already the order's price.");
                try
                {
                    JToken j = await TastyClient.SendAsync(TestNet, HttpMethod.Put, OrderPath(w), Body(w.Legs, dNewPrice, w.PriceEffect, w.TimeInForce));
                    ApplyBroker(w, OrderOf(j));
                }
                catch (TastyApiException ex)
                {
                    BMSCommon.Common.Log("Quant Replace failed: " + ex.Message);
                    WorkingOrderStore.LogError(Guid.Parse(w.Id), w.BrokerOrderId, dNewPrice, ex.BrokerMessage);
                    throw new OrderException("TastyTrade refused the replacement: " + ex.BrokerMessage);
                }
                w.LimitPrice = dNewPrice;
                w.ReplaceCount++;
                w.Message = "";
                WorkingOrderStore.Update(w, sAction);
                // A price the user set by hand (Replace, slider, Give / Take) takes over from auto-work.
                if (sAction == "REPLACE") EndAutoWork(w, "Stopped: you set the price to " + dNewPrice.ToString("0.00", CultureInfo.InvariantCulture));
                return w;
            }
            finally
            {
                Gate.Release();
            }
        }

        public static async Task<QuantWorkingOrder> Cancel(string sUserId, string sId)
        {
            await Gate.WaitAsync();
            try
            {
                QuantWorkingOrder w = Owned(sUserId, sId);
                try
                {
                    JToken j = await TastyClient.SendAsync(TestNet, HttpMethod.Delete, OrderPath(w), null);
                    JToken o = OrderOf(j);
                    if (o.Value<string>("status") != null) ApplyBroker(w, o);
                    else { w.Status = "Cancel Requested"; }
                }
                catch (TastyApiException ex)
                {
                    BMSCommon.Common.Log("Quant Cancel failed: " + ex.Message);
                    WorkingOrderStore.LogError(Guid.Parse(w.Id), w.BrokerOrderId, null, ex.BrokerMessage);
                    throw new OrderException("TastyTrade refused the cancel: " + ex.BrokerMessage);
                }
                WorkingOrderStore.Update(w, "CANCEL");
                EndAutoWork(w, "Cancelled");
                return w;
            }
            finally
            {
                Gate.Release();
            }
        }

        // The user's trades (working, or changed in the last day), each brought up to date from the broker.
        // Option orders working at the broker that Quant doesn't know yet (e.g. sent from TastyTrade's own app) are
        // adopted as Source = BROKER, so they can be worked here too.
        public static async Task<List<QuantWorkingOrder>> Sync(string sUserId)
        {
            await Gate.WaitAsync();
            try
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string sAccount in await PositionService.Accounts(TestNet))
                {
                    JToken j = await TastyClient.GetAsync(TestNet, "/accounts/" + Uri.EscapeDataString(sAccount) + "/orders/live");
                    foreach (JToken o in (j["data"]?["items"] as JArray) ?? new JArray())
                    {
                        string sBrokerId = o.Value<string>("id") ?? "";
                        if (sBrokerId == "") continue;
                        seen.Add(sAccount + "|" + sBrokerId);
                        var hit = WorkingOrderStore.FindByBroker(sAccount, sBrokerId);
                        if (hit.HasValue)
                        {
                            if (hit.Value.UserId == sUserId) Refresh(hit.Value.Order, o);
                            continue;
                        }
                        string sStatus = o.Value<string>("status") ?? "";
                        if (Done.Contains(sStatus)) continue;   // finished orders nobody here sent: leave them
                        QuantWorkingOrder? adopted = FromBroker(sAccount, o);
                        if (adopted != null) WorkingOrderStore.Insert(sUserId, adopted, "ADOPT");
                    }
                }

                // Still marked working here but not in today's list (e.g. a GTC order from an earlier day): ask for it.
                foreach (var w in WorkingOrderStore.Recent(sUserId, DateTime.UtcNow.AddDays(-1)).Where(x => x.Working && x.BrokerOrderId != ""))
                {
                    if (seen.Contains(w.Account + "|" + w.BrokerOrderId)) continue;
                    try
                    {
                        JToken j = await TastyClient.GetAsync(TestNet, OrderPath(w));
                        Refresh(w, OrderOf(j));
                    }
                    catch (TastyApiException ex)
                    {
                        BMSCommon.Common.Log("Quant Sync order " + w.BrokerOrderId + ": " + ex.Message);
                    }
                }
                return WorkingOrderStore.Recent(sUserId, DateTime.UtcNow.AddDays(-1));
            }
            finally
            {
                Gate.Release();
            }
        }

        // ---------------- helpers ----------------

        private static void Refresh(QuantWorkingOrder w, JToken o)
        {
            string sBefore = w.Status + "|" + w.FilledQuantity + "|" + w.Message;
            ApplyBroker(w, o);
            if (sBefore != w.Status + "|" + w.FilledQuantity + "|" + w.Message) WorkingOrderStore.Update(w, "STATUS");
            if (!w.Working) EndAutoWork(w, w.Status == "Filled" ? "Filled at " + w.LimitPrice.ToString("0.00", CultureInfo.InvariantCulture) : w.Status);
        }

        // ---------------- auto-work ----------------

        // Turns auto-work on for a working trade (or changes its settings).
        public static async Task<QuantWorkingOrder> StartAutoWork(string sUserId, string sId, QuantAutoWork? req)
        {
            if (req == null) throw new OrderException("No auto-work settings.");
            if (req.StepPercent < 0.1m || req.StepPercent > 10m) throw new OrderException("The step must be 0.1% to 10%.");
            if (req.IntervalSeconds < 10 || req.IntervalSeconds > 3600) throw new OrderException("The interval must be 10 to 3600 seconds.");
            await Gate.WaitAsync();
            try
            {
                QuantWorkingOrder w = Owned(sUserId, sId);
                decimal dCap = Math.Round(req.Cap, 2);
                bool fDebit = w.PriceEffect == QuantOrder.Debit;
                if (dCap <= 0) throw new OrderException("Enter a cap above zero.");
                if (fDebit ? dCap <= w.LimitPrice : dCap >= w.LimitPrice)
                    throw new OrderException("The cap must be " + (fDebit ? "above" : "below") + " the order's price (" + w.LimitPrice.ToString("0.00", CultureInfo.InvariantCulture)
                        + "): it's the " + (fDebit ? "most you'll pay" : "least you'll take") + ".");
                // How far auto-work may move from today's price: the user's Order setting (Home tab gear), unless this
                // request explicitly asks for more for this one order (the dialog shows that in red).
                QuantUserSettings us = UserSettingsStore.Get(sUserId);
                decimal dMax = req.MaxMovePercent > 0 ? Math.Round(req.MaxMovePercent, 1) : us.OrderMaxCapPercent;
                if (dMax < 1m || dMax > 500m) throw new OrderException("The max move must be 1% to 500%.");
                bool fOverride = dMax > us.OrderMaxCapPercent;
                decimal dLimit = QuantUserSettings.CapLimit(w.LimitPrice, fDebit, dMax);
                if (fDebit ? dCap > dLimit : dCap < dLimit)
                    throw new OrderException("That cap is past the " + dMax.ToString("0.#", CultureInfo.InvariantCulture) + "% max move ("
                        + (fDebit ? "up to " : "down to ") + dLimit.ToString("0.00", CultureInfo.InvariantCulture) + "). Raise the max move to go further.");
                w.AutoWork = new QuantAutoWork
                {
                    Algo = QuantAutoWork.Step,
                    Active = true,
                    StepPercent = Math.Round(req.StepPercent, 2),
                    IntervalSeconds = req.IntervalSeconds,
                    Cap = dCap,
                    MaxSteps = Math.Max(1, Math.Min(200, req.MaxSteps)),
                    MaxMovePercent = dMax,
                    Started = DateTime.UtcNow,
                };
                NextNotLiveCheck.TryRemove(w.Id, out _);   // check it on the worker's next pass
                WorkingOrderStore.SaveAutoWork(w, "AUTO_ON", "Step " + w.AutoWork.StepPercent + "% every " + w.AutoWork.IntervalSeconds + "s, cap " + dCap.ToString("0.00", CultureInfo.InvariantCulture)
                    + ", max move " + dMax.ToString("0.#", CultureInfo.InvariantCulture) + "%"
                    + (fOverride ? " (over the user's " + us.OrderMaxCapPercent.ToString("0.#", CultureInfo.InvariantCulture) + "% default)" : ""));
                return w;
            }
            finally
            {
                Gate.Release();
            }
        }

        public static async Task<QuantWorkingOrder> StopAutoWork(string sUserId, string sId)
        {
            await Gate.WaitAsync();
            try
            {
                QuantWorkingOrder? w = WorkingOrderStore.Get(sUserId, sId);
                if (w == null) throw new OrderException("Order not found.");
                EndAutoWork(w, "Stopped by you");
                return w;
            }
            finally
            {
                Gate.Release();
            }
        }

        private static void EndAutoWork(QuantWorkingOrder w, string sReason)
        {
            if (w.AutoWork == null || !w.AutoWork.Active) return;
            w.AutoWork.Active = false;
            w.AutoWork.StopReason = sReason;
            WorkingOrderStore.SaveAutoWork(w, "AUTO_OFF", sReason);
            BMSCommon.Common.Log("Quant auto-work off for trade " + w.Id + ": " + sReason);
        }

        // While an order isn't Live (market closed, still routing) it's only checked this often.
        private static readonly TimeSpan NotLiveCheckEvery = TimeSpan.FromSeconds(60);
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> NextNotLiveCheck =
            new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        // One pass of the auto-work worker (QuantAutoWorker, every few seconds). Only a Live order (at the exchange,
        // market open) is stepped:
        //   - Not Live yet: checked at the broker once a minute, never stepped.
        //   - The first time it's seen Live (LiveSince): the pause starts there, so the first step comes one full pause
        //     after the order goes live, not in the opening seconds. If it stops being Live, that starts over.
        //   - Live: each pause, checked at the broker, then StepPercent (at least one tick) toward the cap.
        // Stops at the cap, at MaxSteps, after 3 errors in a row, or when the order is done.
        public static async Task AutoWorkTick()
        {
            foreach (var (w0, sUserId) in WorkingOrderStore.AutoWorking())
            {
                QuantAutoWork? a = w0.AutoWork;
                if (a == null || !a.Active) continue;
                DateTime now = DateTime.UtcNow;
                if (a.LiveSince.HasValue)
                {
                    if (now < (a.LastStep ?? a.LiveSince.Value).AddSeconds(a.IntervalSeconds)) continue;
                }
                else if (NextNotLiveCheck.TryGetValue(w0.Id, out DateTime next) && now < next)
                {
                    continue;
                }

                QuantWorkingOrder w = w0;
                await Gate.WaitAsync();
                try
                {
                    if (!QuantSettings.LivePositionUsers.Contains(sUserId)) { EndAutoWork(w, "Your login can no longer trade"); continue; }
                    JToken j = await TastyClient.GetAsync(TestNet, OrderPath(w));
                    Refresh(w, OrderOf(j));
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("Quant auto-work check " + w.Id + ": " + ex.Message);
                    NextNotLiveCheck[w.Id] = DateTime.UtcNow + NotLiveCheckEvery;   // don't hammer a failing call
                    continue;
                }
                finally
                {
                    Gate.Release();
                }
                if (!w.Working || !w.AutoWork!.Active) { NextNotLiveCheck.TryRemove(w.Id, out _); continue; }

                if (w.Status != "Live")
                {
                    NextNotLiveCheck[w.Id] = DateTime.UtcNow + NotLiveCheckEvery;
                    if (a.LiveSince.HasValue)
                    {
                        a.LiveSince = null;   // left the exchange (e.g. a GTC order overnight): the pause restarts when it's back
                        WorkingOrderStore.SaveAutoWork(w, "", "");
                    }
                    continue;
                }
                NextNotLiveCheck.TryRemove(w.Id, out _);
                if (!a.LiveSince.HasValue)
                {
                    // Just went Live: start the pause now; the first step comes one pause later.
                    a.LiveSince = DateTime.UtcNow;
                    a.LastStep = a.LiveSince;
                    WorkingOrderStore.SaveAutoWork(w, "AUTO_LIVE", "Order is live; first step in " + a.IntervalSeconds + "s");
                    continue;
                }

                decimal dNext = NextStep(w, a);
                if (dNext == w.LimitPrice)
                {
                    EndAutoWork(w, "Reached your cap " + a.Cap.ToString("0.00", CultureInfo.InvariantCulture) + " (still working there)");
                    continue;
                }
                try
                {
                    QuantWorkingOrder r = await Replace(sUserId, w.Id, dNext, "AUTO");
                    await Gate.WaitAsync();
                    try
                    {
                        // Saved only if it's still on (the user may have stopped it or set a price meanwhile).
                        QuantWorkingOrder? cur = WorkingOrderStore.Get(sUserId, w.Id);
                        if (cur == null || cur.AutoWork == null || !cur.AutoWork.Active) continue;
                        a.Steps++;
                        a.Errors = 0;
                        a.LastStep = DateTime.UtcNow;
                        r.AutoWork = a;
                        WorkingOrderStore.SaveAutoWork(r, "", "");
                        if (a.Steps >= a.MaxSteps) EndAutoWork(r, "Made " + a.MaxSteps + " steps");
                    }
                    finally
                    {
                        Gate.Release();
                    }
                }
                catch (AutoWorkStoppedException)
                {
                    // stopped by the user between the check and the step: nothing to do
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("Quant auto-work step " + w.Id + ": " + ex.Message);
                    await Gate.WaitAsync();
                    try
                    {
                        QuantWorkingOrder? cur = WorkingOrderStore.Get(sUserId, w.Id);
                        if (cur == null || cur.AutoWork == null || !cur.AutoWork.Active) continue;   // stopped meanwhile
                        a.Errors++;
                        a.LastStep = DateTime.UtcNow;   // back off a full pause
                        cur.AutoWork = a;
                        if (a.Errors >= 3) EndAutoWork(cur, "3 errors in a row: " + ex.Message);
                        else WorkingOrderStore.SaveAutoWork(cur, "", "");
                    }
                    finally
                    {
                        Gate.Release();
                    }
                }
            }
        }

        // The next auto-work price: StepPercent further toward the cap, rounded to the tick, at least one tick, never
        // past the cap. Returns the current price when it's already at the cap.
        private static decimal NextStep(QuantWorkingOrder w, QuantAutoWork a)
        {
            bool fUp = w.PriceEffect == QuantOrder.Debit;
            decimal p = w.LimitPrice;
            decimal t = w.Legs.Count == 1 && p >= 3m ? 0.05m : 0.01m;
            decimal next = Math.Round(p * (1 + (fUp ? 1 : -1) * a.StepPercent / 100m) / t, MidpointRounding.AwayFromZero) * t;
            if (fUp && next <= p) next = p + t;
            if (!fUp && next >= p) next = p - t;
            // The cap rounded to the tick on the safe side (never pay above it / take below it).
            decimal cap = fUp ? Math.Floor(a.Cap / t) * t : Math.Ceiling(a.Cap / t) * t;
            if (fUp && next > cap) next = Math.Max(p, cap);
            if (!fUp && next < cap) next = Math.Min(p, cap);
            if (next <= 0) next = p;
            return Math.Round(next, 2);
        }

        // Status, fills, reject reason and (after a replace) the new broker id, from a TastyTrade order.
        private static void ApplyBroker(QuantWorkingOrder w, JToken o)
        {
            string? sId = o.Value<string>("id");
            if (!string.IsNullOrEmpty(sId)) w.BrokerOrderId = sId;
            w.Status = o.Value<string>("status") ?? w.Status;
            w.Working = !Done.Contains(w.Status);
            string? sReject = o.Value<string>("reject-reason");
            if (!string.IsNullOrEmpty(sReject)) w.Message = sReject;
            var legs = (o["legs"] as JArray) ?? new JArray();
            if (legs.Count > 0 && w.Legs.Count > 0)
            {
                JToken l0 = legs[0];
                decimal q = Dec(l0.Value<string>("quantity")) ?? 0, rem = Dec(l0.Value<string>("remaining-quantity")) ?? q;
                int nRatio = Math.Max(1, w.Legs[0].Quantity / Math.Max(1, w.Quantity));
                w.FilledQuantity = (int)((q - rem) / nRatio);
            }
        }

        // An option order found at the broker -> a trade (null if it isn't 1-4 option legs on one underlying).
        internal static QuantWorkingOrder? FromBroker(string sAccount, JToken o)
        {
            var legs = new List<QuantOrderLeg>();
            string sUnderlying = (o.Value<string>("underlying-symbol") ?? "").ToUpperInvariant();
            foreach (JToken l in (o["legs"] as JArray) ?? new JArray())
            {
                string sType = l.Value<string>("instrument-type") ?? "";
                if (sType != "Equity Option" && sType != "Index Option") return null;
                var occ = PositionService.ParseOcc(l.Value<string>("symbol") ?? "");
                if (occ == null) return null;
                var (sRoot, dtExp, fCall, dStrike) = occ.Value;
                string sAction = l.Value<string>("action") ?? "";
                legs.Add(new QuantOrderLeg
                {
                    Side = sAction.StartsWith("Buy", StringComparison.OrdinalIgnoreCase) ? QuantOrderLeg.Buy : QuantOrderLeg.Sell,
                    Quantity = (int)(Dec(l.Value<string>("quantity")) ?? 0),
                    Underlying = sUnderlying,
                    Root = sRoot,
                    Expiration = dtExp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    DaysToExpiration = Math.Max(0, (int)(dtExp - AnalysisStore.TodayInNewYork()).TotalDays),
                    Strike = dStrike,
                    OptionType = fCall ? QuantOrderLeg.Call : QuantOrderLeg.Put,
                    Symbol = l.Value<string>("symbol") ?? "",
                    StreamerSymbol = PositionService.StreamerSymbol(sRoot, dtExp, fCall, dStrike),
                    Action = sAction,
                });
            }
            if (legs.Count < 1 || legs.Count > 4 || sUnderlying == "" || legs.Any(l => l.Quantity < 1)) return null;
            var w = new QuantWorkingOrder
            {
                Id = Guid.NewGuid().ToString(),
                Account = sAccount,
                Underlying = sUnderlying,
                SpreadName = QuantOrderMath.SpreadName(legs),
                Quantity = QuantOrderMath.SpreadQuantity(legs),
                LimitPrice = Math.Abs(Dec(o.Value<string>("price")) ?? 0),
                PriceEffect = string.Equals(o.Value<string>("price-effect"), "Credit", StringComparison.OrdinalIgnoreCase) ? QuantOrder.Credit : QuantOrder.Debit,
                TimeInForce = (o.Value<string>("time-in-force") ?? "Day").ToUpperInvariant(),
                Source = "BROKER",
                Placed = DateTime.TryParse(o.Value<string>("received-at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime dt) ? dt : DateTime.UtcNow,
                Legs = legs,
            };
            ApplyBroker(w, o);
            return w;
        }

        // Each leg's action: closing when the account holds the other side of that option, otherwise opening.
        // The account's positions on an underlying: OCC symbol -> signed quantity (short = negative).
        // OCC symbol -> signed quantity held (short negative). An empty underlying means every position in the account.
        internal static async Task<Dictionary<string, decimal>> Held(string sAccount, string sUnderlying)
        {
            JToken j = await TastyClient.GetAsync(TestNet, "/accounts/" + Uri.EscapeDataString(sAccount) + "/positions"
                + (string.IsNullOrEmpty(sUnderlying) ? "" : "?underlying-symbol[]=" + Uri.EscapeDataString(sUnderlying)));
            var held = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (JToken p in (j["data"]?["items"] as JArray) ?? new JArray())
            {
                string sSym = p.Value<string>("symbol") ?? "";
                decimal q = Dec(p.Value<string>("quantity")) ?? 0;
                if (p.Value<string>("quantity-direction") == "Short") q = -Math.Abs(q);
                held[sSym] = (held.TryGetValue(sSym, out decimal x) ? x : 0) + q;
            }
            return held;
        }

        private static async Task<List<QuantOrderLeg>> WithActions(string sAccount, List<QuantOrderLeg> legsIn)
        {
            var legs = legsIn.Select(l => l.Clone()).ToList();
            var held = await Held(sAccount, legs[0].Underlying);
            foreach (var l in legs)
            {
                held.TryGetValue(l.Symbol, out decimal h);
                bool fBuy = l.Side == QuantOrderLeg.Buy;
                bool fClosing = fBuy ? h < 0 : h > 0;
                if (fClosing && Math.Abs(h) < l.Quantity)
                    throw new OrderException("The account holds " + Math.Abs(h) + " of " + l.Symbol.Trim() + " but this leg " + (fBuy ? "buys" : "sells")
                        + " " + l.Quantity + ": close " + Math.Abs(h) + " first, then open the rest in another order.");
                l.Action = (fBuy ? "Buy" : "Sell") + (fClosing ? " to Close" : " to Open");
            }
            return legs;
        }

        private static JObject Body(List<QuantOrderLeg> legs, decimal dPrice, string sEffect, string sTif)
        {
            var jLegs = new JArray();
            foreach (var l in legs)
            {
                jLegs.Add(new JObject
                {
                    ["instrument-type"] = "Equity Option",
                    ["symbol"] = l.Symbol,
                    ["quantity"] = l.Quantity,
                    ["action"] = l.Action,
                });
            }
            return new JObject
            {
                ["time-in-force"] = string.Equals(sTif, "GTC", StringComparison.OrdinalIgnoreCase) ? "GTC" : "Day",
                ["order-type"] = "Limit",
                ["price"] = dPrice.ToString("0.00##", CultureInfo.InvariantCulture),
                ["price-effect"] = sEffect == QuantOrder.Credit ? "Credit" : "Debit",
                ["legs"] = jLegs,
            };
        }

        private static void Validate(QuantOrder? o)
        {
            if (o == null || o.Legs == null || o.Legs.Count == 0) throw new OrderException("Add at least one leg.");
            if (o.Legs.Count > 4) throw new OrderException("An order can have up to 4 legs.");
            string sUnderlying = o.Legs[0].Underlying ?? "";
            foreach (var l in o.Legs)
            {
                if (l.Underlying != sUnderlying) throw new OrderException("All legs must be on " + sUnderlying + ".");
                if (l.Side != QuantOrderLeg.Buy && l.Side != QuantOrderLeg.Sell) throw new OrderException("Each leg must be BUY or SELL.");
                if (l.Quantity < 1 || l.Quantity > 9999) throw new OrderException("Leg quantities must be 1 to 9999.");
                if (!SymbolPattern.IsMatch(l.Symbol ?? "")) throw new OrderException("Invalid option symbol.");
            }
            if (o.Legs.Select(l => l.Symbol).Distinct().Count() != o.Legs.Count) throw new OrderException("The same option is in two legs.");
            o.LimitPrice = Math.Round(o.LimitPrice, 2);
            if (o.LimitPrice <= 0 || o.LimitPrice > 100000) throw new OrderException("Enter a limit price above zero.");
            if (o.PriceEffect != QuantOrder.Debit && o.PriceEffect != QuantOrder.Credit) throw new OrderException("Invalid debit / credit.");
            o.Underlying = sUnderlying;
        }

        // The account orders are sent from (bms.conf quant_trade_account, else the first open one).
        internal static async Task<string> TradeAccount()
        {
            var accounts = await PositionService.Accounts(TestNet);
            string s = QuantSettings.TradeAccount;
            if (s != "")
            {
                if (!accounts.Contains(s)) throw new OrderException("Trading account " + s + " (bms.conf quant_trade_account) isn't open on this login.");
                return s;
            }
            if (accounts.Count == 0) throw new OrderException("No open TastyTrade account.");
            return accounts[0];
        }

        private static QuantWorkingOrder Owned(string sUserId, string sId)
        {
            QuantWorkingOrder? w = WorkingOrderStore.Get(sUserId, sId);
            if (w == null) throw new OrderException("Order not found.");
            if (!w.Working || w.BrokerOrderId == "") throw new OrderException("This order is " + (w.Status == "" ? "not working" : w.Status.ToLowerInvariant()) + ": it can't be changed.");
            return w;
        }

        // The price a trade actually filled at, per spread unit, signed like a mid (+ debit paid, - credit received),
        // from the broker's leg fills (price improvement included). Falls back to the limit when the fills don't
        // cover the filled quantity (e.g. part filled before a replace, on the old broker order).
        internal static async Task<decimal?> FillPrice(QuantWorkingOrder w)
        {
            if (w.FilledQuantity <= 0 || w.BrokerOrderId == "") return null;
            decimal dLimit = w.PriceEffect == QuantOrder.Credit ? -w.LimitPrice : w.LimitPrice;
            JToken o;
            await Gate.WaitAsync();
            try
            {
                o = OrderOf(await TastyClient.GetAsync(TestNet, OrderPath(w)));
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("Quant fill price " + w.Id + ": " + ex.Message);
                return dLimit;
            }
            finally
            {
                Gate.Release();
            }
            decimal dTotal = 0;
            var filledByLeg = new List<decimal>();
            foreach (JToken l in (o["legs"] as JArray) ?? new JArray())
            {
                bool fBuy = (l.Value<string>("action") ?? "").StartsWith("Buy", StringComparison.OrdinalIgnoreCase);
                decimal nLeg = 0;
                foreach (JToken f in (l["fills"] as JArray) ?? new JArray())
                {
                    decimal q = Dec(f.Value<string>("quantity")) ?? 0, p = Dec(f.Value<string>("fill-price")) ?? 0;
                    dTotal += (fBuy ? 1 : -1) * p * q;
                    nLeg += q;
                }
                filledByLeg.Add(nLeg);
            }
            // Every leg's fills must add up to its share of the filled units.
            if (filledByLeg.Count != w.Legs.Count || filledByLeg.Count == 0) return dLimit;
            int nUnits = Math.Max(1, w.Quantity);
            for (int i = 0; i < w.Legs.Count; i++)
                if (filledByLeg[i] != w.Legs[i].Quantity / (decimal)nUnits * w.FilledQuantity) return dLimit;
            return Math.Round(dTotal / w.FilledQuantity, 4);
        }

        private static string OrderPath(QuantWorkingOrder w) =>
            "/accounts/" + Uri.EscapeDataString(w.Account) + "/orders/" + Uri.EscapeDataString(w.BrokerOrderId);

        // POST returns data.order; PUT / DELETE / GET return the order as data.
        private static JToken OrderOf(JToken j)
        {
            JToken d = j["data"] ?? j;
            return d["order"] ?? d;
        }

        private static decimal? Signed(JToken t, string sKey)
        {
            decimal? d = Dec(t.Value<string>(sKey));
            if (!d.HasValue) return null;
            return string.Equals(t.Value<string>(sKey + "-effect"), "Debit", StringComparison.OrdinalIgnoreCase) ? -Math.Abs(d.Value) : Math.Abs(d.Value);
        }

        private static decimal? Dec(string? s) =>
            decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out decimal d) ? d : null;
    }

    public class OrderException : Exception
    {
        public OrderException(string sMessage) : base(sMessage) { }
    }

    // An auto-work step found auto-work already off (the user stopped it or set a price by hand).
    public class AutoWorkStoppedException : Exception
    {
        public AutoWorkStoppedException() : base("Auto-work was stopped.") { }
    }
}
