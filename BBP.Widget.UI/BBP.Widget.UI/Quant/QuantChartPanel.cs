using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Quant price chart: candlesticks + volume for the selected symbol, with range buttons (1D ... 5Y).
    // History comes from BBP.CORE.API (api/quant/GetCandles); the last bar then moves with the live quotes the
    // page already receives (OnQuote), so the chart ticks without polling.
    // Drawn in the browser by TradingView Lightweight Charts (Apache-2.0, attribution logo kept as its license asks),
    // hosted in a Wisej Widget.
    public partial class QuantChartPanel : UserControl
    {
        // Pinned version: v5 changed the series API. To serve it ourselves instead of from unpkg, copy the file into
        // the site and point Source at it.
        private const string LibraryUrl = "https://unpkg.com/lightweight-charts@4.2.0/dist/lightweight-charts.standalone.production.js";

        private class Bar { public long T; public double O, H, L, C, V; }

        private readonly List<Button> _rangeButtons = new List<Button>();
        private string _symbol = "";
        private string _range = "6M";
        private int _periodSeconds;
        private List<Bar> _bars = new List<Bar>();
        private double _lastDayVolume;
        private int _loadVersion;
        private bool _chartReady;

        private static readonly TimeZoneInfo Eastern = FindEastern();

        public QuantChartPanel()
        {
            InitializeComponent();

            foreach (string r in QuantCandleResponse.Ranges)
            {
                var b = new Button { Text = r, Width = 48, Height = 28, Margin = new Padding(0, 0, 4, 0), Tag = r };
                b.Click += async (s, e) => await SetRange((string)((Button)s).Tag);
                _rangeButtons.Add(b);
                flowRanges.Controls.Add(b);
            }
            HighlightRange();

            chart.Packages.Add(new Widget.Package { Name = "lightweight-charts.js", Source = LibraryUrl });
            chart.InitScript = InitScript;
            chart.WidgetEvent += Chart_WidgetEvent;
        }

        public string Range { get { return _range; } }

        // Shows another symbol (keeps the current range).
        public Task SetSymbolAsync(string sSymbol)
        {
            if (sSymbol == _symbol) return Task.CompletedTask;
            _symbol = sSymbol;
            return Reload();
        }

        public async Task SetRange(string sRange)
        {
            if (sRange == _range) return;
            _range = sRange;
            HighlightRange();
            await Reload();
        }

        // Live quote for the shown symbol: moves the last bar, or opens a new one when its period has passed.
        // Call on the UI thread (inside Application.Update).
        public void OnQuote(QuantQuote q)
        {
            if (q == null || q.Symbol != _symbol || _bars.Count == 0 || _periodSeconds <= 0 || !q.Last.HasValue) return;
            double px = q.Last.Value;
            double nVolDelta = 0;
            if (q.Volume.HasValue)
            {
                if (_lastDayVolume > 0 && q.Volume.Value > _lastDayVolume) nVolDelta = q.Volume.Value - _lastDayVolume;
                _lastDayVolume = q.Volume.Value;
            }

            Bar last = _bars[_bars.Count - 1];
            long now = ToChartTime(q.UpdatedAt.HasValue ? q.UpdatedAt.Value : DateTime.UtcNow);
            Bar bar;
            if (now < last.T + _periodSeconds)
            {
                bar = last;
                bar.C = px;
                bar.H = Math.Max(bar.H, px);
                bar.L = Math.Min(bar.L, px);
                bar.V += nVolDelta;
            }
            else
            {
                // Bars are aligned to the last history bar, so a new one starts on the same grid
                // (for daily bars this is the next trading day, whatever weekends lie between).
                long t = last.T + (now - last.T) / _periodSeconds * _periodSeconds;
                bar = new Bar { T = t, O = px, H = px, L = px, C = px, V = nVolDelta };
                _bars.Add(bar);
            }
            if (_chartReady) chart.Call("updateBar", BarJson(bar));
        }

        // Every minute: reload the history (the API caches it, so this is cheap), keeping the user's zoom and scroll.
        // The live pushes move the last bar in between.
        private async void timerRefresh_Tick(object sender, EventArgs e)
        {
            if (_symbol == "" || _loading) return;
            await Reload(fRefresh: true);
        }

        private bool _loading;

        private async Task Reload(bool fRefresh = false)
        {
            int nVersion = ++_loadVersion;
            string sSymbol = _symbol, sRange = _range;
            if (sSymbol == "") return;
            if (!fRefresh) lblStatus.Text = "Loading " + sSymbol + " " + sRange + "...";

            _loading = true;
            QuantCandleResponse r;
            try
            {
                r = await Quant.GetCandles(sSymbol, sRange);
            }
            finally
            {
                _loading = false;
            }

            // By now Wisej has already answered the click that started this, so changes made here would wait for
            // the user's next action; Application.Update applies them and pushes them to the browser right away.
            Application.Update(this, () => ShowCandles(r, nVersion, sSymbol, sRange, fRefresh));
        }

        private void ShowCandles(QuantCandleResponse r, int nVersion, string sSymbol, string sRange, bool fRefresh)
        {
            if (IsDisposed || nVersion != _loadVersion) return;   // the user picked another symbol or range meanwhile

            // A failed background refresh keeps what is on screen.
            if (fRefresh && (!String.IsNullOrEmpty(r.Error) || r.Candles == null || r.Candles.Count == 0)) return;

            if (!String.IsNullOrEmpty(r.Error) || r.Candles == null || r.Candles.Count == 0)
            {
                _bars = new List<Bar>();
                _periodSeconds = 0;
                lblStatus.Text = String.IsNullOrEmpty(r.Error) ? "No chart data for " + sSymbol + "." : r.Error;
                if (_chartReady) chart.Call("clearData");
                return;
            }

            _periodSeconds = r.PeriodSeconds;
            _lastDayVolume = 0;
            _bars = r.Candles.Select(c => new Bar
            {
                T = ToChartTime(DateTimeOffset.FromUnixTimeSeconds(c.Time).UtcDateTime),
                O = (double)c.Open, H = (double)c.High, L = (double)c.Low, C = (double)c.Close, V = (double)c.Volume,
            }).ToList();
            lblStatus.Text = sSymbol + "  " + sRange + " (" + r.Period + " bars)  " + _bars.Count + " bars"
                + "  updated " + DateTime.Now.ToString("h:mm tt", CultureInfo.InvariantCulture);
            SendAll(fFit: !fRefresh);
        }

        private void SendAll(bool fFit = true)
        {
            if (!_chartReady) return;   // sent when the browser side reports "ready"
            if (_bars.Count == 0) { chart.Call("clearData"); return; }
            var sb = new StringBuilder();
            sb.Append("{\"intraday\":").Append(_periodSeconds < 86400 ? "true" : "false")
              .Append(",\"fit\":").Append(fFit ? "true" : "false").Append(",\"bars\":[");
            for (int i = 0; i < _bars.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(BarJson(_bars[i]));
            }
            sb.Append("]}");
            chart.Call("setData", sb.ToString());
        }

        private void Chart_WidgetEvent(object sender, WidgetEventArgs e)
        {
            if (e.Type == "ready")
            {
                // Also fires again if the browser re-creates the widget, so always resend what we have.
                _chartReady = true;
                if (_bars.Count == 0 && _symbol != "" && !_loading) { var t = Reload(); }   // nothing to show yet: fetch
                else SendAll();
            }
            else if (e.Type == "loadError")
            {
                lblStatus.Text = "The chart library could not be loaded (" + LibraryUrl + ").";
            }
        }

        private void HighlightRange()
        {
            foreach (Button b in _rangeButtons)
            {
                bool f = (string)b.Tag == _range;
                b.BackColor = f ? System.Drawing.Color.FromArgb(214, 228, 245) : System.Drawing.Color.Empty;
                b.ForeColor = f ? System.Drawing.Color.FromArgb(20, 70, 140) : System.Drawing.Color.Empty;
            }
        }

        // Lightweight Charts shows times as UTC; shifting to New York time makes the axis read in market time
        // (and puts daily bars on the right date).
        private static long ToChartTime(DateTime dt)
        {
            DateTime utc = dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
            DateTime et = TimeZoneInfo.ConvertTimeFromUtc(utc, Eastern);
            return (long)(et - new DateTime(1970, 1, 1)).TotalSeconds;
        }

        private static string BarJson(Bar b)
        {
            return "{\"t\":" + b.T.ToString(CultureInfo.InvariantCulture)
                + ",\"o\":" + N(b.O) + ",\"h\":" + N(b.H) + ",\"l\":" + N(b.L) + ",\"c\":" + N(b.C) + ",\"v\":" + N(b.V) + "}";
        }

        private static string N(double d)
        {
            return d.ToString("0.######", CultureInfo.InvariantCulture);
        }

        private static TimeZoneInfo FindEastern()
        {
            foreach (string id in new[] { "Eastern Standard Time", "America/New_York" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* not a zone name on this OS: try the next */ }
            }
            return TimeZoneInfo.Utc;
        }

        // Browser side. setData / updateBar / clearData are called from C# with chart.Call(...).
        private const string InitScript = @"
this.init = function(options) {
    var me = this;
    var el = this.container;
    el.innerHTML = '';
    if (!window.LightweightCharts) { me.fireWidgetEvent('loadError', {}); return; }
    if (me.qchart) { try { me.qchart.remove(); } catch (e) {} }

    var chart = LightweightCharts.createChart(el, {
        autoSize: true,
        layout: { background: { color: '#ffffff' }, textColor: '#333333', fontFamily: 'sans-serif' },
        grid: { vertLines: { color: '#f2f2f2' }, horzLines: { color: '#f2f2f2' } },
        rightPriceScale: { borderColor: '#dddddd' },
        timeScale: { borderColor: '#dddddd', timeVisible: false, secondsVisible: false },
        crosshair: { mode: 0 }
    });
    var candles = chart.addCandlestickSeries({
        upColor: '#1e8e3e', downColor: '#d93025', borderVisible: false,
        wickUpColor: '#1e8e3e', wickDownColor: '#d93025'
    });
    candles.priceScale().applyOptions({ scaleMargins: { top: 0.05, bottom: 0.25 } });
    var volume = chart.addHistogramSeries({
        priceFormat: { type: 'volume' }, priceScaleId: 'vol', lastValueVisible: false, priceLineVisible: false
    });
    chart.priceScale('vol').applyOptions({ scaleMargins: { top: 0.8, bottom: 0 } });
    me.qchart = chart;

    function ohlc(b) { return { time: b.t, open: b.o, high: b.h, low: b.l, close: b.c }; }
    function vol(b) { return { time: b.t, value: b.v, color: b.c >= b.o ? 'rgba(30,142,62,0.35)' : 'rgba(217,48,37,0.35)' }; }

    me.setData = function(json) {
        var d = typeof json === 'string' ? JSON.parse(json) : json;
        chart.applyOptions({ timeScale: { timeVisible: !!d.intraday } });
        candles.setData(d.bars.map(ohlc));
        volume.setData(d.bars.map(vol));
        if (d.fit !== false) chart.timeScale().fitContent();
    };
    me.updateBar = function(json) {
        var b = typeof json === 'string' ? JSON.parse(json) : json;
        try { candles.update(ohlc(b)); volume.update(vol(b)); } catch (e) {}
    };
    me.clearData = function() { candles.setData([]); volume.setData([]); };

    me.fireWidgetEvent('ready', {});
};";
    }
}
