using BBPModelShared.Quant;
using BMSCommon.Model;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace BBPAPI.Interface
{
	// Live Quant quotes pushed from BBP.CORE.API (SignalR hub /hubs/quant).
	//
	// One connection per process (WIDGET.UI runs every user in one process), shared by every screen:
	//   IDisposable sub = QuantStream.Subscribe(new[] { "SPY" }, q => ...);   // q arrives on a background thread
	//   sub.Dispose();                                                         // when the screen closes
	// Symbols are reference-counted: the API is told to subscribe a symbol when the first screen wants it and to
	// unsubscribe when the last one lets go. The connection opens on the first subscription, closes after a minute
	// with none, and reconnects (with a fresh temple signature) and resubscribes after any drop.
	// The API pushes at most every 250 ms and only symbols that changed.
	public static class QuantStream
	{
		private static readonly object _lock = new object();
		private static readonly Dictionary<string, List<Subscription>> _bySymbol = new Dictionary<string, List<Subscription>>(StringComparer.Ordinal);
		private static readonly Dictionary<string, QuantQuote> _latest = new Dictionary<string, QuantQuote>(StringComparer.Ordinal);
		private static readonly SemaphoreSlim _wake = new SemaphoreSlim(0);
		private static Task _loop;
		private static string _status = "Idle";
		private static DateTime _lastPushUtc = DateTime.MinValue;
		private static int _receivedSinceConnect;

		private static readonly TimeSpan IdleClose = TimeSpan.FromMinutes(1);

		public static string Status
		{
			get { lock (_lock) return _status + (_lastPushUtc == DateTime.MinValue ? "" : ", last push " + _lastPushUtc.ToLocalTime().ToString("T")); }
		}

		// onQuote runs on a background thread: in WIDGET.UI, wrap control updates in Application.Update(form, ...).
		// If a quote is already cached, onQuote gets it right away.
		public static IDisposable Subscribe(IEnumerable<string> symbols, Action<QuantQuote> onQuote)
		{
			var sub = new Subscription(symbols.Select(s => (s ?? "").Trim().ToUpperInvariant()).Where(s => s.Length > 0).Distinct().ToArray(), onQuote);
			var initial = new List<QuantQuote>();
			lock (_lock)
			{
				foreach (string s in sub.Symbols)
				{
					List<Subscription> l;
					if (!_bySymbol.TryGetValue(s, out l)) { l = new List<Subscription>(); _bySymbol[s] = l; }
					l.Add(sub);
					QuantQuote q;
					if (_latest.TryGetValue(s, out q)) initial.Add(q);
				}
				if (_loop == null) _loop = Task.Run(Run);
			}
			_wake.Release();
			if (initial.Count > 0) Task.Run(() => { foreach (var q in initial) Deliver(sub, q); });
			return sub;
		}

		private sealed class Subscription : IDisposable
		{
			public readonly string[] Symbols;
			public readonly Action<QuantQuote> Handler;
			private int _disposed;

			public Subscription(string[] symbols, Action<QuantQuote> handler)
			{
				Symbols = symbols;
				Handler = handler;
			}

			public bool IsDisposed { get { return _disposed != 0; } }

			public void Dispose()
			{
				if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
				lock (_lock)
				{
					foreach (string s in Symbols)
					{
						List<Subscription> l;
						if (!_bySymbol.TryGetValue(s, out l)) continue;
						l.Remove(this);
						if (l.Count == 0) _bySymbol.Remove(s);
					}
				}
				_wake.Release();
			}
		}

		private static void Deliver(Subscription sub, QuantQuote q)
		{
			if (sub.IsDisposed) return;
			try { sub.Handler(q); }
			catch (Exception ex) { BMSCommon.Common.Log("QuantStream handler: " + ex.Message); }
		}

		private static void OnQuotes(List<QuantQuote> quotes)
		{
			if (quotes == null) return;
			var deliveries = new List<KeyValuePair<Subscription, QuantQuote>>();
			lock (_lock)
			{
				_lastPushUtc = DateTime.UtcNow;
				_receivedSinceConnect++;
				foreach (var q in quotes)
				{
					if (q == null || String.IsNullOrEmpty(q.Symbol)) continue;
					List<Subscription> l;
					if (!_bySymbol.TryGetValue(q.Symbol, out l)) continue;   // unsubscribed meanwhile
					_latest[q.Symbol] = q;
					foreach (var sub in l) deliveries.Add(new KeyValuePair<Subscription, QuantQuote>(sub, q));
				}
			}
			foreach (var d in deliveries) Deliver(d.Key, d.Value);
		}

		private static void SetStatus(string s)
		{
			lock (_lock) _status = s;
		}

		// Hub URL next to the API base: http://127.0.0.1:9000/api/ -> http://127.0.0.1:9000/hubs/quant
		private static string HubUrl()
		{
			return new Uri(new Uri(Core.GetBaseURL()), "/hubs/quant").ToString();
		}

		private static HubConnection Build()
		{
			string sUrl = HubUrl();
			if (String.IsNullOrEmpty(CoreGlobals.TempleSigningKey))
			{
				throw new Exception("No temple signing key (bms.conf sancprivkey): the API would refuse the stream.");
			}
			// Signed per connection attempt: the API accepts a signature for 5 minutes.
			HeaderPack h = new HeaderPack();
			KeySigner.AddTempleSignatureHeaders(h, CoreGlobals.TempleSigningKey, KeySigner.PathOf(sUrl), String.Empty);

			HubConnection c = new HubConnectionBuilder()
				.WithUrl(sUrl, o =>
				{
					o.Transports = HttpTransportType.WebSockets;
					o.SkipNegotiation = true;   // one request, so the signed path is exactly /hubs/quant
					for (int i = 0; i < h.listKeys.Count; i++) o.Headers[h.listKeys[i]] = h.listValues[i];
				})
				.Build();
			c.On<List<QuantQuote>>("Quotes", OnQuotes);
			return c;
		}

		// Background loop: keeps the connection and the API's subscription set in step with _bySymbol.
		private static async Task Run()
		{
			HubConnection conn = null;
			var sent = new HashSet<string>(StringComparer.Ordinal);
			int nBackoff = 1;
			DateTime dtIdleSince = DateTime.MaxValue;

			while (true)
			{
				try
				{
					string[] wanted;
					lock (_lock) wanted = _bySymbol.Keys.ToArray();
					DateTime now = DateTime.UtcNow;

					if (wanted.Length == 0)
					{
						if (dtIdleSince == DateTime.MaxValue) dtIdleSince = now;
						if (conn != null && now - dtIdleSince > IdleClose)
						{
							await conn.DisposeAsync();
							conn = null;
							sent.Clear();
							SetStatus("Idle");
						}
					}
					else
					{
						dtIdleSince = DateTime.MaxValue;

						if (conn != null && conn.State == HubConnectionState.Disconnected)
						{
							// Dropped (or refused by the API). Back off before trying again.
							try { await conn.DisposeAsync(); } catch { /* already gone */ }
							conn = null;
							sent.Clear();
							SetStatus("Disconnected; retrying in " + nBackoff + "s");
							await Task.Delay(TimeSpan.FromSeconds(nBackoff));
							nBackoff = Math.Min(nBackoff * 2, 30);
							continue;
						}

						if (conn == null)
						{
							SetStatus("Connecting");
							lock (_lock) _receivedSinceConnect = 0;
							conn = Build();
							await conn.StartAsync();
							sent.Clear();
							SetStatus("Connected");
						}

						if (conn.State == HubConnectionState.Connected)
						{
							string[] add = wanted.Where(s => !sent.Contains(s)).ToArray();
							string[] remove = sent.Where(s => !wanted.Contains(s)).ToArray();
							if (add.Length > 0)
							{
								await conn.InvokeAsync("Subscribe", add);
								foreach (var s in add) sent.Add(s);
							}
							if (remove.Length > 0)
							{
								await conn.InvokeAsync("Unsubscribe", remove);
								foreach (var s in remove) sent.Remove(s);
								lock (_lock) foreach (var s in remove) _latest.Remove(s);
							}
							// Only a connection that actually delivers counts as healthy.
							bool fReceiving;
							lock (_lock) fReceiving = _receivedSinceConnect > 0;
							if (fReceiving) nBackoff = 1;
						}
					}
				}
				catch (Exception ex)
				{
					SetStatus("Error: " + ex.Message + "; retrying in " + nBackoff + "s");
					BMSCommon.Common.Log("QuantStream: " + ex.Message);
					try { if (conn != null) await conn.DisposeAsync(); } catch { /* already gone */ }
					conn = null;
					sent.Clear();
					await Task.Delay(TimeSpan.FromSeconds(nBackoff));
					nBackoff = Math.Min(nBackoff * 2, 30);
					continue;
				}

				await _wake.WaitAsync(1000);
			}
		}
	}
}
