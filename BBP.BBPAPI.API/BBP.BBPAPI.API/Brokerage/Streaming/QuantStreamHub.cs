using BBP.CORE.API.Brokerage.TastyTrade;
using BBP.CORE.API.Internal;
using BBPModelShared.Quant;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace BBP.CORE.API.Brokerage.Streaming
{
    // SignalR push of Quant quotes: MarketDataHub (one TastyTrade feed) -> this hub -> each WIDGET.UI server.
    //
    // Clients are Widget *servers*, not browsers: each Widget process holds one connection for all its users
    // (BBPClientApi/Interface/QuantStream.cs) and fans quotes out to its screens itself.
    // Auth: the WebSocket request carries the temple signature (x-temple-* headers over path "/hubs/quant");
    // unsigned or unregistered callers are disconnected on connect.
    //
    // Client -> server: Subscribe(string[] symbols), Unsubscribe(string[] symbols)
    // Server -> client: "Quotes" (List<QuantQuote>) with only the symbols that changed, at most every PushInterval.
    public class QuantStreamHub : Hub
    {
        public const string Path = "/hubs/quant";
        private static readonly Regex SymbolPattern = new Regex(@"^[A-Z0-9./ ]{1,32}$");

        public override Task OnConnectedAsync()
        {
            var http = Context.GetHttpContext();
            string? sTemple = http == null ? null : TempleSignature.Verify(http);
            if (sTemple == null)
            {
                BMSCommon.Common.Log("QuantStreamHub: rejected unsigned connection from " + http?.Connection.RemoteIpAddress);
                Context.Abort();
                return Task.CompletedTask;
            }
            QuantStreamRegistry.Add(Context.ConnectionId, sTemple);
            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? exception)
        {
            QuantStreamRegistry.Remove(Context.ConnectionId);
            return base.OnDisconnectedAsync(exception);
        }

        public void Subscribe(string[] symbols) => QuantStreamRegistry.Subscribe(Context.ConnectionId, Clean(symbols));

        public void Unsubscribe(string[] symbols) => QuantStreamRegistry.Unsubscribe(Context.ConnectionId, Clean(symbols));

        private static IEnumerable<string> Clean(string[]? symbols) =>
            (symbols ?? Array.Empty<string>())
                .Select(s => (s ?? "").Trim().ToUpperInvariant())
                .Where(s => SymbolPattern.IsMatch(s))
                .Distinct();
    }

    // Which connection wants which symbols, and what each was last sent.
    public static class QuantStreamRegistry
    {
        public const int MaxSymbolsPerConnection = 2000;   // one connection carries every user of a Widget server, chains included

        public class Client
        {
            public string Temple = "";
            public DateTime ConnectedUtc = DateTime.UtcNow;
            public readonly HashSet<string> Symbols = new(StringComparer.Ordinal);
            public readonly Dictionary<string, DateTime?> LastSent = new(StringComparer.Ordinal);   // UpdatedAt last pushed
            public long PushesSent;
        }

        private static readonly ConcurrentDictionary<string, Client> _clients = new();

        public static void Add(string sConnId, string sTemple) => _clients[sConnId] = new Client { Temple = sTemple };

        public static void Remove(string sConnId) => _clients.TryRemove(sConnId, out _);

        public static void Subscribe(string sConnId, IEnumerable<string> symbols)
        {
            if (!_clients.TryGetValue(sConnId, out var c)) return;   // not verified
            lock (c)
            {
                foreach (var s in symbols)
                {
                    if (c.Symbols.Count >= MaxSymbolsPerConnection) break;
                    c.Symbols.Add(s);
                    c.LastSent.Remove(s);   // a (re)subscriber gets the current quote on the next push
                }
            }
        }

        public static void Unsubscribe(string sConnId, IEnumerable<string> symbols)
        {
            if (!_clients.TryGetValue(sConnId, out var c)) return;
            lock (c)
            {
                foreach (var s in symbols)
                {
                    c.Symbols.Remove(s);
                    c.LastSent.Remove(s);
                }
            }
        }

        public static IEnumerable<KeyValuePair<string, Client>> All => _clients;

        public static object GetStatus() => _clients.Select(kv =>
        {
            lock (kv.Value)
            {
                return new
                {
                    connectionId = kv.Key,
                    temple = kv.Value.Temple,
                    connectedUtc = kv.Value.ConnectedUtc,
                    pushesSent = kv.Value.PushesSent,
                    symbols = kv.Value.Symbols.OrderBy(s => s).ToList(),
                };
            }
        }).ToList();
    }

    // Every PushInterval: read the subscribed quotes from MarketDataHub (which also renews their leases) and push
    // each connection only the symbols whose quote changed since its last push. Many ticks in between become one push.
    public class QuantStreamPusher : BackgroundService
    {
        public static readonly TimeSpan PushInterval = TimeSpan.FromMilliseconds(250);
        private readonly IHubContext<QuantStreamHub> _hub;

        public QuantStreamPusher(IHubContext<QuantStreamHub> hub)
        {
            _hub = hub;
        }

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            using var timer = new PeriodicTimer(PushInterval);
            while (await timer.WaitForNextTickAsync(stop))
            {
                try
                {
                    await PushOnce();
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("QuantStreamPusher: " + ex.Message);
                }
            }
        }

        private async Task PushOnce()
        {
            var clients = QuantStreamRegistry.All.ToList();
            if (clients.Count == 0 || MarketDataHub.Instance == null) return;

            var wanted = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kv in clients)
                lock (kv.Value) wanted.UnionWith(kv.Value.Symbols);
            if (wanted.Count == 0) return;

            var quotes = MarketDataHub.Instance.GetQuotes(wanted, QuantSettings.DelaySeconds)
                .ToDictionary(q => q.Symbol, StringComparer.Ordinal);

            var sends = new List<Task>();
            foreach (var kv in clients)
            {
                var c = kv.Value;
                var changed = new List<QuantQuote>();
                lock (c)
                {
                    foreach (var s in c.Symbols)
                    {
                        if (!quotes.TryGetValue(s, out var q)) continue;
                        if (c.LastSent.TryGetValue(s, out var dtSent) && dtSent == q.UpdatedAt) continue;
                        changed.Add(q);
                        c.LastSent[s] = q.UpdatedAt;
                    }
                    if (changed.Count > 0) c.PushesSent++;
                }
                if (changed.Count > 0)
                    sends.Add(_hub.Clients.Client(kv.Key).SendAsync("Quotes", changed));
            }
            await Task.WhenAll(sends);
        }
    }
}
