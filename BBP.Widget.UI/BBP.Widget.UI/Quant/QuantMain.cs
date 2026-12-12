using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Quant product: thinkorswim-style trading page with tabs.
    // Home tab: the user's watchlist (left) drives the selected symbol; the quote panel (right) shows it live
    // (TastyTrade -> BBP.CORE.API MarketDataHub -> SignalR -> QuantStream -> Wisej), and the chart below it shows its
    // history with the last bar following the same pushes. Option chain and news will hang off the same symbol.
    public partial class QuantMain : Form
    {
        private string _symbol = "";       // Home's quote panel, chart and news
        private string _lastSymbol = "";   // the symbol last viewed on any tab: Analyze and Trade open on it

        public QuantMain()
        {
            InitializeComponent();
            watchlist.SymbolSelected += async s => await SetSymbol(s);
            analyzer.SymbolLoaded += s => _lastSymbol = s;
            history.ClosingOrderReady += async (legs, note) => await LoadIntoTradeTab(legs, note);
            scanner.SymbolChosen += async (s, target) => await OpenScanned(s, target);
            summary.ToolboxRequested += s => OpenToolbox(s);
            summary.AnalyzeRequested += async s => await OpenScanned(s, "analyze");
            summary.GetMeOutRequested += s =>
            {
                var f = new QuantCloseAllPosition(s);
                f.OrderPlaced += ShowPlacedOrder;
                f.Show();
            };
            tabCalendar.Controls.Add(calendar);
            calendar.ToolboxRequested += s => OpenToolbox(s);
            calendar.AnalyzeRequested += async s => await OpenScanned(s, "analyze");
            analyzer.BuilderOpened += b =>
            {
                b.SymbolLoaded += s => _lastSymbol = s;
                b.OrderPlaced += ShowPlacedOrder;
            };
            // Disposed also runs when the user's Wisej session ends, so the subscription can't outlive the page.
            this.Disposed += (s, a) => { if (_stream != null) _stream.Dispose(); };
        }

        private IDisposable _stream;
        private readonly QuantCalendarPanel calendar = new QuantCalendarPanel();

        private async void QuantMain_Load(object sender, EventArgs e)
        {
            htmlQuote.Html = "<div style='padding:10px'>Loading your watchlist...</div>";
            Task tAccess = ShowOrdersTabIfAllowed();
            // Selecting the first row of the list raises SymbolSelected, which loads the quote panel and chart.
            await watchlist.LoadAsync();
            if (_symbol == "" && watchlist.SelectedSymbol != "") await SetSymbol(watchlist.SelectedSymbol);   // belt and braces
            await tAccess;
        }

        // Switches the quote panel to another symbol: a snapshot first so it's never empty, then live pushes.
        private async Task SetSymbol(string sSymbol)
        {
            if (sSymbol == _symbol) return;
            if (_stream != null) { _stream.Dispose(); _stream = null; }
            _symbol = sSymbol;
            _lastSymbol = sSymbol;
            Task tChart = chart.SetSymbolAsync(sSymbol);   // history and headlines load alongside the quote
            Task tNews = news.SetSymbolAsync(sSymbol);
            _days = null;
            Task tDays = LoadClosedDays(sSymbol);
            await LoadQuote();
            if (_symbol == sSymbol) _stream = QuantStream.Subscribe(new[] { sSymbol }, OnPushedQuote);
            await tChart;
            await tNews;
            await tDays;
        }

        // The last few daily bars, for the closed-day line (see ClosedDayHtml). The next push redraws the quote.
        private System.Collections.Generic.List<QuantCandle> _days;

        private async Task LoadClosedDays(string sSymbol)
        {
            try
            {
                QuantCandleResponse r = await Quant.GetCandles(sSymbol, "3M");
                if (r == null || r.Candles == null || r.Candles.Count < 2 || sSymbol != _symbol) return;
                _days = r.Candles.Skip(Math.Max(0, r.Candles.Count - 5)).ToList();
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("Quant closed day " + sSymbol + ": " + ex.Message);
            }
        }

        // At 8 PM ET TastyTrade starts the next trading day: Prev Close becomes the close that just happened and Chg
        // restarts near 0. Outside regular hours, once the feed's previous close is the last daily bar's close, this
        // adds that finished day's own change ("Dec 10 close 703.50  -21.70 (-2.99%)") so it isn't lost.
        private string ClosedDayHtml(QuantQuote q)
        {
            var days = _days;
            if (days == null || days.Count < 2 || !q.PrevClose.HasValue || q.Symbol != _symbol) return "";
            DateTime et = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, QuantOptionPricing.Eastern);
            bool fRegular = et.DayOfWeek != DayOfWeek.Saturday && et.DayOfWeek != DayOfWeek.Sunday
                && et.TimeOfDay >= new TimeSpan(9, 30, 0) && et.TimeOfDay < new TimeSpan(16, 0, 0);
            if (fRegular) return "";
            // The newest bar whose close is the feed's previous close (the newest bar may already be the new session's).
            int i = days.Count - 1;
            while (i >= 1 && Math.Abs((double)days[i].Close - q.PrevClose.Value) > Math.Max(0.02, (double)days[i].Close * 0.001)) i--;
            if (i < 1 || days[i - 1].Close <= 0) return "";
            QuantCandle d = days[i];
            double close = (double)d.Close, before = (double)days[i - 1].Close;
            double chg = close - before, pct = chg / before * 100;
            string sDay = DateTimeOffset.FromUnixTimeSeconds(d.Time).UtcDateTime.AddHours(12).ToString("MMM d", CultureInfo.InvariantCulture);
            string sColor = chg >= 0 ? "#1e8e3e" : "#d93025";
            return "<div style='font-size:15px;color:#555;margin-top:2px'>" + sDay + " close " + Px(close)
                + "  <span style='color:" + sColor + "'>" + (chg >= 0 ? "+" : "") + chg.ToString("0.00", CultureInfo.InvariantCulture)
                + " (" + (pct >= 0 ? "+" : "") + pct.ToString("0.00", CultureInfo.InvariantCulture) + "%)</span>"
                + " <span style='color:#999;font-size:12px'>(Chg above is the next session's, since 8 PM ET)</span></div>";
        }

        // Called on a background thread by QuantStream: Application.Update runs this in the user's session
        // and pushes the change to their browser over Wisej's WebSocket.
        private void OnPushedQuote(QuantQuote q)
        {
            Application.Update(this, () =>
            {
                if (IsDisposed || q.Symbol != _symbol) return;   // a late push for the previous symbol
                htmlQuote.Html = QuoteHtml(q, "live push");
                chart.OnQuote(q);
            });
        }

        // Opens the Build New Trade form on the symbol being viewed.
        private void btnBuildTrade_Click(object sender, EventArgs e)
        {
            var b = new QuantTradeBuilder(_symbol);
            HookBuilder(b);
            b.Show();
        }

        // Toolbox: position tools on the symbol being viewed (it can be changed there).
        private void btnToolbox_Click(object sender, EventArgs e)
        {
            OpenToolbox(_symbol != "" ? _symbol : _lastSymbol);
        }

        // Also the wrench on a Summary tab row.
        private void OpenToolbox(string sSymbol)
        {
            var t = new QuantToolbox(sSymbol);
            t.OrderPlaced += ShowPlacedOrder;
            t.OpenInTradeTab += async (legs, note) => await LoadIntoTradeTab(legs, note);
            t.Show();
        }

        // Every Build New Trade form: its symbol becomes the last viewed one, and Add to Analysis switches the Analyzer
        // to the symbol the order went to (so it's always visible there, even if the Analyzer was showing another).
        private void HookBuilder(QuantTradeBuilder b)
        {
            b.SymbolLoaded += s => _lastSymbol = s;
            b.AddedToAnalysis += u => { var t = analyzer.ReloadAsync(u); };
            b.OrderPlaced += ShowPlacedOrder;
        }

        // A real order was sent (from any builder): show it on the Orders tab.
        private void ShowPlacedOrder(string sId)
        {
            if (IsDisposed || !tabControl1.TabPages.Contains(tabOrders)) return;
            workingOrders.Select(sId);
            if (tabControl1.SelectedTab == tabOrders) { var t = workingOrders.RefreshAsync(); }
            else tabControl1.SelectedTab = tabOrders;
        }

        // The Analyze and Trade tabs open on the symbol last viewed on any tab (loaded when the tab is opened).
        // The Orders tab refreshes every few seconds only while it's shown.
        private async void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedTab != tabOrders) workingOrders.Stop();
            if (tabControl1.SelectedTab != tabSummary) summary.Stop();
            if (tabControl1.SelectedTab == tabSummary) await summary.StartAsync();
            if (tabControl1.SelectedTab != tabCalendar) calendar.Stop();
            if (tabControl1.SelectedTab == tabCalendar) await calendar.StartAsync();
            if (tabControl1.SelectedTab == tabAnalyze && _lastSymbol != "") await analyzer.SetSymbolAsync(_lastSymbol);
            if (tabControl1.SelectedTab == tabTrade) await ShowTradeTab();
            if (tabControl1.SelectedTab == tabOrders) await workingOrders.StartAsync();
            if (tabControl1.SelectedTab == tabHistory) await history.ShowAsync();
            if (tabControl1.SelectedTab == tabScan) await scanner.ShowAsync();
        }

        // A symbol picked on the Scan tab: open it on the Analyze tab, on Home (quote and chart), or in a new builder.
        private async Task OpenScanned(string sSymbol, string sTarget)
        {
            _lastSymbol = sSymbol;
            if (sTarget == "trade")
            {
                var b = new QuantTradeBuilder(sSymbol);
                HookBuilder(b);
                b.Show();
            }
            else if (sTarget == "home")
            {
                tabControl1.SelectedTab = tabHome;
                await SetSymbol(sSymbol);
            }
            else if (tabControl1.SelectedTab == tabAnalyze) await analyzer.SetSymbolAsync(sSymbol);
            else tabControl1.SelectedTab = tabAnalyze;   // its SelectedIndexChanged loads _lastSymbol
        }

        // The Summary, Calendar, Orders and History tabs (and the Toolbox) are only for users who may place real orders.
        private async Task ShowOrdersTabIfAllowed()
        {
            QuantAccessResponse a = await Quant.GetAccess();
            // Broker positions are there: watch them for profit alerts in the background (if the user turned any on).
            if (a.PlaceOrders && String.IsNullOrEmpty(a.Error)) Application.Update(this, async () => { if (!IsDisposed) await summary.WatchAsync(); });
            Application.Update(this, () =>
            {
                if (IsDisposed || a.PlaceOrders || !String.IsNullOrEmpty(a.Error)) return;
                tabControl1.TabPages.Remove(tabSummary);
                tabControl1.TabPages.Remove(tabCalendar);   // built from the broker positions
                tabControl1.TabPages.Remove(tabOrders);
                tabControl1.TabPages.Remove(tabHistory);
                btnToolbox.Visible = false;   // its tools read and trade the broker position
            });
        }

        // A closing order from the History tab: into the Trade tab's builder (asking first if an order is being built
        // there), then shown.
        private async Task LoadIntoTradeTab(System.Collections.Generic.List<QuantOrderLeg> legs, string sNote)
        {
            if (legs == null || legs.Count == 0) return;
            if (_tradeBuilder != null && !_tradeBuilder.IsDisposed && _tradeBuilder.HasLegs
                && await MessageBox.ShowAsync("Replace the order being built on the Trade tab with this closing order?",
                    "Enter Closing Order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            _lastSymbol = legs[0].Underlying;
            if (tabControl1.SelectedTab != tabTrade) tabControl1.SelectedTab = tabTrade;   // creates the builder on the first visit
            else await ShowTradeTab();
            await _tradeBuilder.LoadOrderAsync(legs);
            if (!String.IsNullOrEmpty(sNote)) Application.Update(this, () => AlertBox.Show(sNote));
        }

        // Trade tab: the Build New Trade form embedded (borderless), created on first visit with the last viewed symbol.
        // Later visits switch it to the current symbol only while no order is being built there.
        private QuantTradeBuilder _tradeBuilder;

        private async Task ShowTradeTab()
        {
            if (_tradeBuilder == null || _tradeBuilder.IsDisposed)
            {
                _tradeBuilder = new QuantTradeBuilder(_lastSymbol);
                _tradeBuilder.TopLevel = false;
                _tradeBuilder.FormBorderStyle = FormBorderStyle.None;
                _tradeBuilder.Dock = DockStyle.Fill;
                HookBuilder(_tradeBuilder);
                tabTrade.Controls.Add(_tradeBuilder);
                _tradeBuilder.Show();   // its Load loads the symbol
                return;
            }
            await _tradeBuilder.FollowSymbolAsync(_lastSymbol);
        }

        // A snapshot so the panel is never empty; live pushes take over from there.
        private async Task LoadQuote()
        {
            if (_symbol == "") return;
            string sSymbol = _symbol;
            QuantQuoteResponse r = await Quant.GetQuotes(sSymbol);
            // Wisej has already answered the click by now: Application.Update pushes the change to the browser at once.
            Application.Update(this, () =>
            {
                if (IsDisposed || sSymbol != _symbol) return;   // the user picked another symbol meanwhile
                QuantQuote q = r.Quotes == null ? null : r.Quotes.FirstOrDefault();
                if (!String.IsNullOrEmpty(r.Error) || q == null)
                {
                    string sErr = String.IsNullOrEmpty(r.Error) ? "No quote returned." : r.Error;
                    htmlQuote.Html = "<div style='padding:10px;color:#c0392b'>" + WebUtility.HtmlEncode(sErr) + "</div>";
                    return;
                }
                htmlQuote.Html = QuoteHtml(q, "snapshot");
            });
        }

        private string QuoteHtml(QuantQuote q, string sVia)
        {
            double? last = q.Last ?? q.Mark;
            string sColor = (q.Change ?? 0) >= 0 ? "#1e8e3e" : "#d93025";
            string sChange = q.Change.HasValue
                ? (q.Change.Value >= 0 ? "+" : "") + q.Change.Value.ToString("0.00", CultureInfo.InvariantCulture)
                  + " (" + (q.ChangePercent.Value >= 0 ? "+" : "") + q.ChangePercent.Value.ToString("0.00", CultureInfo.InvariantCulture) + "%)"
                : "";
            string sUpdated = q.UpdatedAt.HasValue ? q.UpdatedAt.Value.ToLocalTime().ToString("g") : "";

            return "<div style='font-family:sans-serif;padding:10px'>"
                + "<div style='font-size:28px;font-weight:bold'>" + WebUtility.HtmlEncode(q.Symbol) + "</div>"
                + "<div style='font-size:36px'>" + Px(last)
                + " <span style='font-size:20px;color:" + sColor + "'>" + sChange + "</span></div>"
                + ClosedDayHtml(q)
                + "<table style='margin-top:12px;font-size:15px;border-spacing:16px 4px'>"
                + Row("Bid", Px(q.Bid) + Size(q.BidSize), "Ask", Px(q.Ask) + Size(q.AskSize))
                + Row("Open", Px(q.Open), "Prev Close", Px(q.PrevClose))
                + Row("Day High", Px(q.DayHigh), "Day Low", Px(q.DayLow))
                + Row("Volume", q.Volume.HasValue ? q.Volume.Value.ToString("N0", CultureInfo.InvariantCulture) : "-", "Updated", sUpdated)
                + "</table>"
                + "<div style='margin-top:10px;color:#888;font-size:12px'>Source: TastyTrade via BBP.CORE.API (" + sVia + ")<br>"
                + "Stream: " + WebUtility.HtmlEncode(QuantStream.Status) + "</div>"
                + "</div>";
        }

        private static string Px(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "-";
        }

        private static string Size(double? d)
        {
            return d.HasValue ? " <span style='color:#888'>x " + d.Value.ToString("0", CultureInfo.InvariantCulture) + "</span>" : "";
        }

        private static string Row(string k1, string v1, string k2, string v2)
        {
            return "<tr><td style='color:#888'>" + k1 + "</td><td>" + v1 + "</td>"
                + "<td style='color:#888'>" + k2 + "</td><td>" + v2 + "</td></tr>";
        }
    }
}
