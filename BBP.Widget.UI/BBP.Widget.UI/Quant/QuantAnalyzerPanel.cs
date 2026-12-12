using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Analyze tab (TOS "Risk Profile" style) for one underlying:
    //   - P&L chart: blue = at the first expiration among the included orders, purple = halfway there from now.
    //   - Price slices: P&L and position Greeks if the underlying moves +10% / 0% / -10%.
    //   - Positions: the user's simulated orders (QuantOrderGrid in MultiOrder mode), saved per symbol in
    //     brokerage.AnalysisOrder. Edits and deletes are saved as they happen; expired orders are dropped by the API.
    // Every leg is valued from its live mid, so the analysis is always on fresh quotes.
    public partial class QuantAnalyzerPanel : UserControl
    {
        private string _symbol = "";
        private double? _price;
        private int _loadVersion;
        private bool _dirty;
        private IDisposable _undStream;
        private QuantQuoteBatcher _undBatcher;
        private readonly HashSet<QuantAnalysisOrder> _saving = new HashSet<QuantAnalysisOrder>();
        private readonly HashSet<QuantAnalysisOrder> _resave = new HashSet<QuantAnalysisOrder>();
        private readonly HashSet<string> _liveExcluded = new HashSet<string>(StringComparer.Ordinal);
        private string _liveError = "";
        private Task<QuantAccessResponse> _access;   // asked once per panel

        // TIMM (orange line): the latest market snapshot, what it was asked for, and when.
        private QuantTimm _timm;
        private string _timmKey = "", _timmLoadingKey = "", _timmError = "", _timmShownKey = "";
        private DateTime _timmAtUtc = DateTime.MinValue;
        private static readonly TimeSpan TimmRefresh = TimeSpan.FromSeconds(30);   // under the feed's 60 s lease, so its quotes stay subscribed
        private static readonly TimeSpan TimmRetry = TimeSpan.FromSeconds(10);

        // Redraw pacing: quote ticks only set _quotesMoved, drawn once a minute.
        private bool _quotesMoved, _waiting = true;
        private DateTime _drawnUtc = DateTime.MinValue;
        private Tuple<QuantAnalyzerMath, double, DateTime> _timmArgs;   // what the last chart asked TIMM for
        private static readonly TimeSpan QuoteRedraw = TimeSpan.FromSeconds(60);
        private const string TimmColor = "#f28c28";

        private const double DefaultVol = 0.30;
        private static readonly double[] Slices = { 0.10, 0.0, -0.10 };
        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);

        public QuantAnalyzerPanel()
        {
            InitializeComponent();
            cboRange.Items.AddRange(new object[] { "5%", "10%", "15%", "25%", "50%", "100%", AllStrikes });
            cboRange.SelectedIndex = 2;
            txtRate.Text = "3.75";
            txtDiv.Text = "0";
            orderGrid.MultiOrder = true;
            orderGrid.OrderEdited += o => { var t = SaveOrder(o); };
            orderGrid.OrderRemoved += o => { var t = DeleteOrder(o); };
            orderGrid.EditAsOrderRequested += o => OpenBuilder(o.Legs);
            orderGrid.SendAsOrderRequested += o => OpenBuilder(o.Legs, fPreview: true);
            orderGrid.QuotesUpdated += () => _quotesMoved = true;
            foreach (double d in Slices) gridSlices.Rows.Add(SliceLabel(d));
            this.Disposed += (s, e) => StopStream();
            Recalc();
        }

        public string Symbol { get { return _symbol; } }

        // Raised when a Build New Trade window opened from here is about to show (so the host can hook it too).
        public event Action<QuantTradeBuilder> BuilderOpened;

        // Raised when the panel switches to another symbol (so the other Quant tabs can follow it).
        public event Action<string> SymbolLoaded;

        // Shows the analysis for sSymbol (does nothing if it's already showing it).
        public async Task SetSymbolAsync(string sSymbol)
        {
            sSymbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            if (sSymbol == "" || sSymbol == _symbol) return;
            await LoadSymbol(sSymbol);
        }

        // Reloads the positions (e.g. after Build New Trade added one) if sSymbol is the one being shown.
        public async Task ReloadAsync(string sSymbol)
        {
            if (string.Equals(sSymbol, _symbol, StringComparison.OrdinalIgnoreCase)) await LoadSymbol(_symbol);
            else await LoadSymbol(sSymbol);
        }

        // ---------------- loading ----------------

        private async void btnGo_Click(object sender, EventArgs e)
        {
            await LoadSymbol(txtSymbol.Text);
        }

        private async void txtSymbol_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) await LoadSymbol(txtSymbol.Text);
        }

        private async Task LoadSymbol(string sSymbol)
        {
            sSymbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            if (sSymbol == "") return;
            int nVersion = ++_loadVersion;
            bool fNewSymbol = sSymbol != _symbol;
            _symbol = sSymbol;
            txtSymbol.Text = sSymbol;
            if (fNewSymbol && SymbolLoaded != null) SymbolLoaded(sSymbol);
            if (fNewSymbol)
            {
                _price = null;
                _timm = null;
                _timmKey = _timmLoadingKey = _timmError = _timmShownKey = "";
                _timmArgs = null;
                StopStream();
                htmlUnderlying.Html = "";
                orderGrid.ChainSource = null;
                orderGrid.SetOrders(new QuantAnalysisOrder[0]);
                Recalc();
            }
            lblPositions.Text = "Loading " + sSymbol + "...";

            Task<QuantQuoteResponse> tQuote = Quant.GetQuotes(sSymbol);
            Task<QuantAnalysisResponse> tOrders = Quant.GetAnalysis(sSymbol);
            Task<QuantOptionChainResponse> tChain = fNewSymbol || orderGrid.ChainSource == null
                ? Quant.GetOptionChain(sSymbol, "") : Task.FromResult<QuantOptionChainResponse>(null);
            // Live broker positions are only for users allowed to see them; everyone else doesn't get the checkbox.
            if (_access == null) _access = Quant.GetAccess();
            QuantAccessResponse access = await _access;
            if (!string.IsNullOrEmpty(access.Error)) _access = null;   // ask again next time
            if (nVersion != _loadVersion) return;
            bool fLiveAllowed = access.LivePositions;
            Task<QuantAnalysisResponse> tLive = fLiveAllowed && chkLive.Checked
                ? Quant.GetLivePositions(sSymbol) : Task.FromResult<QuantAnalysisResponse>(null);
            Task<QuantMarketMetricsResponse> tMetrics = fNewSymbol
                ? Quant.GetMarketMetrics(sSymbol) : Task.FromResult<QuantMarketMetricsResponse>(null);
            await Task.WhenAll(tQuote, tOrders, tChain, tLive, tMetrics);
            if (nVersion != _loadVersion) return;

            QuantQuote u = tQuote.Result.Quotes == null ? null : tQuote.Result.Quotes.FirstOrDefault();
            QuantAnalysisResponse r = tOrders.Result;
            QuantOptionChainResponse chain = tChain.Result;
            QuantAnalysisResponse live = tLive.Result;
            QuantMarketMetricsResponse metrics = tMetrics.Result;

            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                if (u != null) ShowUnderlying(u);
                if (_undStream == null)
                {
                    _undBatcher = new QuantQuoteBatcher(this, list => { foreach (var q in list) ShowUnderlying(q); });
                    _undStream = QuantStream.Subscribe(new[] { sSymbol }, _undBatcher.Add);
                }
                if (chain != null && string.IsNullOrEmpty(chain.Error) && chain.Expirations.Count > 0)
                    orderGrid.ChainSource = new QuantChainCache(chain) { ShowWeeklies = true };
                if (metrics != null) ShowDividend(metrics);
                if (!fLiveAllowed && chkLive.Visible)
                {
                    chkLive.Checked = false;
                    chkLive.Visible = false;
                }
                else if (fLiveAllowed && !chkLive.Visible) chkLive.Visible = true;

                if (!string.IsNullOrEmpty(r.Error))
                {
                    lblPositions.Text = "Positions: " + r.Error;
                    return;
                }
                _saving.Clear();
                _resave.Clear();
                orderGrid.SetOrders(r.Orders);
                ApplyLive(live);
                ShowPositionsLabel();
                if (r.ExpiredRemoved > 0)
                    AlertBox.Show(r.ExpiredRemoved + " expired " + (r.ExpiredRemoved == 1 ? "order was" : "orders were") + " removed from the " + sSymbol + " analysis.");
                _dirty = true;
            });
        }

        private void ShowUnderlying(QuantQuote q)
        {
            if (q == null || q.Symbol != _symbol) return;
            double? last = q.Last ?? q.Mark;
            if (last.HasValue)
            {
                if (!_price.HasValue) _dirty = true;   // the first price draws at once; later ones wait (see timerRecalc_Tick)
                else _quotesMoved = true;
                _price = last;
            }
            string sColor = (q.Change ?? 0) >= 0 ? "#1e8e3e" : "#d93025";
            string sChange = q.Change.HasValue && q.ChangePercent.HasValue
                ? (q.Change.Value >= 0 ? "+" : "") + q.Change.Value.ToString("0.00", CultureInfo.InvariantCulture)
                  + " (" + (q.ChangePercent.Value >= 0 ? "+" : "") + q.ChangePercent.Value.ToString("0.00", CultureInfo.InvariantCulture) + "%)"
                : "";
            htmlUnderlying.Html = "<div style='font-family:sans-serif;white-space:nowrap;padding-top:6px'>"
                + "<b style='font-size:18px'>" + WebUtility.HtmlEncode(q.Symbol) + "</b>&nbsp;&nbsp;"
                + "<span style='font-size:18px'>" + Px(last) + "</span>&nbsp;&nbsp;"
                + "<span style='color:" + sColor + "'>" + sChange + "</span></div>";
        }

        private void ShowPositionsLabel()
        {
            var sims = orderGrid.Orders.Where(o => !o.IsLive).ToList();
            var live = orderGrid.Orders.Where(o => o.IsLive).ToList();
            int nOff = orderGrid.Orders.Count(o => !o.Included);
            var parts = new List<string>();
            if (chkLive.Checked)
                parts.Add(_liveError != "" ? "Live: " + _liveError
                    : "Live: " + live.Count + " position" + (live.Count == 1 ? "" : "s"));
            parts.Add(sims.Count == 0 ? "Simulated: none yet (Build New Trade, then Add to Analysis)"
                : "Simulated: " + sims.Count + " order" + (sims.Count == 1 ? "" : "s"));
            string s = string.Join("   |   ", parts) + (nOff > 0 ? "   (" + nOff + " left out)" : "");
            if (orderGrid.Orders.Count > 0) s += ".  Untick a position to leave it out of the totals; right-click it to send it as an order, edit, duplicate or delete it.";
            lblPositions.Text = s;
        }

        // Dividend yield from TastyTrade's market metrics; the box stays editable.
        private void ShowDividend(QuantMarketMetricsResponse m)
        {
            if (!string.IsNullOrEmpty(m.Error) || m.Symbol != _symbol) return;
            txtDiv.Text = ((m.DividendYield ?? 0) * 100).ToString("0.##", CultureInfo.InvariantCulture);
            txtDiv.ToolTipText = "Dividend yield of " + m.Symbol + " from TastyTrade" + (m.IvRank.HasValue
                ? " (IV rank " + m.IvRank.Value.ToString("0", CultureInfo.InvariantCulture) + ")" : "") + "; you can type over it.";
        }

        // ---------------- live positions ----------------

        // Shows the live (broker) positions from a GetLivePositions response (null = not loaded / hidden).
        // Include choices made on live positions are kept for the session (they aren't saved anywhere).
        private void ApplyLive(QuantAnalysisResponse live)
        {
            _liveError = "";
            var list = new List<QuantAnalysisOrder>();
            if (live != null && chkLive.Checked)
            {
                if (!string.IsNullOrEmpty(live.Error)) _liveError = live.Error;
                else
                {
                    foreach (var o in live.Orders) o.Included = !_liveExcluded.Contains(o.Id);
                    list = live.Orders;
                }
            }
            orderGrid.SetLiveOrders(list);
            _dirty = true;
        }

        private async void chkLive_CheckedChanged(object sender, EventArgs e)
        {
            if (_symbol == "") return;
            if (!chkLive.Checked)
            {
                ApplyLive(null);
                ShowPositionsLabel();
                return;
            }
            int nVersion = _loadVersion;
            string sSymbol = _symbol;
            lblPositions.Text = "Loading live positions for " + sSymbol + "...";
            QuantAnalysisResponse live = await Quant.GetLivePositions(sSymbol);
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion || !chkLive.Checked) return;
                ApplyLive(live);
                ShowPositionsLabel();
            });
        }

        // ---------------- saving ----------------

        // Saves an order (one save in flight per order; a change made meanwhile is saved right after).
        // Live positions aren't stored: only their Include choice is remembered for the session.
        private async Task SaveOrder(QuantAnalysisOrder o)
        {
            _dirty = true;
            ShowPositionsLabel();
            if (o.IsLive)
            {
                if (o.Included) _liveExcluded.Remove(o.Id); else _liveExcluded.Add(o.Id);
                return;
            }
            if (_saving.Contains(o)) { _resave.Add(o); return; }
            _saving.Add(o);
            int nVersion = _loadVersion;
            QuantAnalysisResponse r;
            do
            {
                _resave.Remove(o);
                var copy = new QuantAnalysisOrder
                {
                    Id = o.Id, Underlying = _symbol, Source = o.Source, Included = o.Included, SortOrder = o.SortOrder,
                    Legs = o.Legs.Select(l => l.Clone()).ToList(),
                };
                r = await Quant.SaveAnalysisOrder(copy);
                if (nVersion != _loadVersion) return;
                if (string.IsNullOrEmpty(r.Error) && o.Id == "") o.Id = r.SavedId;
            } while (string.IsNullOrEmpty(r.Error) && _resave.Contains(o) && orderGrid.Orders.Contains(o));
            _saving.Remove(o);

            QuantAnalysisResponse final = r;
            bool fGone = !orderGrid.Orders.Contains(o);
            if (string.IsNullOrEmpty(final.Error) && fGone && o.Id != "") await Quant.DeleteAnalysisOrder(_symbol, o.Id);   // deleted while saving
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                if (!string.IsNullOrEmpty(final.Error))
                {
                    AlertBox.Show("Could not save the order: " + final.Error, MessageBoxIcon.Warning);
                    var t = LoadSymbol(_symbol);   // show what's actually stored
                }
            });
        }

        private async Task DeleteOrder(QuantAnalysisOrder o)
        {
            _dirty = true;
            ShowPositionsLabel();
            if (o.Id == "" || _saving.Contains(o)) return;   // never saved, or SaveOrder deletes it when done
            int nVersion = _loadVersion;
            QuantAnalysisResponse r = await Quant.DeleteAnalysisOrder(_symbol, o.Id);
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                if (!string.IsNullOrEmpty(r.Error)) AlertBox.Show("Could not delete the order: " + r.Error, MessageBoxIcon.Warning);
            });
        }

        // ---------------- Build New Trade ----------------

        private void btnNewOrder_Click(object sender, EventArgs e)
        {
            OpenBuilder(null);
        }

        // fPreview: Send as Order - opens the order ready to go and shows the Submit preview once it's priced.
        private void OpenBuilder(IEnumerable<QuantOrderLeg> legs, bool fPreview = false)
        {
            if (_symbol == "") { AlertBox.Show("Pick a symbol first."); return; }
            var b = legs == null ? new QuantTradeBuilder(_symbol) : new QuantTradeBuilder(_symbol, legs);
            if (fPreview) b.PreviewWhenPriced();
            b.AddedToAnalysis += sUnderlying => { var t = ReloadAsync(sUnderlying); };
            if (BuilderOpened != null) BuilderOpened(b);
            b.Show();
        }

        // ---------------- analysis ----------------

        private void timerRecalc_Tick(object sender, EventArgs e)
        {
            // Price and quote ticks redraw at most once a minute (redrawing every second made the chart's tooltip
            // blink); anything else - positions, range, rate, resize, a TIMM snapshot - redraws on the next tick.
            // While legs are still waiting for their first quotes, ticks count at once.
            if (_timmArgs != null) EnsureTimm(_timmArgs.Item1, _timmArgs.Item2, _timmArgs.Item3);   // keeps the snapshot (and its feed lease) fresh between redraws
            bool fQuotes = _quotesMoved && (_waiting || DateTime.UtcNow - _drawnUtc >= QuoteRedraw);
            if (!_dirty && !fQuotes) return;
            _dirty = _quotesMoved = false;
            _drawnUtc = DateTime.UtcNow;
            Recalc();
        }

        private void htmlChart_Resize(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void cboRange_SelectedIndexChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void txtDiv_TextChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private void txtRate_TextChanged(object sender, EventArgs e)
        {
            _dirty = true;
        }

        private double Rate()
        {
            double d;
            return double.TryParse(txtRate.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 0 && d < 50 ? d / 100.0 : 0.0375;
        }

        private const string AllStrikes = "All strikes";

        private double RangePct()
        {
            double d;
            if (cboRange.SelectedIndex == cboRange.Items.Count - 1) return AllStrikesPct();
            string s = Convert.ToString(cboRange.SelectedItem) ?? "15%";
            return double.TryParse(s.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d / 100.0 : 0.15;
        }

        // "All strikes": wide enough to reach the farthest strike from today's price - among the positions' legs and
        // the chain's loaded strikes - plus 10%, rounded up to 10% (e.g. AGQ at 35 with a 350 call: 1000%).
        private double AllStrikesPct()
        {
            if (!_price.HasValue || _price.Value <= 0) return 1.0;
            double s0 = _price.Value, far = 0;
            foreach (var l in orderGrid.Orders.SelectMany(o => o.Legs)) far = Math.Max(far, Math.Abs((double)l.Strike / s0 - 1));
            var chain = orderGrid.ChainSource;
            if (chain != null)
                foreach (var x in chain.ExpirationChoices())
                {
                    var loaded = chain.Cached(x.Key);
                    if (loaded == null || loaded.Strikes.Count == 0) continue;
                    far = Math.Max(far, (double)loaded.Strikes[loaded.Strikes.Count - 1].Strike / s0 - 1);
                    far = Math.Max(far, 1 - (double)loaded.Strikes[0].Strike / s0);
                }
            double pct = Math.Ceiling(far * 1.1 * 10) / 10;   // +10% margin, in 10% steps
            return Math.Max(0.1, pct);
        }

        // Keeps the "All strikes (N%)" item's label in step with what it currently means.
        private void UpdateAllStrikesLabel()
        {
            int i = cboRange.Items.Count - 1;
            string s = AllStrikes + (_price.HasValue ? " (" + (AllStrikesPct() * 100).ToString("0", CultureInfo.InvariantCulture) + "%)" : "");
            if (Convert.ToString(cboRange.Items[i]) == s) return;
            int nSel = cboRange.SelectedIndex;
            cboRange.Items[i] = s;
            if (cboRange.SelectedIndex != nSel) cboRange.SelectedIndex = nSel;   // replacing the item mustn't lose the choice
        }

        // Builds the legs to analyze from the included orders and their live quotes; counts legs still without a mid.
        private double DividendYield()
        {
            double d;
            return double.TryParse(txtDiv.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d >= 0 && d < 50 ? d / 100.0 : 0;
        }

        // Builds the legs to analyze from the included orders and their live quotes; counts legs still without a mid.
        // Each leg's volatility is solved from its own mid with its own model (American / European), so the model
        // agrees with the market today; the streamed IV (computed by the feed with its own assumptions) is only a
        // fallback, and 30% after that.
        private QuantAnalyzerMath BuildMath(DateTime nowUtc, out int nWaiting)
        {
            nWaiting = 0;
            double r = Rate(), dq = DividendYield();
            var inputs = new List<QuantAnalyzerMath.LegInput>();
            foreach (var o in orderGrid.Orders.Where(x => x.Included))
            {
                foreach (var l in o.Legs)
                {
                    QuantQuote q = orderGrid.QuoteFor(l);
                    double? mid = q == null ? null : q.Mark ?? q.Mid;
                    if (!mid.HasValue) { nWaiting++; continue; }
                    DateTime expUtc = QuantOptionPricing.ExpirationCloseUtc(l.Expiration);
                    if (expUtc == DateTime.MinValue) continue;
                    double t = Math.Max(0, (expUtc - nowUtc).TotalDays / 365.0);
                    bool fAmerican = !QuantOptionPricing.IsEuropean(l.Root) && !QuantOptionPricing.IsEuropean(l.Underlying);
                    double? vol = _price.HasValue
                        ? QuantOptionPricing.ImpliedVol(fAmerican, l.OptionType == QuantOrderLeg.Call, _price.Value, (double)l.Strike, t, r, dq, mid.Value)
                        : null;
                    if (!vol.HasValue && q.ImpliedVolatility.HasValue && q.ImpliedVolatility.Value > 0.001) vol = q.ImpliedVolatility;
                    // Live positions: P&L from what was actually paid / received; simulated ones: from today's mid.
                    double basis = o.IsLive && l.OpenPrice.HasValue ? l.OpenPrice.Value : mid.Value;
                    inputs.Add(new QuantAnalyzerMath.LegInput { Leg = l, American = fAmerican, Basis = basis, Vol = vol ?? DefaultVol, ExpiryUtc = expUtc });
                }
            }
            return new QuantAnalyzerMath(inputs, r, dq);
        }

        private void Recalc()
        {
            UpdateAllStrikesLabel();
            DateTime now = DateTime.UtcNow;
            int nWaiting;
            QuantAnalyzerMath m = BuildMath(now, out nWaiting);
            _waiting = nWaiting > 0 || !_price.HasValue || m.IsEmpty;
            if (!_price.HasValue || m.IsEmpty)
            {
                _timmArgs = null;
                string sMsg = _symbol == "" ? "Pick a symbol."
                    : !_price.HasValue ? "Waiting for the " + _symbol + " price..."
                    : nWaiting > 0 ? "Waiting for option quotes..."
                    : orderGrid.Orders.Count == 0 ? "No positions to analyze: use Build New Trade, then Add to Analysis."
                    : "No orders included: tick the On box of an order to include it.";
                htmlChart.Html = "<div style='font-family:sans-serif;color:#888;padding:40px;text-align:center'>" + WebUtility.HtmlEncode(sMsg) + "</div>";
                foreach (DataGridViewRow row in gridSlices.Rows)
                    for (int c = 1; c < gridSlices.Columns.Count; c++) row.Cells[c].Value = "";
                return;
            }

            double s0 = _price.Value;
            DateTime expUtc = m.FirstExpiryUtc;
            DateTime midUtc = expUtc > now ? now + TimeSpan.FromTicks((expUtc - now).Ticks / 2) : now;
            _timmArgs = Tuple.Create(m, s0, expUtc);
            EnsureTimm(m, s0, expUtc);

            htmlChart.Html = ChartSvg(m, s0, now, expUtc, midUtc, nWaiting);

            for (int i = 0; i < Slices.Length; i++)
            {
                double s = s0 * (1 + Slices[i]);
                QuantAnalyzerMath.Greeks g = m.GreeksAt(s, now);
                DataGridViewRow row = gridSlices.Rows[i];
                row.Cells[colSlice.Index].Value = SliceLabel(Slices[i]);
                row.Cells[colPrice.Index].Value = s.ToString("#,##0.00", CultureInfo.InvariantCulture);
                SetMoney(row.Cells[colPnlNow.Index], m.PnL(s, now));
                SetMoney(row.Cells[colPnlMid.Index], m.PnL(s, midUtc));
                SetMoney(row.Cells[colPnlExp.Index], m.PnL(s, expUtc));
                double? timm = m.PnLTimm(_timm, s, expUtc);
                if (timm.HasValue) SetMoney(row.Cells[colTimmExp.Index], timm.Value);
                else
                {
                    row.Cells[colTimmExp.Index].Value = _timmError != "" ? "n/a" : "...";
                    row.Cells[colTimmExp.Index].Style.ForeColor = Color.Gray;
                }
                row.Cells[colDelta.Index].Value = g.Delta.ToString("#,##0.00", CultureInfo.InvariantCulture);
                row.Cells[colGamma.Index].Value = g.Gamma.ToString("#,##0.000", CultureInfo.InvariantCulture);
                row.Cells[colTheta.Index].Value = g.Theta.ToString("#,##0.00", CultureInfo.InvariantCulture);
                row.Cells[colVega.Index].Value = g.Vega.ToString("#,##0.00", CultureInfo.InvariantCulture);
            }
        }

        // ---------------- TIMM ----------------

        // Asks the API for a TIMM snapshot when the legs still running at expUtc need a different one (other times left
        // or strikes), or the one held is over a minute old. One request at a time; the chart redraws when it lands.
        // Strikes: today's equivalents of the legs' strikes across the chart's price range (K x S0 / S).
        private void EnsureTimm(QuantAnalyzerMath m, double s0, DateTime expUtc)
        {
            List<double> days = m.DaysLeftAt(expUtc);
            if (days.Count == 0) return;   // everything expires then: TIMM is intrinsic only, no snapshot needed
            List<double> strikes = m.StrikesLeftAt(expUtc);
            double range = RangePct();
            double xMin = Math.Max(s0 * 0.001, s0 * (1 - range)), xMax = s0 * (1 + range);
            double loR = Math.Max(0.25, Math.Floor(strikes.Min() / xMax * 20) / 20);
            double hiR = Math.Min(4.0, Math.Ceiling(strikes.Max() / xMin * 20) / 20);
            var dayKeys = days.Select(d => (int)Math.Round(d)).Distinct().OrderBy(d => d).ToList();
            string sKey = _symbol + "|" + string.Join(",", dayKeys) + "|" + F(loR) + "|" + F(hiR) + "|" + string.Join(",", m.CarryDatesAt(expUtc));
            bool fStale = sKey != _timmKey || DateTime.UtcNow - _timmAtUtc > (_timmError != "" ? TimmRetry : TimmRefresh);
            if (!fStale || _timmLoadingKey != "") return;

            _timmLoadingKey = sKey;
            var req = new QuantTimmRequest
            {
                Underlying = _symbol, Days = days.Distinct().ToList(),
                StrikeLow = loR * s0, StrikeHigh = hiR * s0,
                Focus = strikes.Distinct().ToList(),
                CarryDates = m.CarryDatesAt(expUtc),
            };
            var t = LoadTimm(req, sKey);
        }

        private async Task LoadTimm(QuantTimmRequest req, string sKey)
        {
            QuantTimmResponse r = await Quant.GetTimmSurface(req);
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                if (_timmLoadingKey == sKey) _timmLoadingKey = "";
                if (req.Underlying != _symbol) return;   // switched symbol meanwhile
                _timmAtUtc = DateTime.UtcNow;   // a failure is retried after TimmRetry
                _timmKey = sKey;
                bool fFirst = _timm == null || _timmError != "" || sKey != _timmShownKey;
                if (!string.IsNullOrEmpty(r.Error)) _timmError = r.Error;
                else
                {
                    _timmError = "";
                    _timm = new QuantTimm(r);
                }
                // A first (or changed, or failed) snapshot draws at once; a routine refresh waits for the minute redraw.
                if (fFirst || _timmError != "") _dirty = true; else _quotesMoved = true;
                _timmShownKey = sKey;
            });
        }

        // ---------------- chart ----------------

        private string ChartSvg(QuantAnalyzerMath m, double s0, DateTime now, DateTime expUtc, DateTime midUtc, int nWaiting)
        {
            int w = Math.Max(400, htmlChart.Width - 4), h = Math.Max(220, htmlChart.Height - 4);
            const int L = 78, R = 18, T = 34, B = 30;
            double pw = w - L - R, ph = h - T - B;

            double range = RangePct();
            double xMin = Math.Max(s0 * 0.001, s0 * (1 - range)), xMax = s0 * (1 + range);   // a price can't go below 0
            const int N = 200;
            var xs = new double[N + 1];
            var yExp = new double[N + 1];
            var yMid = new double[N + 1];
            var yTimm = new double[N + 1];
            bool fTimm = true;   // every sample priced by TIMM
            for (int i = 0; i <= N; i++)
            {
                xs[i] = xMin + (xMax - xMin) * i / N;
                yExp[i] = m.PnL(xs[i], expUtc);
                yMid[i] = m.PnL(xs[i], midUtc);
                if (fTimm)
                {
                    double? v = m.PnLTimm(_timm, xs[i], expUtc);
                    if (v.HasValue) yTimm[i] = v.Value; else fTimm = false;
                }
            }
            double yMin = Math.Min(0, Math.Min(yExp.Min(), yMid.Min()));
            double yMax = Math.Max(0, Math.Max(yExp.Max(), yMid.Max()));
            if (fTimm)
            {
                yMin = Math.Min(yMin, yTimm.Min());
                yMax = Math.Max(yMax, yTimm.Max());
            }
            if (yMax - yMin < 1) { yMax += 1; yMin -= 1; }
            double pad = (yMax - yMin) * 0.08;
            yMax += pad; yMin -= pad;

            Func<double, double> X = x => L + (x - xMin) / (xMax - xMin) * pw;
            Func<double, double> Y = y => T + (yMax - y) / (yMax - yMin) * ph;

            var sb = new StringBuilder();
            sb.Append("<svg xmlns='http://www.w3.org/2000/svg' width='").Append(w).Append("' height='").Append(h)
              .Append("' style='font-family:sans-serif;font-size:11px;background:#fff'>");

            // Profit / loss shading of the expiration curve's halves.
            double y0 = Y(0);
            sb.Append("<rect x='").Append(F(L)).Append("' y='").Append(F(T)).Append("' width='").Append(F(pw)).Append("' height='").Append(F(Math.Max(0, y0 - T)))
              .Append("' fill='#f3faf5'/>");
            sb.Append("<rect x='").Append(F(L)).Append("' y='").Append(F(y0)).Append("' width='").Append(F(pw)).Append("' height='").Append(F(Math.Max(0, T + ph - y0)))
              .Append("' fill='#fdf4f3'/>");

            // Grid and axis labels.
            foreach (double v in Ticks(yMin, yMax, 6))
            {
                double y = Y(v);
                sb.Append("<line x1='").Append(F(L)).Append("' x2='").Append(F(L + pw)).Append("' y1='").Append(F(y)).Append("' y2='").Append(F(y))
                  .Append("' stroke='#e6e6e6'/>");
                sb.Append("<text x='").Append(F(L - 6)).Append("' y='").Append(F(y + 4)).Append("' text-anchor='end' fill='#666'>")
                  .Append(Money(v, fCents: false)).Append("</text>");
            }
            foreach (double v in Ticks(xMin, xMax, 8))
            {
                double x = X(v);
                sb.Append("<line x1='").Append(F(x)).Append("' x2='").Append(F(x)).Append("' y1='").Append(F(T)).Append("' y2='").Append(F(T + ph))
                  .Append("' stroke='#f0f0f0'/>");
                sb.Append("<text x='").Append(F(x)).Append("' y='").Append(F(T + ph + 16)).Append("' text-anchor='middle' fill='#666'>")
                  .Append(v.ToString("#,##0.##", CultureInfo.InvariantCulture)).Append("</text>");
            }
            sb.Append("<line x1='").Append(F(L)).Append("' x2='").Append(F(L + pw)).Append("' y1='").Append(F(y0)).Append("' y2='").Append(F(y0))
              .Append("' stroke='#888' stroke-width='1'/>");

            // Current price and the +/-10% slices.
            foreach (double d in Slices)
            {
                double x = X(s0 * (1 + d));
                if (x < L || x > L + pw) continue;
                bool fNow = d == 0;
                sb.Append("<line x1='").Append(F(x)).Append("' x2='").Append(F(x)).Append("' y1='").Append(F(T)).Append("' y2='").Append(F(T + ph))
                  .Append("' stroke='").Append(fNow ? "#333" : "#aaa").Append("' stroke-dasharray='").Append(fNow ? "5,3" : "3,4").Append("'/>");
                sb.Append("<text x='").Append(F(x + 3)).Append("' y='").Append(F(T + 12)).Append("' fill='").Append(fNow ? "#333" : "#999").Append("'>")
                  .Append(fNow ? Px(s0) : SliceLabel(d)).Append("</text>");
            }

            // The curves (TIMM on top: it's the one to believe when they disagree).
            sb.Append(Polyline(xs, yMid, X, Y, "#8e44ad"));
            sb.Append(Polyline(xs, yExp, X, Y, "#1f6feb"));
            if (fTimm) sb.Append(Polyline(xs, yTimm, X, Y, TimmColor));

            // Dots where the curves cross today's price.
            double pExpNow = m.PnL(s0, expUtc), pMidNow = m.PnL(s0, midUtc);
            double? pTimmNow = fTimm ? m.PnLTimm(_timm, s0, expUtc) : null;
            sb.Append("<circle cx='").Append(F(X(s0))).Append("' cy='").Append(F(Y(pExpNow))).Append("' r='3.5' fill='#1f6feb'/>");
            sb.Append("<circle cx='").Append(F(X(s0))).Append("' cy='").Append(F(Y(pMidNow))).Append("' r='3.5' fill='#8e44ad'/>");
            if (pTimmNow.HasValue)
                sb.Append("<circle cx='").Append(F(X(s0))).Append("' cy='").Append(F(Y(pTimmNow.Value))).Append("' r='3.5' fill='").Append(TimmColor).Append("'/>");

            // Hover: one invisible band per sample with a tooltip.
            double bw = pw / N;
            for (int i = 0; i <= N; i += 2)
            {
                sb.Append("<rect x='").Append(F(X(xs[i]) - bw)).Append("' y='").Append(F(T)).Append("' width='").Append(F(bw * 2)).Append("' height='").Append(F(ph))
                  .Append("' fill='transparent'><title>").Append(xs[i].ToString("#,##0.00", CultureInfo.InvariantCulture))
                  .Append("&#10;Exp: ").Append(Money(yExp[i], true)).Append("&#10;Mid: ").Append(Money(yMid[i], true))
                  .Append(fTimm ? "&#10;TIMM exp: " + Money(yTimm[i], true) : "").Append("</title></rect>");
            }

            // Legend and breakevens.
            sb.Append("<rect x='").Append(L + 8).Append("' y='8' width='14' height='3' fill='#1f6feb'/>");
            sb.Append("<text x='").Append(L + 26).Append("' y='13' fill='#1f6feb'>At expiration ").Append(DateLabel(expUtc))
              .Append(":  ").Append(Money(pExpNow, true)).Append("</text>");
            sb.Append("<rect x='").Append(L + 268).Append("' y='8' width='14' height='3' fill='#8e44ad'/>");
            sb.Append("<text x='").Append(L + 286).Append("' y='13' fill='#8e44ad'>Midpoint ").Append(DateLabel(midUtc))
              .Append(":  ").Append(Money(pMidNow, true)).Append("</text>");
            // TIMM legend on the second line (with why it's missing, when it is).
            string sTimm = pTimmNow.HasValue ? "TIMM at expiration " + DateLabel(expUtc) + ":  " + Money(pTimmNow.Value, true)
                : _timmError != "" ? "TIMM: " + _timmError
                : _timmLoadingKey != "" || _timm == null ? "TIMM: loading market prices..."
                : "TIMM: no market prices near these legs";
            sb.Append("<rect x='").Append(L + 8).Append("' y='22' width='14' height='3' fill='").Append(TimmColor).Append("'/>");
            sb.Append("<text x='").Append(L + 26).Append("' y='27' fill='").Append(TimmColor).Append("'><title>")
              .Append("Theoretical Implied Market Model: each leg still running at expiration is priced from today's market mids of the expirations either side of its time left, at the same moneyness, with the forward and discount rate read from put-call parity, so the market's carry (box rate), dividends, skew and event premium are kept.")
              .Append("</title>").Append(WebUtility.HtmlEncode(sTimm)).Append("</text>");

            List<double> be = QuantAnalyzerMath.Breakevens(xs, yExp);
            string sBe = be.Count == 0 ? "no breakeven in range" : "Breakevens " + string.Join(" / ", be.Select(x => x.ToString("#,##0.00", CultureInfo.InvariantCulture)));
            if (nWaiting > 0) sBe += "   (" + nWaiting + " leg" + (nWaiting == 1 ? "" : "s") + " waiting for quotes)";
            sb.Append("<text x='").Append(F(L + pw)).Append("' y='13' text-anchor='end' fill='#555'>").Append(WebUtility.HtmlEncode(sBe)).Append("</text>");
            string sModel = m.AnyAmerican && m.AnyEuropean ? "Bjerksund-Stensland (American) / Black-Scholes (European)"
                : m.AnyAmerican ? "Bjerksund-Stensland (American)" : "Black-Scholes (European)";
            sb.Append("<text x='").Append(F(L + pw)).Append("' y='27' text-anchor='end' fill='#999'>").Append(sModel)
              .Append(", IV from each leg's mid, rate ").Append((m.Rate * 100).ToString("0.##", CultureInfo.InvariantCulture)).Append("%")
              .Append(m.DividendYield > 0 ? ", div " + (m.DividendYield * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%" : "")
              .Append("</text>");

            sb.Append("</svg>");
            return sb.ToString();
        }

        private static string Polyline(double[] xs, double[] ys, Func<double, double> X, Func<double, double> Y, string sColor)
        {
            var sb = new StringBuilder("<polyline fill='none' stroke='" + sColor + "' stroke-width='2' points='");
            for (int i = 0; i < xs.Length; i++) sb.Append(F(X(xs[i]))).Append(',').Append(F(Y(ys[i]))).Append(' ');
            return sb.Append("'/>").ToString();
        }

        // About n "nice" values (1, 2, 2.5, 5 x 10^k steps) between lo and hi.
        private static IEnumerable<double> Ticks(double lo, double hi, int n)
        {
            double raw = (hi - lo) / Math.Max(1, n);
            double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double step = mag * (raw / mag <= 1 ? 1 : raw / mag <= 2 ? 2 : raw / mag <= 2.5 ? 2.5 : raw / mag <= 5 ? 5 : 10);
            for (double v = Math.Ceiling(lo / step) * step; v <= hi; v += step) yield return Math.Abs(v) < step / 1e6 ? 0 : v;
        }

        // ---------------- formatting ----------------

        private static void SetMoney(DataGridViewCell c, double d)
        {
            c.Value = Money(d, true);
            c.Style.ForeColor = d > 0.005 ? Up : d < -0.005 ? Down : Color.Empty;
        }

        private static string Money(double d, bool fCents)
        {
            string s = Math.Abs(d).ToString(fCents ? "#,##0.00" : "#,##0", CultureInfo.InvariantCulture);
            return (d < 0 ? "-$" : "$") + s;
        }

        private static string SliceLabel(double d)
        {
            return d == 0 ? "0%" : (d > 0 ? "+" : "-") + Math.Abs(d * 100).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        private static string DateLabel(DateTime utc)
        {
            DateTime et = TimeZoneInfo.ConvertTimeFromUtc(utc, QuantOptionPricing.Eastern);
            return et.ToString("dd MMM yy", CultureInfo.InvariantCulture).ToUpperInvariant();
        }

        private static string Px(double? d)
        {
            return d.HasValue ? d.Value.ToString("#,##0.00", CultureInfo.InvariantCulture) : "";
        }

        private static string F(double d)
        {
            return d.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private void StopStream()
        {
            if (_undStream != null) { _undStream.Dispose(); _undStream = null; }
            if (_undBatcher != null) { _undBatcher.Dispose(); _undBatcher = null; }
        }
    }
}
