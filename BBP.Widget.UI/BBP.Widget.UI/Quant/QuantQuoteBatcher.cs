using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Collects streamed quotes (which arrive one by one on background threads) and applies them to the screen in one
    // Application.Update every few hundred ms, keeping only the newest quote per symbol. An option chain can tick
    // dozens of symbols a second; one browser update per batch keeps the page responsive.
    internal sealed class QuantQuoteBatcher : IDisposable
    {
        private readonly Control _owner;
        private readonly Action<List<QuantQuote>> _apply;
        private readonly int _delayMs;
        private readonly object _lock = new object();
        private readonly Dictionary<string, QuantQuote> _pending = new Dictionary<string, QuantQuote>(StringComparer.Ordinal);
        private bool _scheduled;
        private volatile bool _disposed;

        public QuantQuoteBatcher(Control owner, Action<List<QuantQuote>> apply, int nDelayMs = 250)
        {
            _owner = owner;
            _apply = apply;
            _delayMs = nDelayMs;
        }

        // Pass this to QuantStream.Subscribe.
        public void Add(QuantQuote q)
        {
            if (_disposed || q == null) return;
            lock (_lock)
            {
                _pending[q.Symbol] = q;
                if (_scheduled) return;
                _scheduled = true;
            }
            Task.Delay(_delayMs).ContinueWith(t => Flush());
        }

        private void Flush()
        {
            List<QuantQuote> list;
            lock (_lock)
            {
                list = _pending.Values.ToList();
                _pending.Clear();
                _scheduled = false;
            }
            if (_disposed || list.Count == 0) return;
            try
            {
                Application.Update(_owner, () =>
                {
                    if (!_disposed && !_owner.IsDisposed) _apply(list);
                });
            }
            catch
            {
                // the session ended
            }
        }

        public void Dispose()
        {
            _disposed = true;
        }
    }
}
