using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Net.WebSockets;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // The API's single live connection to TastyTrade's DXLink feed, shared by every Quant user.
    //
    // - One upstream WebSocket for the whole API (TastyTrade allows 5 per account; a session per user would run out).
    // - Subscriptions are leases: GetQuotes(symbols) subscribes any new symbol and extends its lease. A symbol nobody
    //   has asked for in LeaseTime is unsubscribed upstream, so a client that goes away can't leak subscriptions.
    //   Ten users watching SPY is still one upstream subscription.
    // - Latest-value cache: GetQuotes answers from memory, with no TastyTrade call.
    // - Optional delay: once a second per symbol a copy of the quote is kept for up to MaxDelaySeconds, so the hub can
    //   serve the quote as it was N seconds ago (for users licensed for delayed data only).
    // - The connection only exists while someone is watching: it opens on the first lease and closes after IdleDisconnect
    //   with no leases. It keeps alive every 30s, renews the 24h quote token, and reconnects + resubscribes on errors.
    // - dxFeed conflates to at most 10 updates/sec per symbol (acceptAggregationPeriod 0.1).
    public class MarketDataHub : BackgroundService
    {
        public static MarketDataHub? Instance { get; private set; }

        private const bool TestNet = false;   // the cert sandbox's feed is delayed demo data
        private const int FeedChannel = 3;
        public const int MaxSymbols = 3000;   // option chains: ~2 symbols per strike shown
        private const int SubscribeChunk = 100;   // symbols per FEED_SUBSCRIPTION (x4 event types: ~25 KB, under DXLink's 64 KB frame)
        public const int MaxDelaySeconds = 20 * 60;
        public static readonly TimeSpan LeaseTime = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan IdleDisconnect = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan KeepaliveEvery = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan TokenMaxAge = TimeSpan.FromHours(20);   // tokens last 24h
        private static readonly TimeSpan SampleEvery = TimeSpan.FromSeconds(1);
        private static readonly string[] EventTypes = { "Quote", "Trade", "Summary" };
        private static readonly string[] OptionEventTypes = { "Quote", "Trade", "Summary", "Greeks" };
        private static readonly string[] AllEventTypes = OptionEventTypes;

        // Option streamer symbols start with '.', e.g. .SPXW260717P6500.
        private static bool IsOption(string sSymbol) => sSymbol.StartsWith(".", StringComparison.Ordinal);

        private class SymbolState
        {
            public QuantQuote Live = new QuantQuote();
            public bool HasData;
            public DateTime LeaseUntilUtc;
            public DateTime LastEventUtc;
            public DateTime LastSampleUtc;
            public LinkedList<(DateTime At, QuantQuote Quote)> History = new();   // oldest first
        }

        private readonly object _lock = new();
        private readonly Dictionary<string, SymbolState> _symbols = new(StringComparer.Ordinal);
        private readonly SemaphoreSlim _wake = new(0);

        // Connection state (owned by the connection loop; read under _lock for status).
        private string _state = "Idle";
        private DateTime? _connectedSinceUtc;
        private int _reconnects;
        private string _lastError = "";
        private DateTime? _lastErrorUtc;
        private string _tokenLevel = "";
        private long _events;
        private long _eventsThisSecond, _eventsLastSecond, _bucketSecond;

        private string _token = "", _url = "";
        private DateTime _tokenAtUtc = DateTime.MinValue;

        public MarketDataHub()
        {
            Instance = this;
        }

        // ---------------- public API ----------------

        // Latest quotes for the symbols that have data (subscribing and leasing all of them).
        // nDelaySeconds > 0 returns each quote as it was that long ago; symbols without history that old are left out.
        public List<QuantQuote> GetQuotes(IEnumerable<string> symbols, int nDelaySeconds = 0)
        {
            nDelaySeconds = Math.Clamp(nDelaySeconds, 0, MaxDelaySeconds);
            var now = DateTime.UtcNow;
            var result = new List<QuantQuote>();
            bool fAdded = false;
            lock (_lock)
            {
                foreach (string s in symbols)
                {
                    if (!_symbols.TryGetValue(s, out var st))
                    {
                        if (_symbols.Count >= MaxSymbols) continue;
                        st = new SymbolState();
                        st.Live.Symbol = s;
                        _symbols[s] = st;
                        fAdded = true;
                    }
                    st.LeaseUntilUtc = now + LeaseTime;

                    if (!st.HasData) continue;
                    if (nDelaySeconds == 0)
                    {
                        result.Add(Clone(st.Live));
                    }
                    else
                    {
                        DateTime cutoff = now.AddSeconds(-nDelaySeconds);
                        for (var n = st.History.Last; n != null; n = n.Previous)
                        {
                            if (n.Value.At <= cutoff) { result.Add(Clone(n.Value.Quote)); break; }
                        }
                    }
                }
            }
            if (fAdded) _wake.Release();
            return result;
        }

        public object GetStatus()
        {
            var now = DateTime.UtcNow;
            lock (_lock)
            {
                return new
                {
                    state = _state,
                    connectedSinceUtc = _connectedSinceUtc,
                    reconnects = _reconnects,
                    lastError = _lastError,
                    lastErrorUtc = _lastErrorUtc,
                    tokenLevel = _tokenLevel,
                    tokenAgeMinutes = _tokenAtUtc == DateTime.MinValue ? (double?)null : Math.Round((now - _tokenAtUtc).TotalMinutes, 1),
                    eventsTotal = _events,
                    eventsLastSecond = _eventsLastSecond,
                    symbols = _symbols.OrderBy(kv => kv.Key).Select(kv => new
                    {
                        symbol = kv.Key,
                        hasData = kv.Value.HasData,
                        leaseSecondsLeft = Math.Max(0, (int)(kv.Value.LeaseUntilUtc - now).TotalSeconds),
                        lastEventSecondsAgo = kv.Value.LastEventUtc == DateTime.MinValue ? (double?)null : Math.Round((now - kv.Value.LastEventUtc).TotalSeconds, 1),
                        historySeconds = kv.Value.History.Count == 0 ? 0 : (int)(now - kv.Value.History.First!.Value.At).TotalSeconds,
                        last = kv.Value.Live.Last,
                        bid = kv.Value.Live.Bid,
                        ask = kv.Value.Live.Ask,
                    }).ToList(),
                };
            }
        }

        // ---------------- connection loop ----------------

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            int nBackoff = 1;
            while (!stop.IsCancellationRequested)
            {
                ExpireLeases();
                if (!HasDemand())
                {
                    SetState("Idle");
                    await _wake.WaitAsync(TimeSpan.FromSeconds(5), stop).ContinueWith(_ => { });
                    continue;
                }

                try
                {
                    await RunConnection(stop);
                    nBackoff = 1;   // closed normally (idle or token renewal)
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    lock (_lock)
                    {
                        _lastError = ex.Message;
                        _lastErrorUtc = DateTime.UtcNow;
                        _reconnects++;
                    }
                    BMSCommon.Common.Log("MarketDataHub: " + ex.Message + "; reconnecting in " + nBackoff + "s");
                    SetState("Reconnecting");
                    try { await Task.Delay(TimeSpan.FromSeconds(nBackoff), stop); } catch (OperationCanceledException) { break; }
                    nBackoff = Math.Min(nBackoff * 2, 60);
                }
                finally
                {
                    lock (_lock) _connectedSinceUtc = null;
                }
            }
            SetState("Stopped");
        }

        private async Task RunConnection(CancellationToken stop)
        {
            if (_token == "" || DateTime.UtcNow - _tokenAtUtc > TokenMaxAge)
            {
                SetState("Getting token");
                var (sToken, sUrl, sLevel) = await TastyClient.GetQuoteToken(TestNet);
                if (sToken == "" || sUrl == "") throw new Exception("TastyTrade returned no quote token.");
                _token = sToken; _url = sUrl; _tokenAtUtc = DateTime.UtcNow;
                lock (_lock) _tokenLevel = sLevel;
            }

            SetState("Connecting");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stop);
            using var ws = new ClientWebSocket();
            var sendLock = new SemaphoreSlim(1, 1);
            async Task Send(JObject m)
            {
                await sendLock.WaitAsync(cts.Token);
                try { await DxLinkClient.Send(ws, m, cts.Token); } finally { sendLock.Release(); }
            }

            await ws.ConnectAsync(new Uri(_url), cts.Token);
            var fields = DxLinkClient.DefaultFields.Where(kv => AllEventTypes.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            var subscribed = new HashSet<string>(StringComparer.Ordinal);
            bool fFeedReady = false;

            await Send(new JObject { ["type"] = "SETUP", ["channel"] = 0, ["version"] = "0.1-DXF-JS/0.3.0", ["keepaliveTimeout"] = 60, ["acceptKeepaliveTimeout"] = 60 });
            await Send(new JObject { ["type"] = "AUTH", ["channel"] = 0, ["token"] = _token });

            // Reader: handles the handshake and applies FEED_DATA to the cache.
            Task reader = Task.Run(async () =>
            {
                bool fAuthorized = false;
                while (!cts.IsCancellationRequested)
                {
                    JObject? msg = await DxLinkClient.Receive(ws, cts.Token);
                    if (msg == null) throw new Exception("DXLink closed the connection.");
                    switch (msg.Value<string>("type"))
                    {
                        case "AUTH_STATE":
                            if (msg.Value<string>("state") == "AUTHORIZED")
                            {
                                fAuthorized = true;
                                await Send(new JObject { ["type"] = "CHANNEL_REQUEST", ["channel"] = FeedChannel, ["service"] = "FEED", ["parameters"] = new JObject { ["contract"] = "AUTO" } });
                            }
                            else if (fAuthorized)
                            {
                                _token = "";   // token rejected mid-session: get a new one on reconnect
                                throw new Exception("DXLink de-authorized the session.");
                            }
                            break;
                        case "CHANNEL_OPENED":
                            var accept = new JObject();
                            foreach (var kv in fields) accept[kv.Key] = new JArray(kv.Value);
                            await Send(new JObject { ["type"] = "FEED_SETUP", ["channel"] = FeedChannel, ["acceptAggregationPeriod"] = 0.1, ["acceptDataFormat"] = "COMPACT", ["acceptEventFields"] = accept });
                            break;
                        case "FEED_CONFIG":
                            if (msg["eventFields"] is JObject ef)
                            {
                                foreach (var p in ef.Properties())
                                    fields[p.Name] = p.Value.Values<string>().Select(v => v ?? "").ToArray();
                            }
                            if (!fFeedReady)
                            {
                                fFeedReady = true;
                                lock (_lock) _connectedSinceUtc = DateTime.UtcNow;
                                SetState("Streaming");
                                _wake.Release();   // let the housekeeper subscribe right away
                            }
                            break;
                        case "FEED_DATA":
                            var rows = new List<Dictionary<string, object?>>();
                            DxLinkClient.ParseCompact(msg["data"] as JArray, fields, rows);
                            Apply(rows);
                            break;
                        case "ERROR":
                            string sErr = msg.ToString(Newtonsoft.Json.Formatting.None);
                            BMSCommon.Common.Log("MarketDataHub DXLink error: " + sErr);
                            lock (_lock) { _lastError = sErr; _lastErrorUtc = DateTime.UtcNow; }
                            if (sErr.Contains("UNAUTHORIZED", StringComparison.OrdinalIgnoreCase)) _token = "";
                            break;
                    }
                }
            });

            // Housekeeper: syncs upstream subscriptions with the leases, keeps alive, and decides when to close.
            DateTime dtLastKeepalive = DateTime.UtcNow;
            DateTime dtNoDemandSince = DateTime.MaxValue;
            try
            {
                while (true)
                {
                    await Task.WhenAny(reader, _wake.WaitAsync(250, cts.Token));
                    if (reader.IsCompleted) await reader;   // rethrows the reader's error
                    var now = DateTime.UtcNow;

                    ExpireLeases();
                    string[] wanted;
                    lock (_lock) wanted = _symbols.Keys.ToArray();

                    if (fFeedReady)
                    {
                        var add = wanted.Where(s => !subscribed.Contains(s)).ToList();
                        var remove = subscribed.Where(s => !wanted.Contains(s)).ToList();
                        // In chunks: DXLink drops any message over 64 KB ("Max frame length of 65536 has been
                        // exceeded") and then times the session out, so one big batch (an SPX chain, a TIMM snapshot,
                        // or everything again after a reconnect) used to loop reconnecting for minutes.
                        for (int i = 0; i < Math.Max(add.Count, remove.Count); i += SubscribeChunk)
                        {
                            var a = add.Skip(i).Take(SubscribeChunk).ToList();
                            var r = remove.Skip(i).Take(SubscribeChunk).ToList();
                            var msg = new JObject { ["type"] = "FEED_SUBSCRIPTION", ["channel"] = FeedChannel };
                            if (a.Count > 0) msg["add"] = Items(a);
                            if (r.Count > 0) msg["remove"] = Items(r);
                            await Send(msg);
                            foreach (var s in a) subscribed.Add(s);
                            foreach (var s in r) subscribed.Remove(s);
                        }
                    }

                    if (now - dtLastKeepalive >= KeepaliveEvery)
                    {
                        await Send(new JObject { ["type"] = "KEEPALIVE", ["channel"] = 0 });
                        dtLastKeepalive = now;
                    }

                    if (wanted.Length == 0)
                    {
                        if (dtNoDemandSince == DateTime.MaxValue) dtNoDemandSince = now;
                        if (now - dtNoDemandSince >= IdleDisconnect) break;   // nobody watching: free the session
                    }
                    else
                    {
                        dtNoDemandSince = DateTime.MaxValue;
                    }

                    if (now - _tokenAtUtc > TokenMaxAge) break;   // reconnect with a fresh token
                }
            }
            finally
            {
                cts.Cancel();
                try { ws.Abort(); } catch { /* already closed */ }
                try { await reader; } catch { /* ended by the abort: nothing to report */ }
            }
        }

        private static JArray Items(IEnumerable<string> symbols)
        {
            var a = new JArray();
            foreach (var s in symbols)
                foreach (var t in IsOption(s) ? OptionEventTypes : EventTypes)
                    a.Add(new JObject { ["type"] = t, ["symbol"] = s });
            return a;
        }

        // ---------------- cache ----------------

        private void Apply(List<Dictionary<string, object?>> rows)
        {
            var now = DateTime.UtcNow;
            long nSecond = now.Ticks / TimeSpan.TicksPerSecond;
            lock (_lock)
            {
                foreach (var e in rows)
                {
                    string sSym = e.GetValueOrDefault("eventSymbol") as string ?? "";
                    if (!_symbols.TryGetValue(sSym, out var st)) continue;   // lease just expired
                    var q = st.Live;
                    switch (e.GetValueOrDefault("eventType") as string)
                    {
                        case "Quote":
                            q.Bid = N(e, "bidPrice");
                            q.Ask = N(e, "askPrice");
                            q.BidSize = N(e, "bidSize");
                            q.AskSize = N(e, "askSize");
                            q.Mid = (q.Bid.HasValue && q.Ask.HasValue) ? Math.Round((q.Bid.Value + q.Ask.Value) / 2, 4) : (double?)null;
                            q.Mark = q.Mid;
                            break;
                        case "Trade":
                            q.Last = N(e, "price") ?? q.Last;
                            q.Volume = N(e, "dayVolume") ?? q.Volume;
                            break;
                        case "Summary":
                            q.Open = N(e, "dayOpenPrice");
                            q.DayHigh = N(e, "dayHighPrice");
                            q.DayLow = N(e, "dayLowPrice");
                            q.PrevClose = N(e, "prevDayClosePrice");
                            q.OpenInterest = N(e, "openInterest") ?? q.OpenInterest;
                            break;
                        case "Greeks":
                            q.Delta = N(e, "delta");
                            q.Gamma = N(e, "gamma");
                            q.Theta = N(e, "theta");
                            q.Vega = N(e, "vega");
                            q.ImpliedVolatility = N(e, "volatility");
                            break;
                        default:
                            continue;
                    }
                    q.UpdatedAt = now;
                    st.HasData = true;
                    st.LastEventUtc = now;

                    if (now - st.LastSampleUtc >= SampleEvery)
                    {
                        st.History.AddLast((now, Clone(q)));
                        st.LastSampleUtc = now;
                        // Keep MaxDelaySeconds of history, plus the newest sample older than that (it is still the state then).
                        DateTime oldest = now.AddSeconds(-MaxDelaySeconds);
                        while (st.History.First != null && st.History.First.Next != null && st.History.First.Next.Value.At <= oldest)
                            st.History.RemoveFirst();
                    }

                    _events++;
                    if (nSecond != _bucketSecond)
                    {
                        _eventsLastSecond = nSecond == _bucketSecond + 1 ? _eventsThisSecond : 0;
                        _eventsThisSecond = 0;
                        _bucketSecond = nSecond;
                    }
                    _eventsThisSecond++;
                }
            }
        }

        private void ExpireLeases()
        {
            var now = DateTime.UtcNow;
            lock (_lock)
            {
                foreach (var s in _symbols.Where(kv => kv.Value.LeaseUntilUtc < now).Select(kv => kv.Key).ToList())
                    _symbols.Remove(s);
            }
        }

        private bool HasDemand()
        {
            lock (_lock) return _symbols.Count > 0;
        }

        private void SetState(string s)
        {
            lock (_lock) _state = s;
        }

        private static double? N(Dictionary<string, object?> e, string sKey)
        {
            object? v = e.GetValueOrDefault(sKey);
            if (v == null) return null;
            try
            {
                double d = Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture);
                return double.IsNaN(d) || double.IsInfinity(d) ? null : d;
            }
            catch { return null; }
        }

        private static QuantQuote Clone(QuantQuote q) => new QuantQuote
        {
            Symbol = q.Symbol, InstrumentType = q.InstrumentType,
            Bid = q.Bid, Ask = q.Ask, BidSize = q.BidSize, AskSize = q.AskSize,
            Mid = q.Mid, Mark = q.Mark, Last = q.Last,
            Open = q.Open, DayHigh = q.DayHigh, DayLow = q.DayLow, PrevClose = q.PrevClose,
            Volume = q.Volume, UpdatedAt = q.UpdatedAt,
            Delta = q.Delta, Gamma = q.Gamma, Theta = q.Theta, Vega = q.Vega,
            ImpliedVolatility = q.ImpliedVolatility, OpenInterest = q.OpenInterest,
        };
    }
}
