using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Orders tab: the user's real orders (working, plus today's filled / cancelled ones), synced with TastyTrade.
    // Each row shows the spread's live natural Bid / Mid / Ask next to its limit price.
    // Working an order:
    //   - Right-click: Give 1% (more likely to fill), Take 1% (better price), Cancel Order. Always moves at least
    //     one tick, so a cheap spread still changes.
    //   - Select it, then drag the slider at the bottom (left = take, right = give) or type a price, and Replace.
    //   - Auto-work (right-click or the button): the API steps the price 1% (or the chosen step) every N seconds
    //     while the order is live, up to a cap, until it fills; the Status column shows its progress.
    // A replace keeps the trade's id (see brokerage.WorkingOrder), so its whole history stays together.
    public partial class QuantWorkingOrdersPanel : UserControl
    {
        private List<QuantWorkingOrder> _orders = new List<QuantWorkingOrder>();
        private readonly Dictionary<string, QuantQuote> _quotes = new Dictionary<string, QuantQuote>(StringComparer.Ordinal);
        private IDisposable _stream;
        private QuantQuoteBatcher _batcher;
        private string _subscribedKey = "";
        private int _quoteVersion;
        private string _selectedId = "";
        private bool _busy;
        private bool _filling;
        private readonly ContextMenu _menu = new ContextMenu();
        private QuantWorkingOrder _menuOrder;
        private readonly MenuItem _miAutoStart, _miAutoStop, _miGive, _miTake;
        private QuantUserSettings _settings = new QuantUserSettings();   // Home tab gear, Order settings

        // Slider range, in cents of the order's price; for a credit the slider runs the other way (right = give).
        private int _minCents, _maxCents;
        private string _editKey = "";

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color DoneBack = Color.FromArgb(0xf3, 0xf3, 0xf3);

        public QuantWorkingOrdersPanel()
        {
            InitializeComponent();
            _miGive = new MenuItem("Give 1%  (more likely to fill)", async (s, e) => await Nudge(_menuOrder, fGive: true));
            _miTake = new MenuItem("Take 1%  (better price)", async (s, e) => await Nudge(_menuOrder, fGive: false));
            _menu.MenuItems.Add(_miGive);
            _menu.MenuItems.Add(_miTake);
            _menu.MenuItems.Add(new MenuItem("-"));
            _miAutoStart = new MenuItem("Auto-work: step until filled...", async (s, e) => await StartAutoWork(_menuOrder));
            _miAutoStop = new MenuItem("Stop auto-work", async (s, e) => await StopAutoWork(_menuOrder));
            _menu.MenuItems.Add(_miAutoStart);
            _menu.MenuItems.Add(_miAutoStop);
            _menu.MenuItems.Add(new MenuItem("-"));
            _menu.MenuItems.Add(new MenuItem("Cancel Order", async (s, e) => await CancelOrder(_menuOrder)));
            grid.CellContextMenuNeeded += grid_CellContextMenuNeeded;
            this.Disposed += (s, e) => { timerRefresh.Stop(); StopStream(); };
            ShowSelected();
        }

        // Called by QuantMain when the tab is shown / left: refreshes now, then every few seconds while shown.
        public async Task StartAsync()
        {
            timerRefresh.Start();
            _settings = await QuantUserSettingsCache.GetAsync();   // re-read each visit: the gear may have changed them
            await RefreshAsync();
        }

        public void Stop()
        {
            timerRefresh.Stop();
        }

        // Shows this trade selected after the next refresh (e.g. one just placed).
        public void Select(string sId)
        {
            _selectedId = sId ?? "";
        }

        // ---------------- loading ----------------

        private async void timerRefresh_Tick(object sender, EventArgs e)
        {
            if (!_busy) await RefreshAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshAsync();
        }

        private void chkShowDone_CheckedChanged(object sender, EventArgs e)
        {
            FillRows();
        }

        public async Task RefreshAsync()
        {
            if (_busy) return;
            _busy = true;
            try
            {
                QuantWorkingOrdersResponse r = await Quant.GetWorkingOrders();
                Application.Update(this, () => Show(r, ""));
            }
            finally
            {
                _busy = false;
            }
        }

        // An action's answer: its error (if any), and the refreshed list.
        private void Show(QuantWorkingOrdersResponse r, string sDone)
        {
            if (IsDisposed) return;
            if (!String.IsNullOrEmpty(r.Error))
            {
                lblStatus.Text = r.Error;
                lblStatus.ForeColor = Down;
                if (r.Orders.Count == 0 && _orders.Count > 0) return;   // keep what's shown when the list failed
            }
            else
            {
                lblStatus.Text = sDone != "" ? sDone : "Updated " + QuantOptionPricing.ToCentral(DateTime.UtcNow).ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " CT";
                lblStatus.ForeColor = Color.Gray;
            }
            _orders = r.Orders ?? new List<QuantWorkingOrder>();
            FillRows();
            var t = Resubscribe();
        }

        private IEnumerable<QuantWorkingOrder> Visible()
        {
            return _orders.Where(o => o.Working || chkShowDone.Checked);
        }

        private void FillRows()
        {
            _filling = true;
            try
            {
                grid.Rows.Clear();
                foreach (var o in Visible())
                {
                    int r = grid.Rows.Add();
                    DataGridViewRow row = grid.Rows[r];
                    row.Tag = o;
                    row.Cells[colTime.Index].Value = QuantOptionPricing.ToCentral(o.Placed)
                        .ToString("MM/dd HH:mm:ss", CultureInfo.InvariantCulture);
                    row.Cells[colSymbol.Index].Value = o.Underlying;
                    row.Cells[colOrder.Index].Value = Describe(o);
                    row.Cells[colOrder.Index].ToolTipText = string.Join("\r\n", o.Legs.Select(l =>
                        (l.Action != "" ? l.Action : l.Side) + " " + l.Quantity + " " + l.ExpirationLabel + " " + QuantOrderMath.Px(l.Strike) + " " + l.OptionType));
                    row.Cells[colPrice.Index].Value = o.LimitPrice.ToString("0.00", CultureInfo.InvariantCulture) + (o.PriceEffect == QuantOrder.Credit ? " CR" : " DR")
                        + (string.Equals(o.TimeInForce, "GTC", StringComparison.OrdinalIgnoreCase) ? " GTC" : "");
                    if (o.Working) row.Cells[colPrice.Index].Style.ForeColor = o.PriceEffect == QuantOrder.Credit ? Up : Down;
                    row.Cells[colStatus.Index].Value = o.Status + (o.FilledQuantity > 0 && o.Working ? " (" + o.FilledQuantity + " filled)" : "")
                        + (o.ReplaceCount > 0 ? "  r" + o.ReplaceCount : "");
                    string sAuto = AutoText(o);
                    if (IsAuto(o)) row.Cells[colStatus.Index].Value += "  " + sAuto;
                    row.Cells[colStatus.Index].ToolTipText = string.Join("\r\n", new[]
                    {
                        o.Message, sAuto, o.Source == "BROKER" ? "Found at the broker (not sent from Quant)" : "",
                    }.Where(x => x != ""));
                    if (IsAuto(o)) row.Cells[colStatus.Index].Style.ForeColor = Color.FromArgb(0x1a, 0x5f, 0xb4);
                    row.Cells[colAccount.Index].Value = o.Account;
                    if (!o.Working)
                    {
                        row.DefaultCellStyle.BackColor = DoneBack;
                        row.DefaultCellStyle.ForeColor = o.Status == "Filled" ? Up : (o.Status == "Rejected" || o.Status == "Unknown" ? Down : Color.Gray);
                    }
                }
                // Adding rows makes the first one current, and the grid then reports it as the selection, so the
                // 5-second refresh kept jumping back to the top order. Put the current cell (and selection) back on
                // the order picked, or on nothing.
                DataGridViewRow keep = grid.Rows.Cast<DataGridViewRow>()
                    .FirstOrDefault(x => _selectedId != "" && x.Tag is QuantWorkingOrder && ((QuantWorkingOrder)x.Tag).Id == _selectedId);
                grid.ClearSelection();
                if (keep != null)
                {
                    grid.CurrentCell = keep.Cells[colTime.Index];
                    keep.Selected = true;
                }
                else grid.CurrentCell = null;
                if (grid.Rows.Count == 0) lblEmpty.Visible = true;
                else lblEmpty.Visible = false;
            }
            finally
            {
                _filling = false;
            }
            UpdateNaturals();
            ShowSelected();
        }

        // BUY +2 CALENDAR NVDA 26 DEC 25 / 15 JAN 27 140 CALL
        internal static string Describe(QuantWorkingOrder o)
        {
            var legs = o.Legs;
            if (legs.Count == 0) return o.SpreadName;
            bool fSameExp = legs.All(l => l.Expiration == legs[0].Expiration);
            bool fSameType = legs.All(l => l.OptionType == legs[0].OptionType);
            string sStrikes = string.Join("/", legs.Select(l => QuantOrderMath.Px(l.Strike)).Distinct());
            string sBody = fSameExp
                ? legs[0].ExpirationLabel + " " + sStrikes + " " + (fSameType ? legs[0].OptionType : "")
                : string.Join(" / ", legs.Select(l => l.ExpirationLabel).Distinct()) + " " + sStrikes + " " + (fSameType ? legs[0].OptionType : "");
            string sSide = o.PriceEffect == QuantOrder.Debit ? "BUY +" : "SELL -";
            return sSide + o.Quantity + " " + o.SpreadName + " " + sBody.Trim();
        }

        // ---------------- live natural prices ----------------

        private async Task Resubscribe()
        {
            var symbols = Visible().Where(o => o.Working).SelectMany(o => o.Legs).Select(l => l.StreamerSymbol)
                .Where(s => !String.IsNullOrEmpty(s)).Distinct().OrderBy(s => s).ToArray();
            string sKey = string.Join(",", symbols);
            if (sKey == _subscribedKey && (_stream != null || symbols.Length == 0)) return;
            StopStream();
            _subscribedKey = sKey;
            int nVersion = ++_quoteVersion;
            if (symbols.Length == 0) return;

            var snap = new List<QuantQuote>();
            for (int i = 0; i < symbols.Length; i += 100)
            {
                QuantQuoteResponse r = await Quant.GetQuotes(symbols.Skip(i).Take(100).ToArray());
                if (r.Quotes != null) snap.AddRange(r.Quotes);
            }
            Application.Update(this, () =>
            {
                if (IsDisposed || nVersion != _quoteVersion) return;
                ApplyQuotes(snap);
                _batcher = new QuantQuoteBatcher(this, ApplyQuotes, 500);
                _stream = QuantStream.Subscribe(symbols, _batcher.Add);
            });
        }

        private void ApplyQuotes(List<QuantQuote> quotes)
        {
            foreach (var q in quotes) _quotes[q.Symbol] = q;
            UpdateNaturals();
            bool fRangeWasEmpty = _maxCents <= _minCents;
            if (fRangeWasEmpty) ShowSelected();   // the slider's range needs the natural prices
            else ShowNatural(SelectedOrder());
        }

        private void StopStream()
        {
            if (_stream != null) { _stream.Dispose(); _stream = null; }
            if (_batcher != null) { _batcher.Dispose(); _batcher = null; }
            _subscribedKey = "";
        }

        private void UpdateNaturals()
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                var o = row.Tag as QuantWorkingOrder;
                if (o == null) continue;
                decimal? bid, mid, ask;
                Natural(o, out bid, out mid, out ask);
                row.Cells[colNat.Index].Value = o.Working && mid.HasValue ? F(bid) + " / " + F(mid) + " / " + F(ask) : "";
            }
        }

        // The spread's natural prices per unit, as positive amounts in the order's own terms (debit or credit):
        // bid = what you'd get selling it now, ask = what you'd pay buying it now (for a credit: the least / most
        // you'd receive).
        private void Natural(QuantWorkingOrder o, out decimal? bid, out decimal? mid, out decimal? ask)
        {
            bid = mid = ask = null;
            if (o == null || o.Legs.Count == 0) return;
            double? payNow = QuantOrderMath.NetPrice(o.Legs, l => Q(l, l.Side == QuantOrderLeg.Buy ? (Func<QuantQuote, double?>)(q => q.Ask) : q => q.Bid));
            double? sellNow = QuantOrderMath.NetPrice(o.Legs, l => Q(l, l.Side == QuantOrderLeg.Buy ? (Func<QuantQuote, double?>)(q => q.Bid) : q => q.Ask));
            double? m = QuantOrderMath.NetPrice(o.Legs, l => Q(l, q => q.Mark ?? q.Mid));
            if (!payNow.HasValue || !sellNow.HasValue || !m.HasValue) return;
            bool fCredit = o.PriceEffect == QuantOrder.Credit;
            bid = R(fCredit ? -payNow.Value : sellNow.Value);
            ask = R(fCredit ? -sellNow.Value : payNow.Value);
            mid = R(Math.Abs(m.Value));
        }

        private double? Q(QuantOrderLeg l, Func<QuantQuote, double?> pick)
        {
            QuantQuote q;
            return _quotes.TryGetValue(l.StreamerSymbol ?? "", out q) ? pick(q) : null;
        }

        // ---------------- selection, slider and replace ----------------

        private QuantWorkingOrder SelectedOrder()
        {
            return grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as QuantWorkingOrder : null;
        }

        private void grid_SelectionChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            var o = SelectedOrder();
            _selectedId = o == null ? "" : o.Id;
            ShowSelected();
        }

        // The edit bar follows the selected order: slider centred on its price, from "take" (left) to "give" (right),
        // wide enough to reach past the natural prices.
        private void ShowSelected()
        {
            var o = SelectedOrder();
            bool fOn = o != null && o.Working && !_busyAction;
            lblSelected.Text = o == null ? "Select an order to change its price (or right-click it)." : Describe(o) + "  @" + F(o.LimitPrice) + (o.PriceEffect == QuantOrder.Credit ? " CR" : " DR");
            trackPrice.Enabled = fOn;
            txtNewPrice.Enabled = fOn;
            // The new price keeps the order's side: say which, next to the box.
            bool fCr = o != null && o.PriceEffect == QuantOrder.Credit;
            lblNewEffect.Text = o == null ? "" : fCr ? "CR" : "DR";
            lblNewEffect.ForeColor = fCr ? Up : Down;
            btnReplace.Enabled = fOn;
            btnCancelOrder.Enabled = fOn;
            btnAuto.Enabled = fOn;
            btnAuto.Text = IsAuto(o) ? "Stop Auto" : "Auto-work...";
            // The 5-second refresh must not move a slider the user is dragging: only reset it when the order,
            // its price or its status changed.
            string sKey = o == null ? "" : o.Id + "|" + o.LimitPrice + "|" + o.Status;
            if (sKey == _editKey && _maxCents > _minCents) { ShowNatural(o); return; }
            _editKey = sKey;
            if (o == null || !o.Working) { _minCents = _maxCents = 0; ShowNatural(o); return; }

            decimal? bid, mid, ask;
            Natural(o, out bid, out mid, out ask);
            decimal p = o.LimitPrice;
            decimal width = Math.Max(Math.Max(p * 0.25m, 0.10m), bid.HasValue && ask.HasValue ? (ask.Value - bid.Value) * 1.5m : 0m);
            decimal lo = Math.Max(0.01m, Math.Min(p - width, bid ?? p));
            decimal hi = Math.Max(p + width, ask ?? p);   // (bid / ask are already in the order's own terms)
            _minCents = (int)Math.Floor(lo * 100);
            _maxCents = (int)Math.Ceiling(hi * 100);
            _filling = true;
            try
            {
                trackPrice.Minimum = 0;
                trackPrice.Maximum = Math.Max(1, _maxCents - _minCents);
                trackPrice.SmallChange = 1;
                trackPrice.LargeChange = Math.Max(1, (_maxCents - _minCents) / 20);
                trackPrice.TickFrequency = Math.Max(1, (_maxCents - _minCents) / 10);
                trackPrice.Value = ToSlider(o, (int)Math.Round(p * 100));
                txtNewPrice.Text = F(p);
            }
            finally
            {
                _filling = false;
            }
            ShowNatural(o);
            ShowGive(o, p);
        }

        private void ShowNatural(QuantWorkingOrder o)
        {
            decimal? bid, mid, ask;
            Natural(o, out bid, out mid, out ask);
            lblNatural.Text = o == null || !o.Working || !mid.HasValue ? "" : "Natural  " + F(bid) + " / " + F(mid) + " / " + F(ask);
        }

        // Debit: right = higher price. Credit: right = lower price. Both: right = give.
        private int ToSlider(QuantWorkingOrder o, int nCents)
        {
            nCents = Math.Max(_minCents, Math.Min(_maxCents, nCents));
            return o.PriceEffect == QuantOrder.Credit ? _maxCents - nCents : nCents - _minCents;
        }

        private int FromSlider(QuantWorkingOrder o, int nValue)
        {
            return o.PriceEffect == QuantOrder.Credit ? _maxCents - nValue : _minCents + nValue;
        }

        private void trackPrice_ValueChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            var o = SelectedOrder();
            if (o == null || !o.Working) return;
            decimal p = Tick(o, FromSlider(o, trackPrice.Value) / 100m, 0);
            _filling = true;
            try { txtNewPrice.Text = F(p); }
            finally { _filling = false; }
            ShowGive(o, p);
        }

        private void txtNewPrice_TextChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            var o = SelectedOrder();
            decimal p;
            if (o == null || !TryPrice(out p)) { lblGive.Text = ""; return; }
            _filling = true;
            try { trackPrice.Value = ToSlider(o, (int)Math.Round(p * 100)); }
            finally { _filling = false; }
            ShowGive(o, p);
        }

        // "Give 0.05" / "Take 0.05" against the order's current price.
        private void ShowGive(QuantWorkingOrder o, decimal p)
        {
            decimal d = p - o.LimitPrice;
            if (o.PriceEffect == QuantOrder.Credit) d = -d;
            lblGive.Text = d == 0 ? "" : (d > 0 ? "Give " : "Take ") + F(Math.Abs(d));
            lblGive.ForeColor = d > 0 ? Down : Up;
        }

        private async void btnReplace_Click(object sender, EventArgs e)
        {
            var o = SelectedOrder();
            decimal p;
            if (o == null) return;
            if (!TryPrice(out p) || p <= 0) { AlertBox.Show("Enter a price above zero.", MessageBoxIcon.Warning); return; }
            await Replace(o, p);
        }

        private async void btnCancelOrder_Click(object sender, EventArgs e)
        {
            await CancelOrder(SelectedOrder());
        }

        private bool TryPrice(out decimal p)
        {
            return decimal.TryParse((txtNewPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out p);
        }

        // ---------------- actions ----------------

        private bool _busyAction;

        private void grid_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var o = grid.Rows[e.RowIndex].Tag as QuantWorkingOrder;
            if (o == null || !o.Working) return;
            _menuOrder = o;
            bool fAuto = IsAuto(o);
            string sPct = _settings.OrderStepPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%";
            bool fDebit = o.PriceEffect == QuantOrder.Debit;
            _miGive.Text = "Give " + sPct + "  (" + (fDebit ? "pay more" : "take less") + ", more likely to fill)";
            _miTake.Text = "Take " + sPct + "  (" + (fDebit ? "pay less" : "ask more") + ", better price)";
            _miAutoStart.Visible = !fAuto;
            _miAutoStop.Visible = fAuto;
            e.ContextMenu = _menu;
        }

        private static bool IsAuto(QuantWorkingOrder o)
        {
            return o != null && o.AutoWork != null && o.AutoWork.Active;
        }

        // "AUTO 1%/30s to 1.25, 3 steps", or after it stopped, why.
        private static string AutoText(QuantWorkingOrder o)
        {
            var a = o.AutoWork;
            if (a == null) return "";
            if (!a.Active) return a.StopReason == "" ? "" : "Auto off: " + a.StopReason;
            return "AUTO " + a.StepPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%/" + a.IntervalSeconds + "s to " + F(a.Cap)
                + ", " + a.Steps + " step" + (a.Steps == 1 ? "" : "s") + (a.Errors > 0 ? ", " + a.Errors + " error" + (a.Errors == 1 ? "" : "s") : "");
        }

        private async void btnAuto_Click(object sender, EventArgs e)
        {
            var o = SelectedOrder();
            if (IsAuto(o)) await StopAutoWork(o);
            else await StartAutoWork(o);
        }

        // Default cap: the natural price on the give side (what crossing the market would cost now), or 10% past the
        // order's price when that's already beyond it or there are no quotes yet.
        private async Task StartAutoWork(QuantWorkingOrder o)
        {
            if (o == null || !o.Working || _busyAction) return;
            decimal? bid, mid, ask;
            Natural(o, out bid, out mid, out ask);
            bool fDebit = o.PriceEffect == QuantOrder.Debit;
            decimal? nat = fDebit ? ask : bid;
            _settings = await QuantUserSettingsCache.GetAsync();
            // Suggested cap: the natural price, held within the user's default max move (the dialog clamps it, and
            // lets them raise the max move for this order).
            decimal limit = _settings.CapLimit(o.LimitPrice, fDebit);
            decimal cap = nat.HasValue && (fDebit ? nat.Value > o.LimitPrice : nat.Value < o.LimitPrice && nat.Value > 0)
                ? nat.Value
                : limit;

            var dlg = new QuantAutoWorkDialog(o, cap, _settings);
            if (await dlg.ShowDialogAsync() != DialogResult.OK || dlg.Settings == null) return;
            await Act(Quant.StartAutoWork(o.Id, dlg.Settings), o, "Auto-work on: it steps while the order is live.");
        }

        private async Task StopAutoWork(QuantWorkingOrder o)
        {
            if (o == null || _busyAction) return;
            await Act(Quant.StopAutoWork(o.Id), o, "Auto-work off.");
        }

        // The price step from the Order settings (default 1%), at least one tick: give = pay more on a buy (debit) /
        // receive less on a sell (credit); take = the reverse.
        private async Task Nudge(QuantWorkingOrder o, bool fGive)
        {
            if (o == null) return;
            decimal pct = _settings.OrderStepPercent / 100m;
            bool fUp = fGive == (o.PriceEffect == QuantOrder.Debit);
            decimal p = Tick(o, o.LimitPrice * (fUp ? 1 + pct : 1 - pct), fUp ? 1 : -1);
            if (p <= 0) { AlertBox.Show("The price can't go lower.", MessageBoxIcon.Warning); return; }
            await Replace(o, p);
        }

        private async Task Replace(QuantWorkingOrder o, decimal p)
        {
            if (_busyAction) return;
            if (p == o.LimitPrice) { AlertBox.Show("That's already the order's price."); return; }
            await Act(Quant.ReplaceOrder(o.Id, p), o, "Replaced at " + F(p) + ".");
        }

        private async Task CancelOrder(QuantWorkingOrder o)
        {
            if (o == null || _busyAction) return;
            await Act(Quant.CancelOrder(o.Id), o, "Cancel sent.");
        }

        private async Task Act(Task<QuantWorkingOrdersResponse> call, QuantWorkingOrder o, string sDone)
        {
            _busyAction = true;
            _selectedId = o.Id;
            lblStatus.Text = "Sending...";
            lblStatus.ForeColor = Color.Gray;
            ShowSelected();
            QuantWorkingOrdersResponse r;
            try
            {
                r = await call;
            }
            finally
            {
                _busyAction = false;
            }
            Application.Update(this, () =>
            {
                Show(r, sDone);
                if (!String.IsNullOrEmpty(r.Error)) AlertBox.Show(r.Error, MessageBoxIcon.Warning);
            });
        }

        // ---------------- helpers ----------------

        // Rounds to the order's tick: $0.05 for a single option at $3 or more, otherwise $0.01. nDir +1 / -1 makes
        // sure the price moves at least one tick that way from the current one.
        private static decimal Tick(QuantWorkingOrder o, decimal p, int nDir)
        {
            decimal t = o.Legs.Count == 1 && p >= 3m ? 0.05m : 0.01m;
            decimal r = Math.Round(p / t, MidpointRounding.AwayFromZero) * t;
            if (nDir > 0 && r <= o.LimitPrice) r = o.LimitPrice + t;
            if (nDir < 0 && r >= o.LimitPrice) r = o.LimitPrice - t;
            return Math.Round(r, 2);
        }

        private static decimal R(double d)
        {
            return Math.Round((decimal)d, 2);
        }

        private static string F(decimal? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
        }
    }
}
