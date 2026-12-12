using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Build New Trade: pick a symbol and an expiration, click Bid (sell) / Ask (buy) in the option chain to add legs
    // (up to 4) to the order grid at the bottom, then Submit. Submit only previews the order for now.
    // Right-click an option for Add Butterfly / Add Calendar (replaces the current order).
    // Chain, underlying and leg prices are live (QuantStream), batched into one screen update every 250 ms.
    public partial class QuantTradeBuilder : Form
    {
        private string _symbol = "";
        private QuantChainCache _cache;
        private QuantOptionExpiration _exp;
        private List<QuantOptionExpiration> _expChoices = new List<QuantOptionExpiration>();
        private double? _underlyingPrice;
        private int _loadVersion;

        private IDisposable _chainStream, _undStream;
        private QuantQuoteBatcher _chainBatcher, _undBatcher;
        private readonly Dictionary<string, Tuple<DataGridViewRow, bool>> _cellBySymbol =
            new Dictionary<string, Tuple<DataGridViewRow, bool>>(StringComparer.Ordinal);   // streamer -> (row, isCall)

        private readonly ContextMenu _chainMenu = new ContextMenu();
        private int _menuRow = -1, _menuCol = -1;

        private static readonly Color ItmBack = Color.FromArgb(0xff, 0xf6, 0xdc);
        private static readonly Color StrikeBack = Color.FromArgb(0xee, 0xf1, 0xf5);
        private static readonly Color AtmBack = Color.FromArgb(0xd6, 0xe4, 0xf5);

        public QuantTradeBuilder(string sSymbol)
        {
            InitializeComponent();
            txtSymbol.Text = (sSymbol ?? "").Trim().ToUpperInvariant();
            cboStrikes.Items.AddRange(new object[] { "10", "20", "40", "60" });
            cboStrikes.SelectedIndex = 1;

            _chainMenu.MenuItems.Add(new MenuItem("Add Butterfly", (s, e) => AddButterfly()));
            _chainMenu.MenuItems.Add(new MenuItem("Add Calendar", async (s, e) => await AddCalendar()));
            gridChain.CellContextMenuNeeded += gridChain_CellContextMenuNeeded;

            this.Disposed += (s, e) => StopChainStream(fUnderlyingToo: true);
        }

        // Edit as Order (from the Analyzer): starts with a copy of these legs.
        public QuantTradeBuilder(string sSymbol, IEnumerable<QuantOrderLeg> legs) : this(sSymbol)
        {
            if (legs != null) orderGrid.SetLegs(legs);
            orderGrid.QuotesUpdated += () =>
            {
                if (!_previewPending || orderGrid.Legs.Count == 0 || orderGrid.BuildOrder().LimitPrice <= 0) return;
                _previewPending = false;
                btnSubmit_Click(this, EventArgs.Empty);
            };
        }

        private bool _previewPending;

        // Send as Order (from the Analyzer): show the Submit preview as soon as every leg has a price.
        public void PreviewWhenPriced()
        {
            _previewPending = true;
        }

        // Add to Analysis saved the order as a simulated position on this underlying.
        public event Action<string> AddedToAnalysis;

        // Raised when the form switches to a symbol (so the other Quant tabs can follow it).
        public event Action<string> SymbolLoaded;

        private async void QuantTradeBuilder_Load(object sender, EventArgs e)
        {
            if (txtSymbol.Text != "") await LoadSymbol(txtSymbol.Text);
        }

        // ---------------- symbol ----------------

        // The Trade tab's builder follows the symbol last viewed on Home, unless an order is being built here
        // (its legs would be cleared by a symbol change).
        public async Task FollowSymbolAsync(string sSymbol)
        {
            sSymbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            if (sSymbol == "" || sSymbol == _symbol || orderGrid.Legs.Count > 0) return;
            txtSymbol.Text = sSymbol;
            await LoadSymbol(sSymbol);
        }

        public bool HasLegs
        {
            get { return orderGrid.Legs.Count > 0; }
        }

        // Replaces the order being built with these legs (e.g. a closing order from the History tab), switching to
        // their symbol first. The limit starts at the mid, as for any new order; Submit reviews it.
        public async Task LoadOrderAsync(List<QuantOrderLeg> legs)
        {
            if (legs == null || legs.Count == 0) return;
            string sSymbol = legs[0].Underlying;
            orderGrid.Clear();   // so a symbol change doesn't warn about clearing it
            if (sSymbol != _symbol)
            {
                txtSymbol.Text = sSymbol;
                await LoadSymbol(sSymbol);
            }
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                orderGrid.SetLegs(legs);
                lblStatus.Text = "Closing order loaded: check the quantity and limit, then Submit to review it.";
            });
        }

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
            _symbol = sSymbol;
            if (SymbolLoaded != null) SymbolLoaded(sSymbol);
            _cache = null;
            _exp = null;
            _underlyingPrice = null;
            orderGrid.ChainSource = null;
            StopChainStream(fUnderlyingToo: true);
            gridChain.Rows.Clear();
            cboExp.Items.Clear();
            lblStatus.Text = "Loading " + sSymbol + "...";
            htmlUnderlying.Html = "";
            if (orderGrid.Legs.Count > 0 && orderGrid.Underlying != sSymbol)
            {
                orderGrid.Clear();
                AlertBox.Show("The order was cleared: its legs were on another symbol.");
            }
            Text = "Build New Trade - " + sSymbol;

            // Underlying first: the chain is centered on its price. An index (SPX) has no REST quote, so give the
            // stream a moment to deliver one.
            QuantQuoteResponse uq = await Quant.GetQuotes(sSymbol);
            if (nVersion != _loadVersion) return;
            QuantQuote u = uq.Quotes == null ? null : uq.Quotes.FirstOrDefault();
            if (u == null)
            {
                await Task.Delay(1500);
                uq = await Quant.GetQuotes(sSymbol);
                if (nVersion != _loadVersion) return;
                u = uq.Quotes == null ? null : uq.Quotes.FirstOrDefault();
            }

            QuantOptionChainResponse chain = await Quant.GetOptionChain(sSymbol, "");
            if (nVersion != _loadVersion) return;
            QuantChainCache cache = null;
            QuantOptionExpiration first = null;
            string sError = chain.Error;
            if (String.IsNullOrEmpty(sError) && chain.Expirations.Count > 0)
            {
                cache = new QuantChainCache(chain) { ShowWeeklies = chkWeeklies.Checked };
                // The API's default may be a weekly; with weeklies hidden, start on the nearest visible one instead.
                first = DefaultExpiration(cache, chain.SelectedKey);
                try
                {
                    if (first != null) first = await cache.GetAsync(first.Key);
                }
                catch (Exception ex)
                {
                    sError = ex.Message;
                }
                if (nVersion != _loadVersion) return;
            }

            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                if (u != null) ShowUnderlying(u);
                _undBatcher = new QuantQuoteBatcher(this, list => { foreach (var q in list) ShowUnderlying(q); });
                _undStream = QuantStream.Subscribe(new[] { sSymbol }, _undBatcher.Add);

                if (cache == null || first == null || !String.IsNullOrEmpty(sError))
                {
                    lblStatus.Text = !String.IsNullOrEmpty(sError) ? sError : "No options for " + sSymbol + ".";
                    return;
                }
                _cache = cache;
                orderGrid.ChainSource = cache;
                orderGrid.RefreshDropDowns();   // legs passed in (Edit as Order) get their dropdowns
                FillExpirations(first.Key);
                ShowExpiration(first);
            });
        }

        private static QuantOptionExpiration DefaultExpiration(QuantChainCache cache, string sApiKey)
        {
            var choices = cache.ExpirationChoices();
            return choices.FirstOrDefault(x => x.Key == sApiKey)
                ?? choices.FirstOrDefault(x => x.DaysToExpiration > 0)
                ?? choices.FirstOrDefault()
                ?? cache.All.FirstOrDefault();
        }

        private void ShowUnderlying(QuantQuote q)
        {
            if (q == null || q.Symbol != _symbol) return;
            double? last = q.Last ?? q.Mark;
            if (last.HasValue) _underlyingPrice = last;
            string sColor = (q.Change ?? 0) >= 0 ? "#1e8e3e" : "#d93025";
            string sChange = q.Change.HasValue
                ? (q.Change.Value >= 0 ? "+" : "") + q.Change.Value.ToString("0.00", CultureInfo.InvariantCulture)
                  + " (" + (q.ChangePercent.Value >= 0 ? "+" : "") + q.ChangePercent.Value.ToString("0.00", CultureInfo.InvariantCulture) + "%)"
                : "";
            htmlUnderlying.Html = "<div style='font-family:sans-serif;white-space:nowrap;padding-top:4px'>"
                + "<b style='font-size:18px'>" + WebUtility.HtmlEncode(q.Symbol) + "</b>&nbsp;&nbsp;"
                + "<span style='font-size:18px'>" + P(last) + "</span>&nbsp;&nbsp;"
                + "<span style='color:" + sColor + "'>" + sChange + "</span>"
                + "<span style='color:#888'>&nbsp;&nbsp;&nbsp;Bid " + P(q.Bid) + "&nbsp;&nbsp;Ask " + P(q.Ask) + "</span></div>";
        }

        // ---------------- expirations ----------------

        private bool _fillingExp;

        private void FillExpirations(string sSelectedKey)
        {
            _fillingExp = true;
            try
            {
                _expChoices = _cache.ExpirationChoices();
                // The one being shown stays in the list even if it's a weekly and weeklies were just hidden.
                if (_expChoices.All(x => x.Key != sSelectedKey))
                {
                    var mine = _cache.All.FirstOrDefault(x => x.Key == sSelectedKey);
                    if (mine != null) _expChoices = _expChoices.Concat(new[] { mine }).OrderBy(x => x.Date, StringComparer.Ordinal).ToList();
                }
                cboExp.Items.Clear();
                int nSel = 0;
                for (int i = 0; i < _expChoices.Count; i++)
                {
                    cboExp.Items.Add(ExpLabel(_expChoices[i]));
                    if (_expChoices[i].Key == sSelectedKey) nSel = i;
                }
                if (cboExp.Items.Count > 0) cboExp.SelectedIndex = nSel;
            }
            finally
            {
                _fillingExp = false;
            }
        }

        private string ExpLabel(QuantOptionExpiration x)
        {
            DateTime d = QuantChainCache.ParseDate(x.Date);
            string sDate = d == DateTime.MinValue ? x.Date : d.ToString("dd MMM yy", CultureInfo.InvariantCulture).ToUpperInvariant();
            string s = sDate + "  (" + x.DaysToExpiration + ")";
            if (x.Root != _symbol) s += "  " + x.Root;
            if (x.ExpirationType != "" && x.ExpirationType != "Regular") s += "  " + x.ExpirationType;
            if (x.SettlementType == "AM") s += "  AM";
            return s;
        }

        private void chkWeeklies_CheckedChanged(object sender, EventArgs e)
        {
            if (_cache == null) return;
            _cache.ShowWeeklies = chkWeeklies.Checked;
            FillExpirations(_exp == null ? "" : _exp.Key);
            orderGrid.RefreshDropDowns();   // the legs' Exp dropdowns follow the same filter
        }

        private async void cboExp_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_fillingExp || _cache == null) return;
            int i = cboExp.SelectedIndex;
            if (i < 0 || i >= _expChoices.Count) return;
            var choice = _expChoices[i];
            int nVersion = ++_loadVersion;
            lblStatus.Text = "Loading " + ExpLabel(choice) + "...";

            QuantOptionExpiration x = null;
            string sError = "";
            try { x = await _cache.GetAsync(choice.Key); }
            catch (Exception ex) { sError = ex.Message; }
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                if (x == null) { lblStatus.Text = sError; return; }
                ShowExpiration(x);
            });
        }

        private void cboStrikes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_exp != null) ShowExpiration(_exp);
        }

        // ---------------- chain grid ----------------

        // Shows N strikes centred on the underlying price, then streams their quotes.
        private void ShowExpiration(QuantOptionExpiration x)
        {
            _exp = x;
            StopChainStream(fUnderlyingToo: false);
            int nCount = 20;
            int.TryParse(Convert.ToString(cboStrikes.SelectedItem), out nCount);

            List<QuantOptionStrike> all = x.Strikes;
            int nAtm = all.Count / 2;
            if (_underlyingPrice.HasValue && all.Count > 0)
            {
                double p = _underlyingPrice.Value;
                nAtm = all.Select((k, i) => new { i, d = Math.Abs((double)k.Strike - p) }).OrderBy(a => a.d).First().i;
            }
            int nFrom = Math.Max(0, Math.Min(nAtm - nCount / 2, all.Count - nCount));
            List<QuantOptionStrike> shown = all.Skip(nFrom).Take(nCount).ToList();

            gridChain.Rows.Clear();
            _cellBySymbol.Clear();
            foreach (var k in shown)
            {
                int r = gridChain.Rows.Add();
                gridChain.Rows[r].Cells[colStrike.Index].Value = QuantOrderMath.Px(k.Strike);
                DataGridViewRow row = gridChain.Rows[r];
                row.Tag = k;
                row.Cells[colStrike.Index].Style.BackColor = StrikeBack;
                if (k.CallStreamerSymbol != "") _cellBySymbol[k.CallStreamerSymbol] = Tuple.Create(row, true);
                if (k.PutStreamerSymbol != "") _cellBySymbol[k.PutStreamerSymbol] = Tuple.Create(row, false);
            }
            ShadeInTheMoney();

            // Scroll so the at-the-money strike is in view, and mark it.
            int nAtmRow = shown.FindIndex(k => k == all.ElementAtOrDefault(nAtm));
            if (nAtmRow >= 0 && gridChain.Rows.Count > 0)
            {
                gridChain.Rows[nAtmRow].Cells[colStrike.Index].Style.BackColor = AtmBack;
                gridChain.ScrollRowIntoView(nAtmRow);
            }

            lblStatus.Text = shown.Count + " of " + all.Count + " strikes.  Click a Bid to sell, an Ask to buy; right-click for spreads.";
            var t = StreamChain(shown);
        }

        private async Task StreamChain(List<QuantOptionStrike> shown)
        {
            int nVersion = _loadVersion;
            string[] symbols = shown.SelectMany(k => new[] { k.CallStreamerSymbol, k.PutStreamerSymbol }).Where(s => s != "").ToArray();
            if (symbols.Length == 0) return;

            // Snapshot in chunks (the API takes 100 symbols per call), then live updates.
            var snap = new List<QuantQuote>();
            for (int i = 0; i < symbols.Length; i += 100)
            {
                QuantQuoteResponse r = await Quant.GetQuotes(symbols.Skip(i).Take(100).ToArray());
                if (r.Quotes != null) snap.AddRange(r.Quotes);
            }
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _loadVersion) return;
                ApplyChainQuotes(snap);
                _chainBatcher = new QuantQuoteBatcher(this, ApplyChainQuotes);
                _chainStream = QuantStream.Subscribe(symbols, _chainBatcher.Add);
            });
        }

        private void ApplyChainQuotes(List<QuantQuote> quotes)
        {
            foreach (var q in quotes)
            {
                Tuple<DataGridViewRow, bool> hit;
                if (!_cellBySymbol.TryGetValue(q.Symbol, out hit)) continue;
                DataGridViewRow row = hit.Item1;
                var k = row.Tag as QuantOptionStrike;
                string sExt = k == null ? "" : P(Extrinsic(q, k.Strike, hit.Item2));
                if (hit.Item2)
                {
                    row.Cells[colCallDelta.Index].Value = D(q.Delta);
                    row.Cells[colCallIv.Index].Value = Iv(q.ImpliedVolatility);
                    row.Cells[colCallExt.Index].Value = sExt;
                    row.Cells[colCallBid.Index].Value = P(q.Bid);
                    row.Cells[colCallAsk.Index].Value = P(q.Ask);
                }
                else
                {
                    row.Cells[colPutBid.Index].Value = P(q.Bid);
                    row.Cells[colPutAsk.Index].Value = P(q.Ask);
                    row.Cells[colPutExt.Index].Value = sExt;
                    row.Cells[colPutIv.Index].Value = Iv(q.ImpliedVolatility);
                    row.Cells[colPutDelta.Index].Value = D(q.Delta);
                }
            }
        }

        // Extrinsic (time) value: the option's mark minus what it's worth if exercised now (never below zero).
        private double? Extrinsic(QuantQuote q, decimal dStrike, bool fCall)
        {
            double? mark = q.Mark ?? q.Mid;
            if (!mark.HasValue || !_underlyingPrice.HasValue) return null;
            double s = _underlyingPrice.Value, k = (double)dStrike;
            double intrinsic = Math.Max(0, fCall ? s - k : k - s);
            return Math.Max(0, mark.Value - intrinsic);
        }

        // Calls below the price and puts above it are in the money.
        private void ShadeInTheMoney()
        {
            if (!_underlyingPrice.HasValue) return;
            decimal p = (decimal)_underlyingPrice.Value;
            int[] callCols = { colCallDelta.Index, colCallIv.Index, colCallExt.Index, colCallBid.Index, colCallAsk.Index };
            int[] putCols = { colPutBid.Index, colPutAsk.Index, colPutExt.Index, colPutIv.Index, colPutDelta.Index };
            foreach (DataGridViewRow row in gridChain.Rows)
            {
                var k = row.Tag as QuantOptionStrike;
                if (k == null) continue;
                foreach (int c in callCols) row.Cells[c].Style.BackColor = k.Strike < p ? ItmBack : Color.Empty;
                foreach (int c in putCols) row.Cells[c].Style.BackColor = k.Strike > p ? ItmBack : Color.Empty;
            }
        }

        // Which option a chain cell stands for: the call side or the put side of its strike, and the side a click
        // there means (Bid = sell, anything else = buy). The strike column counts as the call.
        private bool OptionAt(int nRow, int nCol, out QuantOptionStrike k, out bool fCall, out string sSide)
        {
            k = nRow >= 0 && nRow < gridChain.Rows.Count ? gridChain.Rows[nRow].Tag as QuantOptionStrike : null;
            fCall = nCol == colCallDelta.Index || nCol == colCallIv.Index || nCol == colCallExt.Index || nCol == colCallBid.Index
                || nCol == colCallAsk.Index || nCol == colStrike.Index;
            bool fPut = nCol == colPutBid.Index || nCol == colPutAsk.Index || nCol == colPutExt.Index || nCol == colPutIv.Index || nCol == colPutDelta.Index;
            sSide = nCol == colCallBid.Index || nCol == colPutBid.Index ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
            return k != null && _exp != null && (fCall || fPut);
        }

        private QuantOrderLeg MakeLeg(QuantOptionExpiration x, QuantOptionStrike k, bool fCall, string sSide, int nQty)
        {
            var leg = new QuantOrderLeg { Side = sSide, Quantity = nQty, Underlying = _symbol };
            QuantChainCache.Apply(leg, x, k, fCall ? QuantOrderLeg.Call : QuantOrderLeg.Put);
            return leg;
        }

        private static string Opposite(string sSide)
        {
            return sSide == QuantOrderLeg.Buy ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
        }

        private void gridChain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            QuantOptionStrike k; bool fCall; string sSide;
            int c = e.ColumnIndex;
            bool fPrice = c == colCallBid.Index || c == colCallAsk.Index || c == colPutBid.Index || c == colPutAsk.Index;
            if (!fPrice || !OptionAt(e.RowIndex, c, out k, out fCall, out sSide)) return;
            orderGrid.AddLeg(MakeLeg(_exp, k, fCall, sSide, 1));
        }

        // ---------------- right-click spreads ----------------

        private void gridChain_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            QuantOptionStrike k; bool fCall; string sSide;
            if (!OptionAt(e.RowIndex, e.ColumnIndex, out k, out fCall, out sSide)) return;
            _menuRow = e.RowIndex;
            _menuCol = e.ColumnIndex;
            e.ContextMenu = _chainMenu;
        }

        // The right-clicked option becomes the body (x2); the wings take the other side, 10 points away
        // (100 when the underlying is above 1000), same expiration and type. Replaces the current order.
        private void AddButterfly()
        {
            QuantOptionStrike k; bool fCall; string sSide;
            if (!OptionAt(_menuRow, _menuCol, out k, out fCall, out sSide)) return;
            double dPrice = _underlyingPrice ?? (double)k.Strike;
            decimal w = dPrice > 1000 ? 100m : 10m;
            QuantOptionStrike lower = QuantChainCache.NearestStrike(_exp, k.Strike - w);
            QuantOptionStrike upper = QuantChainCache.NearestStrike(_exp, k.Strike + w);
            if (lower == null || upper == null || lower.Strike >= k.Strike || upper.Strike <= k.Strike)
            {
                AlertBox.Show("Not enough strikes around " + QuantOrderMath.Px(k.Strike) + " for a butterfly.", MessageBoxIcon.Warning);
                return;
            }
            orderGrid.SetLegs(new[]
            {
                MakeLeg(_exp, lower, fCall, Opposite(sSide), 1),
                MakeLeg(_exp, k, fCall, sSide, 2),
                MakeLeg(_exp, upper, fCall, Opposite(sSide), 1),
            });
            if (lower.Strike != k.Strike - w || upper.Strike != k.Strike + w)
                AlertBox.Show("No strike exactly " + QuantOrderMath.Px(w) + " points away: used the nearest ones.");
        }

        // The right-clicked option, plus the other side of the same strike and type about one year further out.
        // Replaces the current order.
        private async Task AddCalendar()
        {
            QuantOptionStrike k; bool fCall; string sSide;
            if (!OptionAt(_menuRow, _menuCol, out k, out fCall, out sSide) || _cache == null) return;
            QuantOptionExpiration near = _exp;
            QuantOptionExpiration farChoice = _cache.Nearest(QuantChainCache.ParseDate(near.Date).AddYears(1), near.Key);
            if (farChoice == null || string.CompareOrdinal(farChoice.Date, near.Date) <= 0)
            {
                AlertBox.Show("No later expiration to make a calendar with.", MessageBoxIcon.Warning);
                return;
            }
            lblStatus.Text = "Loading " + ExpLabel(farChoice) + "...";
            QuantOptionExpiration far;
            try
            {
                far = await _cache.GetAsync(farChoice.Key);
            }
            catch (Exception ex)
            {
                Application.Update(this, () => AlertBox.Show(ex.Message, MessageBoxIcon.Warning));
                return;
            }
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                QuantOptionStrike kFar = QuantChainCache.NearestStrike(far, k.Strike);
                if (kFar == null) { AlertBox.Show("No strikes in " + ExpLabel(far) + ".", MessageBoxIcon.Warning); return; }
                orderGrid.SetLegs(new[]
                {
                    MakeLeg(near, k, fCall, sSide, 1),
                    MakeLeg(far, kFar, fCall, Opposite(sSide), 1),
                });
                lblStatus.Text = "Calendar: " + ExpLabel(near) + " / " + ExpLabel(far)
                    + (kFar.Strike != k.Strike ? "  (no " + QuantOrderMath.Px(k.Strike) + " strike there: used " + QuantOrderMath.Px(kFar.Strike) + ")" : "");
            });
        }

        // ---------------- order buttons ----------------

        private void btnClear_Click(object sender, EventArgs e)
        {
            orderGrid.Clear();
        }

        // Saves the order as a simulated position for the Analyzer (the window stays open).
        private async void btnAddToAnalysis_Click(object sender, EventArgs e)
        {
            var legs = orderGrid.Legs.Select(l => l.Clone()).ToList();
            if (legs.Count == 0) { AlertBox.Show("Add at least one leg: click a Bid or Ask in the chain."); return; }
            string sUnderlying = legs[0].Underlying;
            btnAddToAnalysis.Enabled = false;
            QuantAnalysisResponse r = await Quant.SaveAnalysisOrder(new QuantAnalysisOrder { Underlying = sUnderlying, Legs = legs });
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                btnAddToAnalysis.Enabled = true;
                if (!String.IsNullOrEmpty(r.Error)) { AlertBox.Show("Could not add it: " + r.Error, MessageBoxIcon.Warning); return; }
                AlertBox.Show("Added to the " + sUnderlying + " analysis (" + r.Orders.Count + " order" + (r.Orders.Count == 1 ? "" : "s") + ").");
                if (AddedToAnalysis != null) AddedToAnalysis(sUnderlying);
            });
        }

        // A real order went to the broker (its trade id): the Orders tab shows it.
        public event Action<string> OrderPlaced;

        // Submit = Review: a dry run at the broker (open / close per leg, buying power, fees, warnings), then
        // "Send" places it for real. Users without trading rights only get the preview.
        private bool _submitting;

        private async void btnSubmit_Click(object sender, EventArgs e)
        {
            if (_submitting) return;
            QuantOrder o = orderGrid.BuildOrder();
            if (o.Legs.Count == 0) { AlertBox.Show("Add at least one leg: click a Bid or Ask in the chain."); return; }
            if (o.LimitPrice <= 0) { AlertBox.Show("Enter a limit price.", MessageBoxIcon.Warning); return; }
            o.TimeInForce = chkGtc.Checked ? "GTC" : "DAY";

            _submitting = true;
            btnSubmit.Enabled = false;
            QuantAccessResponse access = await Quant.GetAccess();
            QuantOrderPreviewResponse preview = access.PlaceOrders ? await Quant.PreviewOrder(o) : null;
            string sClientOrderId = Guid.NewGuid().ToString();   // this review's trade id: a repeat Send is refused

            Application.Update(this, async () =>
            {
                try
                {
                    if (IsDisposed) return;
                    var lines = new List<string> { o.Describe(), "" };
                    var legs = preview != null && preview.Legs.Count == o.Legs.Count ? preview.Legs : o.Legs;
                    foreach (var l in legs)
                    {
                        QuantQuote q = orderGrid.QuoteFor(l);
                        lines.Add((l.Action != "" ? l.Action.ToUpperInvariant() : l.Side) + " " + l.Quantity + "  " + l.Underlying + "  " + l.ExpirationLabel
                            + "  " + QuantOrderMath.Px(l.Strike) + "  " + l.OptionType
                            + "   bid " + P(q == null ? null : q.Bid) + " / ask " + P(q == null ? null : q.Ask));
                    }
                    lines.Add("");
                    lines.Add("Total " + (o.PriceEffect == QuantOrder.Credit ? "CR" : "DR") + " " + Money(o.TotalAmount)
                        + "   (" + o.OrderType + " " + o.TimeInForce + ")");

                    if (preview == null)
                    {
                        lines.Add("");
                        lines.Add("Preview only: your login can't send orders to the broker.");
                        await MessageBox.ShowAsync(string.Join("\r\n", lines), "Order Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (!String.IsNullOrEmpty(preview.Error))
                    {
                        lines.Add("");
                        lines.Add("The broker's review failed: " + preview.Error);
                        await MessageBox.ShowAsync(string.Join("\r\n", lines), "Review Order", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    lines.Add("Account " + preview.Account
                        + (preview.BuyingPowerChange.HasValue ? "   Buying power " + (preview.BuyingPowerChange.Value < 0 ? "-" : "+") + Money(Math.Abs(preview.BuyingPowerChange.Value)) : "")
                        + (preview.Fees.HasValue ? "   Fees " + Money(preview.Fees.Value) : ""));
                    foreach (string w in preview.Warnings) lines.Add("Warning: " + w);
                    lines.Add("");
                    lines.Add("Send this order to TastyTrade now? It is a REAL order.");
                    if (await MessageBox.ShowAsync(string.Join("\r\n", lines), "Review Order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                    QuantWorkingOrdersResponse r = await Quant.PlaceOrder(o, sClientOrderId);
                    Application.Update(this, () =>
                    {
                        if (IsDisposed) return;
                        if (!String.IsNullOrEmpty(r.Error)) { AlertBox.Show(r.Error, MessageBoxIcon.Warning); return; }
                        var placed = r.Orders.FirstOrDefault(x => x.Id == r.ChangedId);
                        AlertBox.Show("Order sent: " + (placed == null ? "see the Orders tab" : placed.Status) + ".");
                        orderGrid.Clear();
                        if (OrderPlaced != null) OrderPlaced(r.ChangedId);
                    });
                }
                finally
                {
                    _submitting = false;
                    if (!IsDisposed) btnSubmit.Enabled = true;
                }
            });
        }

        private static string Money(decimal d)
        {
            return d.ToString("$#,##0.00", CultureInfo.InvariantCulture);
        }

        // ---------------- helpers ----------------

        private void StopChainStream(bool fUnderlyingToo)
        {
            if (_chainStream != null) { _chainStream.Dispose(); _chainStream = null; }
            if (_chainBatcher != null) { _chainBatcher.Dispose(); _chainBatcher = null; }
            if (!fUnderlyingToo) return;
            if (_undStream != null) { _undStream.Dispose(); _undStream = null; }
            if (_undBatcher != null) { _undBatcher.Dispose(); _undBatcher = null; }
        }

        private static string P(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
        }

        private static string D(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
        }

        private static string Iv(double? d)
        {
            return d.HasValue ? (d.Value * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%" : "";
        }
    }
}
