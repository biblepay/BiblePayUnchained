using Newtonsoft.Json.Linq;
using System.Net.WebSockets;
using System.Text;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // One-shot DXLink (dxFeed WebSocket) reader: connect, subscribe, collect events for a few seconds, disconnect.
    // TastyTrade serves chart history (Candle) and streaming quotes/greeks only through DXLink, not REST.
    // Good enough to prove the data is there; a long-lived streamer comes later for the live UI.
    public static class DxLinkClient
    {
        private const int FeedChannel = 3;
        private const int SubscribeBatch = 100;   // subscriptions per FEED_SUBSCRIPTION message

        // Fields we ask for per event type (COMPACT format returns values in this order).
        public static readonly Dictionary<string, string[]> DefaultFields = new()
        {
            ["Candle"] = new[] { "eventType", "eventSymbol", "time", "open", "high", "low", "close", "volume", "eventFlags" },
            ["Quote"] = new[] { "eventType", "eventSymbol", "bidPrice", "askPrice", "bidSize", "askSize" },
            ["Trade"] = new[] { "eventType", "eventSymbol", "price", "dayVolume", "size" },
            ["Summary"] = new[] { "eventType", "eventSymbol", "openInterest", "dayOpenPrice", "dayHighPrice", "dayLowPrice", "prevDayClosePrice" },
            ["Greeks"] = new[] { "eventType", "eventSymbol", "volatility", "delta", "gamma", "theta", "rho", "vega" },
        };

        public class Subscription
        {
            public string Type { get; set; } = "";
            public string Symbol { get; set; } = "";
            public long? FromTime { get; set; }   // Candle only: Unix epoch milliseconds
        }

        public class SnapshotResult
        {
            public string Level { get; set; } = "";
            public List<Dictionary<string, object?>> Events { get; set; } = new();
            public List<string> Errors { get; set; } = new();
            public List<string> Protocol { get; set; } = new();   // message types seen, for debugging the handshake
        }

        // Candle symbol syntax: AAPL{=1d}, AAPL{=1h}, AAPL{=5m}, AAPL{=1w}.
        public static string CandleSymbol(string sSymbol, string sPeriod) => sSymbol + "{=" + sPeriod + "}";

        // Collects events until nIdleMs passes with no new data (after the first data arrives), fComplete says it has
        // everything (checked after each batch of data; for feeds that never go quiet, e.g. option Greeks after hours
        // following the underlying), or nMaxMs in total.
        public static async Task<SnapshotResult> Snapshot(bool fTestNet, List<Subscription> subs, int nIdleMs = 1500, int nMaxMs = 15000,
            Func<List<Dictionary<string, object?>>, bool>? fComplete = null)
        {
            var result = new SnapshotResult();
            var (sToken, sUrl, sLevel) = await TastyClient.GetQuoteToken(fTestNet);
            result.Level = sLevel;

            var fields = DefaultFields
                .Where(kv => subs.Any(s => s.Type == kv.Key))
                .ToDictionary(kv => kv.Key, kv => kv.Value);

            using var ws = new ClientWebSocket();
            using var ctsTotal = new CancellationTokenSource(nMaxMs);
            await ws.ConnectAsync(new Uri(sUrl), ctsTotal.Token);

            await Send(ws, new JObject { ["type"] = "SETUP", ["channel"] = 0, ["version"] = "0.1-DXF-JS/0.3.0", ["keepaliveTimeout"] = 60, ["acceptKeepaliveTimeout"] = 60 }, ctsTotal.Token);
            await Send(ws, new JObject { ["type"] = "AUTH", ["channel"] = 0, ["token"] = sToken }, ctsTotal.Token);

            bool fSubscribed = false;
            DateTime dtLastData = DateTime.MinValue;
            // Cancelling a ClientWebSocket receive aborts the socket, so keep one receive pending and poll it instead.
            Task<JObject?>? pending = null;

            while (ws.State == WebSocketState.Open && !ctsTotal.IsCancellationRequested)
            {
                if (dtLastData != DateTime.MinValue && (DateTime.UtcNow - dtLastData).TotalMilliseconds > nIdleMs)
                {
                    break;
                }

                pending ??= Receive(ws, ctsTotal.Token);
                if (await Task.WhenAny(pending, Task.Delay(500)) != pending)
                {
                    continue;   // nothing yet; go round so the idle check runs
                }

                JObject? msg;
                try
                {
                    msg = await pending;
                }
                catch (Exception ex) when (ex is OperationCanceledException || ex is WebSocketException)
                {
                    result.Errors.Add("Socket: " + ex.Message);
                    break;
                }
                pending = null;
                if (msg == null) break;

                string sType = msg.Value<string>("type") ?? "";
                result.Protocol.Add(sType + (sType == "AUTH_STATE" ? ":" + msg.Value<string>("state") : ""));

                switch (sType)
                {
                    case "AUTH_STATE":
                        if (msg.Value<string>("state") == "AUTHORIZED")
                        {
                            await Send(ws, new JObject { ["type"] = "CHANNEL_REQUEST", ["channel"] = FeedChannel, ["service"] = "FEED", ["parameters"] = new JObject { ["contract"] = "AUTO" } }, ctsTotal.Token);
                        }
                        break;

                    case "CHANNEL_OPENED":
                        var accept = new JObject();
                        foreach (var kv in fields) accept[kv.Key] = new JArray(kv.Value);
                        await Send(ws, new JObject { ["type"] = "FEED_SETUP", ["channel"] = FeedChannel, ["acceptAggregationPeriod"] = 0.1, ["acceptDataFormat"] = "COMPACT", ["acceptEventFields"] = accept }, ctsTotal.Token);
                        break;

                    case "FEED_CONFIG":
                        // The server may trim the field list; use what it says it will send.
                        if (msg["eventFields"] is JObject ef)
                        {
                            foreach (var p in ef.Properties())
                            {
                                fields[p.Name] = p.Value.Values<string>().Select(v => v ?? "").ToArray();
                            }
                        }
                        if (!fSubscribed)
                        {
                            fSubscribed = true;
                            // In messages of SubscribeBatch: one huge FEED_SUBSCRIPTION (thousands of option symbols)
                            // gets no data back at all.
                            for (int i = 0; i < subs.Count; i += SubscribeBatch)
                            {
                                var add = new JArray();
                                foreach (var s in subs.Skip(i).Take(SubscribeBatch))
                                {
                                    var item = new JObject { ["type"] = s.Type, ["symbol"] = s.Symbol };
                                    if (s.FromTime.HasValue) item["fromTime"] = s.FromTime.Value;
                                    add.Add(item);
                                }
                                var sub = new JObject { ["type"] = "FEED_SUBSCRIPTION", ["channel"] = FeedChannel, ["add"] = add };
                                if (i == 0) sub["reset"] = true;
                                await Send(ws, sub, ctsTotal.Token);
                            }
                        }
                        break;

                    case "FEED_DATA":
                        ParseCompact(msg["data"] as JArray, fields, result.Events);
                        dtLastData = DateTime.UtcNow;
                        if (fComplete != null && fComplete(result.Events)) goto done;
                        break;

                    case "KEEPALIVE":
                        await Send(ws, new JObject { ["type"] = "KEEPALIVE", ["channel"] = 0 }, ctsTotal.Token);
                        break;

                    case "ERROR":
                        result.Errors.Add(msg.ToString(Newtonsoft.Json.Formatting.None));
                        break;
                }
            }

            done:
            // dxFeed marks the start of candle history with a row at fromTime whose prices are all NaN, and flags
            // candles to delete with REMOVE_EVENT (eventFlags bit 0x02). Neither is a real bar, so drop them.
            result.Events.RemoveAll(e =>
                (e.GetValueOrDefault("eventType") as string) == "Candle" &&
                (e.GetValueOrDefault("close") == null || (Convert.ToInt64(e.GetValueOrDefault("eventFlags") ?? 0L) & 0x02) != 0));

            if (dtLastData == DateTime.MinValue)
            {
                result.Errors.Add("No FEED_DATA received within " + nMaxMs + " ms.");
            }

            // Closing is best effort; Abort also ends any receive still pending.
            try
            {
                if (ws.State == WebSocketState.Open)
                    await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
            }
            catch { /* closing is best effort */ }
            ws.Abort();
            if (pending != null)
            {
                try { await pending; } catch { /* ended by the abort: nothing to report */ }
            }

            return result;
        }

        // COMPACT data: ["Quote", [v1, v2, ..., v1, v2, ...], "Trade", [...]] with values in the FEED_CONFIG field order.
        // (internal: MarketDataHub uses the same protocol helpers.)
        internal static void ParseCompact(JArray? data, Dictionary<string, string[]> fields, List<Dictionary<string, object?>> into)
        {
            if (data == null) return;
            for (int i = 0; i + 1 < data.Count; i += 2)
            {
                string sType = data[i].Value<string>() ?? "";
                if (data[i + 1] is not JArray values || !fields.TryGetValue(sType, out var names) || names.Length == 0) continue;
                for (int r = 0; r + names.Length <= values.Count; r += names.Length)
                {
                    var row = new Dictionary<string, object?>();
                    for (int f = 0; f < names.Length; f++)
                    {
                        JToken v = values[r + f];
                        // dxFeed sends "NaN" (a string) for missing numbers.
                        row[names[f]] = v.Type == JTokenType.String && (string?)v == "NaN" ? null : v.ToObject<object>();
                    }
                    into.Add(row);
                }
            }
        }

        internal static Task Send(ClientWebSocket ws, JObject msg, CancellationToken ct) =>
            ws.SendAsync(Encoding.UTF8.GetBytes(msg.ToString(Newtonsoft.Json.Formatting.None)), WebSocketMessageType.Text, true, ct);

        internal static async Task<JObject?> Receive(ClientWebSocket ws, CancellationToken ct)
        {
            var buffer = new byte[64 * 1024];
            using var ms = new MemoryStream();
            WebSocketReceiveResult r;
            do
            {
                r = await ws.ReceiveAsync(buffer, ct);
                if (r.MessageType == WebSocketMessageType.Close) return null;
                ms.Write(buffer, 0, r.Count);
            } while (!r.EndOfMessage);
            return JObject.Parse(Encoding.UTF8.GetString(ms.ToArray()));
        }
    }
}
