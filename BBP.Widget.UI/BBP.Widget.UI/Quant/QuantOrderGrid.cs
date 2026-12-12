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
    // Reusable option order grid, TOS style: one row per leg with live Bid / Ask / Mark / Delta.
    //
    // Two modes:
    //   Single order (default; Build New Trade): one order of up to 4 legs, with a summary line underneath showing
    //     the spread's natural bid / mid / ask, the limit price (DEBIT or CREDIT) and the total in dollars.
    //     AddLeg / SetLegs / Clear / BuildOrder, OrderChanged.
    //   MultiOrder (Analyzer): any number of positions (scrolls), each up to 4 legs. Each position is a row of its
    //     own (Include checkbox, spread name - click it to show / hide the legs -, natural bid / ask / mid, net delta,
    //     trash = delete the position) with its legs indented below it. SetOrders / Orders; OrderEdited (persist it),
    //     OrderRemoved, SendAsOrderRequested, EditAsOrderRequested.
    //     Right-click a position or one of its legs: Send as Order / Edit as Order / Delete Order.
    // Editing (both modes): click Side to flip BUY/SELL; type in Qty (a leading - sells, + buys); pick Exp / Strike /
    // Type from their dropdowns (fed by ChainSource); the trash can removes the leg.
    // ReadOnly = true turns all editing off.
    public partial class QuantOrderGrid : UserControl
    {
        public event Action OrderChanged;                          // single mode: legs or limit changed
        public event Action<QuantAnalysisOrder> OrderEdited;       // multi mode: an order's legs or Include changed
        public event Action<QuantAnalysisOrder> OrderRemoved;      // multi mode: Delete Order, or its last leg removed
        public event Action<QuantAnalysisOrder> EditAsOrderRequested;
        public event Action<QuantAnalysisOrder> SendAsOrderRequested;
        public event Action QuotesUpdated;                         // new leg prices arrived

        private class RowRef
        {
            public QuantAnalysisOrder Order;
            public QuantOrderLeg Leg;
        }

        private readonly List<QuantAnalysisOrder> _orders = new List<QuantAnalysisOrder>();
        private readonly Dictionary<string, QuantQuote> _quotes = new Dictionary<string, QuantQuote>(StringComparer.Ordinal);
        private IDisposable _stream;
        private QuantQuoteBatcher _batcher;
        private string _subscribedKey = "";
        private bool _priceTouched;
        private DateTime _priceSetUtc = DateTime.MinValue;   // when the limit was last set from the mid
        private static readonly TimeSpan PriceRefresh = TimeSpan.FromMinutes(1);
        // DEBIT / CREDIT chosen by the user (clicking the label); null = from the mid's sign. A negative limit is a credit.
        private string _effect;
        private bool _filling;
        private bool _readOnly;
        private bool _multi;
        private int _quoteVersion;
        private readonly ContextMenu _rowMenu = new ContextMenu();
        private QuantAnalysisOrder _menuOrder;
        private readonly HashSet<QuantAnalysisOrder> _collapsed = new HashSet<QuantAnalysisOrder>();

        private static readonly QuantOrderLeg[] NoLegs = new QuantOrderLeg[0];
        private static readonly Color BuyBack = Color.FromArgb(0xe6, 0xf4, 0xea);
        private static readonly Color SellBack = Color.FromArgb(0xfc, 0xe8, 0xe6);
        private static readonly Color PositionBack = Color.FromArgb(0xe3, 0xea, 0xf4);
        private static readonly Color LiveBack = Color.FromArgb(0xfd, 0xf0, 0xc8);
        private readonly ContextMenu _liveMenu = new ContextMenu();
        private const string Hidden = "visibility:hidden";
        private static readonly Color Up =Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);

        public QuantOrderGrid()
        {
            InitializeComponent();
            _rowMenu.MenuItems.Add(new MenuItem("Send as Order...", (s, e) =>
            {
                if (_menuOrder != null && SendAsOrderRequested != null) SendAsOrderRequested(Copy(_menuOrder));
            }));
            _rowMenu.MenuItems.Add(new MenuItem("Edit as Order", (s, e) =>
            {
                if (_menuOrder != null && EditAsOrderRequested != null) EditAsOrderRequested(Copy(_menuOrder));
            }));
            _rowMenu.MenuItems.Add(new MenuItem("Duplicate Trade", (s, e) => { if (_menuOrder != null) Duplicate(_menuOrder, false); }));
            _rowMenu.MenuItems.Add(new MenuItem("Duplicate Opposite Trade", (s, e) => { if (_menuOrder != null) Duplicate(_menuOrder, true); }));
            _rowMenu.MenuItems.Add(new MenuItem("Delete Order", (s, e) =>
            {
                if (_menuOrder != null) RemoveOrder(_menuOrder);
            }));
            // Live (broker) positions can be copied into a new order, never deleted from here.
            _liveMenu.MenuItems.Add(new MenuItem("Send as Order...", (s, e) =>
            {
                if (_menuOrder != null && SendAsOrderRequested != null) SendAsOrderRequested(Copy(_menuOrder));
            }));
            _liveMenu.MenuItems.Add(new MenuItem("Edit as Order", (s, e) =>
            {
                if (_menuOrder != null && EditAsOrderRequested != null) EditAsOrderRequested(Copy(_menuOrder));
            }));
            _liveMenu.MenuItems.Add(new MenuItem("Duplicate Trade", (s, e) => { if (_menuOrder != null) Duplicate(_menuOrder, false); }));
            _liveMenu.MenuItems.Add(new MenuItem("Duplicate Opposite Trade", (s, e) => { if (_menuOrder != null) Duplicate(_menuOrder, true); }));
            grid.CellContextMenuNeeded += grid_CellContextMenuNeeded;
            grid.DataError += grid_DataError;
            this.Disposed += (s, e) => StopStream();
            ApplyMode();
            ShowSummary();
        }

        public int MaxLegs { get; set; } = 4;

        // Feeds the Exp / Strike dropdowns. Without one they only show each leg's own value.
        public IQuantChainSource ChainSource { get; set; }

        // For viewing only: no editing, no trash cans, no limit entry.
        public bool ReadOnly
        {
            get { return _readOnly; }
            set { _readOnly = value; ApplyMode(); }
        }

        public bool MultiOrder
        {
            get { return _multi; }
            set { _multi = value; ApplyMode(); FillRows(); }
        }

        private void ApplyMode()
        {
            colRemove.Visible = !_readOnly;
            colQty.ReadOnly = _readOnly;
            colExp.ReadOnly = _readOnly;
            colStrike.ReadOnly = _readOnly;
            colType.ReadOnly = _readOnly;
            txtPrice.ReadOnly = _readOnly;
            colInclude.Visible = _multi;
            colNet.Visible = _multi;
            colSpread.HeaderText = _multi ? "Position" : "Spread";
            panelSummary.Visible = !_multi;
        }

        // ---------------- single order ----------------

        private QuantAnalysisOrder Single
        {
            get { return _orders.Count > 0 ? _orders[0] : null; }
        }

        public IReadOnlyList<QuantOrderLeg> Legs
        {
            get { return Single == null ? (IReadOnlyList<QuantOrderLeg>)NoLegs : Single.Legs; }
        }

        public string Underlying
        {
            get { return Single == null || Single.Legs.Count == 0 ? "" : Single.Legs[0].Underlying; }
        }

        // Adds a leg; the same option again changes that leg's quantity instead (a BUY on a SELL leg reduces it).
        public bool AddLeg(QuantOrderLeg leg)
        {
            if (leg == null) return false;
            var o = Single;
            if (o != null && o.Legs.Count > 0 && leg.Underlying != o.Legs[0].Underlying)
            {
                AlertBox.Show("All legs must be on " + o.Legs[0].Underlying + ". Clear the order to start one on " + leg.Underlying + ".", MessageBoxIcon.Warning);
                return false;
            }
            if (o == null)
            {
                o = new QuantAnalysisOrder { Underlying = leg.Underlying };
                _orders.Add(o);
            }
            var same = o.Legs.FirstOrDefault(l => l.StreamerSymbol == leg.StreamerSymbol);
            if (same != null)
            {
                int n = same.SignedQuantity + leg.SignedQuantity;
                if (n == 0) o.Legs.Remove(same);
                else
                {
                    same.Side = n > 0 ? QuantOrderLeg.Buy : QuantOrderLeg.Sell;
                    same.Quantity = Math.Abs(n);
                }
            }
            else
            {
                if (o.Legs.Count >= MaxLegs)
                {
                    AlertBox.Show("An order can have up to " + MaxLegs + " legs.", MessageBoxIcon.Warning);
                    return false;
                }
                o.Legs.Add(leg.Clone());
            }
            Changed(o);
            return true;
        }

        public void SetLegs(IEnumerable<QuantOrderLeg> legs)
        {
            _orders.Clear();
            var list = legs.Take(MaxLegs).Select(l => l.Clone()).ToList();
            if (list.Count > 0) _orders.Add(new QuantAnalysisOrder { Underlying = list[0].Underlying, Legs = list });
            Changed(Single);
        }

        public void Clear()
        {
            _orders.Clear();
            Changed(null);
        }

        // The single order (or, in MultiOrder mode, the given one), with spread name, quantity, limit and effect.
        public QuantOrder BuildOrder(QuantAnalysisOrder from = null)
        {
            var legs = from != null ? from.Legs : Legs.ToList();
            double? mid = QuantOrderMath.NetPrice(legs, Mid);
            var o = new QuantOrder
            {
                Underlying = legs.Count > 0 ? legs[0].Underlying : "",
                Legs = legs.Select(l => l.Clone()).ToList(),
                SpreadName = QuantOrderMath.SpreadName(legs),
                Quantity = QuantOrderMath.SpreadQuantity(legs),
                PriceEffect = from == null ? Effect(mid) : (mid ?? 0) < 0 ? QuantOrder.Credit : QuantOrder.Debit,
            };
            decimal d;
            if (from == null && decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d)) o.LimitPrice = Math.Abs(d);
            else if (mid.HasValue) o.LimitPrice = (decimal)Math.Round(Math.Abs(mid.Value), 2);
            return o;
        }

        // ---------------- many orders ----------------

        public IReadOnlyList<QuantAnalysisOrder> Orders { get { return _orders; } }

        public void SetOrders(IEnumerable<QuantAnalysisOrder> orders)
        {
            _orders.Clear();
            _collapsed.Clear();
            _orders.AddRange(orders.Select(Copy));
            FillRows();
            var t = Resubscribe();
        }

        private void RemoveOrder(QuantAnalysisOrder o)
        {
            _orders.Remove(o);
            _collapsed.Remove(o);
            FillRows();
            var t = Resubscribe();
            if (OrderRemoved != null) OrderRemoved(o);
        }

        private static QuantAnalysisOrder Copy(QuantAnalysisOrder o)
        {
            return new QuantAnalysisOrder
            {
                Id = o.Id, Underlying = o.Underlying, Source = o.Source, Included = o.Included, SortOrder = o.SortOrder,
                Account = o.Account, Legs = o.Legs.Select(l => l.Clone()).ToList(),
            };
        }

        // Multi mode: adds a new simulated copy of order o at the bottom (fOpposite flips every leg's Buy/Sell), and
        // raises OrderEdited so the host saves it as a new order (it has no Id yet). A live position duplicates into a
        // simulated one, without its cost basis. Used to stack trades, e.g. a short put calendar against a long call
        // calendar: Duplicate Opposite, then change the Type.
        private void Duplicate(QuantAnalysisOrder o, bool fOpposite)
        {
            if (!_multi || _readOnly) return;
            var dup = new QuantAnalysisOrder
            {
                Id = "", Underlying = o.Underlying, Source = QuantAnalysisOrder.Simulated, Included = true, Account = "",
                SortOrder = _orders.Count == 0 ? 0 : _orders.Max(x => x.SortOrder) + 1,
                Legs = o.Legs.Select(l =>
                {
                    QuantOrderLeg c = l.Clone();
                    c.OpenPrice = null;
                    c.Action = "";
                    if (fOpposite) c.Side = c.Side == QuantOrderLeg.Buy ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
                    return c;
                }).ToList(),
            };
            _orders.Add(dup);
            FillRows();
            var t = Resubscribe();
            if (OrderEdited != null) OrderEdited(dup);
        }

        // Replaces just the live (broker) positions, listed first; the simulated ones are kept as they are (same
        // objects, so saves in flight still land on them).
        public void SetLiveOrders(IEnumerable<QuantAnalysisOrder> live)
        {
            foreach (var o in _orders.Where(x => x.IsLive).ToList()) { _orders.Remove(o); _collapsed.Remove(o); }
            _orders.InsertRange(0, live.Select(Copy));
            FillRows();
            var t = Resubscribe();
        }

        // Current quote of a leg (null if none yet).
        public QuantQuote QuoteFor(QuantOrderLeg leg)
        {
            QuantQuote q;
            return leg != null && _quotes.TryGetValue(leg.StreamerSymbol, out q) ? q : null;
        }

        // Redraws the rows (e.g. after the chain source's expiration filter changed); keeps the limit price.
        public void RefreshDropDowns()
        {
            FillRows();
        }

        // Something about order o changed (o may be null: everything was cleared).
        private void Changed(QuantAnalysisOrder o, bool fPriceReset = true)
        {
            if (o != null && o.Legs.Count == 0)
            {
                _orders.Remove(o);
                if (_multi && OrderRemoved != null) OrderRemoved(o);
                o = null;
            }
            if (fPriceReset) { _priceTouched = false; _effect = null; _priceSetUtc = DateTime.MinValue; }
            FillRows();
            var t = Resubscribe();
            if (_multi) { if (o != null && OrderEdited != null) OrderEdited(o); }
            else if (OrderChanged != null) OrderChanged();
        }

        // ---------------- grid ----------------

        private void FillRows()
        {
            var missing = new HashSet<string>();
            _filling = true;
            // The cell the user is on: a dropdown change rebuilds the rows (after an await), often just as they click
            // the next leg's dropdown. Put them back on it, editing, or that click is lost and the cell won't open
            // again until they leave it and come back.
            var cur = grid.CurrentCell;
            int nCurRow = cur == null ? -1 : cur.RowIndex, nCurCol = cur == null ? -1 : cur.ColumnIndex;
            try
            {
                grid.EndEdit();   // never rebuild the rows under an open editor
                grid.Rows.Clear();
                foreach (var o in _orders)
                {
                    if (_multi) AddPositionRow(o);
                    string sSpread = QuantOrderMath.SpreadName(o.Legs);
                    for (int i = 0; i < o.Legs.Count; i++)
                    {
                        var l = o.Legs[i];
                        int r = grid.Rows.Add();
                        DataGridViewRow row = grid.Rows[r];
                        row.Tag = new RowRef { Order = o, Leg = l };
                        if (_multi)
                        {
                            // A leg of a position: indented under the position row. Its checkbox mirrors the
                            // position's (a bool, as the column requires) and is hidden; only the position's is used.
                            row.Cells[colInclude.Index].Value = o.Included;
                            row.Cells[colInclude.Index].Style.CssStyle = Hidden;
                            row.Cells[colSpread.Index].Value = "";
                            row.Visible = !_collapsed.Contains(o);
                        }
                        else row.Cells[colSpread.Index].Value = i == 0 ? sSpread : "";
                        row.Cells[colSide.Index].Value = l.Side;
                        row.Cells[colQty.Index].Value = (l.Side == QuantOrderLeg.Sell ? "-" : "+") + l.Quantity;
                        if (!FillDropDowns(row, l)) missing.Add(l.ExpirationKey);
                        row.DefaultCellStyle.BackColor = l.Side == QuantOrderLeg.Buy ? BuyBack : SellBack;
                        row.Cells[colSide.Index].Style.ForeColor = l.Side == QuantOrderLeg.Buy ? Up : Down;
                        row.Cells[colQty.Index].Style.ForeColor = l.Side == QuantOrderLeg.Buy ? Up : Down;
                        if (_multi && !o.Included) row.DefaultCellStyle.ForeColor = Color.Gray;
                        if (o.IsLive)
                        {
                            // A broker position: shown as it is, not edited or removed from here.
                            foreach (DataGridViewCell cell in row.Cells) cell.ReadOnly = true;
                            row.Cells[colRemove.Index].Style.CssStyle = Hidden;
                        }
                    }
                }
                if (IsEditColumn(nCurCol) && nCurRow >= 0 && nCurRow < grid.Rows.Count)
                {
                    DataGridViewRow row = grid.Rows[nCurRow];
                    var rr = row.Tag as RowRef;
                    if (row.Visible && !_readOnly && rr != null && !IsPositionRow(rr) && !rr.Order.IsLive)
                    {
                        grid.CurrentCell = row.Cells[nCurCol];
                        grid.BeginEdit(false);
                    }
                }
            }
            finally
            {
                _filling = false;
            }
            UpdateLegPrices();
            ShowSummary();
            if (missing.Count > 0 && ChainSource != null) { var t = LoadStrikesThenRefill(missing); }
        }

        // MultiOrder: the position's own row above its legs - Include checkbox, spread name (click to show / hide the
        // legs), expirations, strikes, types, the spread's natural bid / ask / mid and net delta, and a trash can that
        // deletes the whole position.
        private void AddPositionRow(QuantAnalysisOrder o)
        {
            int r = grid.Rows.Add();
            DataGridViewRow row = grid.Rows[r];
            row.Tag = new RowRef { Order = o };
            foreach (DataGridViewCell cell in row.Cells) cell.ReadOnly = true;

            var dates = o.Legs.Select(l => l.Expiration).Distinct().OrderBy(d => d, StringComparer.Ordinal)
                .Select(d => ExpLabel("", d, "")).ToList();
            var strikes = o.Legs.Select(l => l.Strike).Distinct().OrderBy(k => k).Select(QuantOrderMath.Px).ToList();
            var types = o.Legs.Select(l => l.OptionType).Distinct().ToList();

            row.Cells[colInclude.Index].Value = o.Included;
            row.Cells[colSpread.Index].Value = (_collapsed.Contains(o) ? "▸ " : "▾ ") + (o.IsLive ? "LIVE " : "")
                + QuantOrderMath.SpreadName(o.Legs) + " x" + QuantOrderMath.SpreadQuantity(o.Legs);
            row.Cells[colSpread.Index].ToolTipText = o.IsLive
                ? "Live position in account " + o.Account + ", priced from its open price. Click to show or hide the legs. Right-click: Send as Order, Edit as Order."
                : "Click to show or hide the legs. Right-click: Send as Order, Edit as Order, Delete Order.";
            row.Cells[colInclude.Index].ToolTipText = "Include this position in the P&L and Greeks";
            row.Cells[colRemove.Index].ToolTipText = "Delete this position";
            if (o.IsLive) row.Cells[colRemove.Index].Style.CssStyle = Hidden;
            // The dropdown cells stay dropdown cells (read-only here), each holding just its summary text.
            SetComboText(row, colExp.Index, string.Join(" / ", dates));
            SetComboText(row, colStrike.Index, string.Join("/", strikes));
            SetComboText(row, colType.Index, string.Join("/", types));
            row.DefaultCellStyle.BackColor = o.IsLive ? LiveBack : PositionBack;
            row.DefaultCellStyle.ForeColor = o.Included ? Color.Black : Color.Gray;
        }

        private static void SetComboText(DataGridViewRow row, int nCol, string s)
        {
            var c = (DataGridViewComboBoxCell)row.Cells[nCol];
            c.Items.Clear();
            c.Items.Add(s);
            c.Value = s;
        }

        // A cell whose value doesn't fit its column would otherwise pop Wisej's default error dialog; keep the grid
        // working and just log it.
        private void grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            BMSCommon.Common.Log("QuantOrderGrid DataError row " + e.RowIndex + " col " + e.ColumnIndex + ": "
                + (e.Exception == null ? "" : e.Exception.Message));
        }

        // The leg cells the user edits in place: the dropdowns and the quantity.
        private bool IsEditColumn(int nCol)
        {
            return nCol >= 0 && (nCol == colExp.Index || nCol == colStrike.Index || nCol == colType.Index || nCol == colQty.Index);
        }

        private static bool IsPositionRow(RowRef rr)
        {
            return rr != null && rr.Leg == null;
        }

        // Exp / Strike / Type dropdowns for one leg. Returns false if its expiration's strikes aren't loaded yet
        // (the Strike dropdown then holds only the current strike until they are).
        private bool FillDropDowns(DataGridViewRow row, QuantOrderLeg l)
        {
            var cExp = (DataGridViewComboBoxCell)row.Cells[colExp.Index];
            var cStrike = (DataGridViewComboBoxCell)row.Cells[colStrike.Index];
            var cType = (DataGridViewComboBoxCell)row.Cells[colType.Index];

            cExp.Items.Clear();
            if (ChainSource != null)
                foreach (var x in ChainSource.ExpirationChoices()) cExp.Items.Add(ExpLabel(x.Root, x.Date, l.Underlying));
            string sMine = ExpLabel(l.Root, l.Expiration, l.Underlying);
            if (!cExp.Items.Contains(sMine)) cExp.Items.Add(sMine);
            cExp.Value = sMine;

            cStrike.Items.Clear();
            QuantOptionExpiration loaded = ChainSource == null ? null : ChainSource.Cached(l.ExpirationKey);
            if (loaded != null) foreach (var k in loaded.Strikes) cStrike.Items.Add(QuantOrderMath.Px(k.Strike));
            string sStrike = QuantOrderMath.Px(l.Strike);
            if (!cStrike.Items.Contains(sStrike)) cStrike.Items.Add(sStrike);
            cStrike.Value = sStrike;

            cType.Value = l.OptionType;
            return ChainSource == null || loaded != null;
        }

        private async Task LoadStrikesThenRefill(IEnumerable<string> keys)
        {
            var source = ChainSource;
            try
            {
                foreach (string k in keys) await source.GetAsync(k);
            }
            catch (Exception)
            {
                return;   // the dropdown just keeps the current strike
            }
            Application.Update(this, () => { if (!IsDisposed && ChainSource == source) FillRows(); });
        }

        // "17 JUL 26", plus the root when it isn't the underlying ("17 JUL 26 SPXW"), so SPX/SPXW stay distinct.
        private static string ExpLabel(string sRoot, string sDate, string sUnderlying)
        {
            DateTime d = QuantChainCache.ParseDate(sDate);
            string s = d == DateTime.MinValue ? sDate : d.ToString("dd MMM yy", CultureInfo.InvariantCulture).ToUpperInvariant();
            return sRoot != "" && sRoot != sUnderlying ? s + " " + sRoot : s;
        }

        private void UpdateLegPrices()
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                var rr = row.Tag as RowRef;
                if (rr == null) continue;
                if (IsPositionRow(rr))
                {
                    // The spread per unit: natural bid / ask (sell / buy it now), mid; negative = credit.
                    var legs = rr.Order.Legs;
                    double? mid = QuantOrderMath.NetPrice(legs, Mid);
                    double? bid = QuantOrderMath.NetPrice(legs, l => l.Side == QuantOrderLeg.Buy ? Q(l, x => x.Bid) : Q(l, x => x.Ask));
                    double? ask = QuantOrderMath.NetPrice(legs, l => l.Side == QuantOrderLeg.Buy ? Q(l, x => x.Ask) : Q(l, x => x.Bid));
                    row.Cells[colNet.Index].Value = mid.HasValue ? Fmt(Math.Abs(mid.Value)) + (mid.Value < 0 ? " CR" : " DR") : "";
                    row.Cells[colBid.Index].Value = P(bid);
                    row.Cells[colAsk.Index].Value = P(ask);
                    row.Cells[colMark.Index].Value = P(mid);
                    double delta = 0;
                    bool fAll = true;
                    foreach (var l in legs)
                    {
                        QuantQuote lq = QuoteFor(l);
                        if (lq == null || !lq.Delta.HasValue) { fAll = false; break; }
                        delta += l.SignedQuantity * lq.Delta.Value;
                    }
                    row.Cells[colDelta.Index].Value = fAll ? delta.ToString("0.00", CultureInfo.InvariantCulture) : "";
                    continue;
                }
                QuantQuote q = QuoteFor(rr.Leg);
                row.Cells[colBid.Index].Value = q == null ? "" : P(q.Bid);
                row.Cells[colAsk.Index].Value = q == null ? "" : P(q.Ask);
                row.Cells[colMark.Index].Value = q == null ? "" : P(q.Mark ?? q.Mid);
                row.Cells[colDelta.Index].Value = q == null || !q.Delta.HasValue ? "" : q.Delta.Value.ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        private void grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_filling || e.RowIndex < 0) return;
            var rr = grid.Rows[e.RowIndex].Tag as RowRef;
            if (rr == null) return;
            if (IsPositionRow(rr))
            {
                if (e.ColumnIndex == colInclude.Index)
                {
                    rr.Order.Included = !rr.Order.Included;
                    Changed(rr.Order, fPriceReset: false);
                }
                else if (e.ColumnIndex == colSpread.Index)
                {
                    if (!_collapsed.Remove(rr.Order)) _collapsed.Add(rr.Order);
                    FillRows();
                }
                else if (e.ColumnIndex == colRemove.Index && !_readOnly && !rr.Order.IsLive)
                {
                    RemoveOrder(rr.Order);
                }
                return;
            }
            if (_readOnly || rr.Order.IsLive) return;
            // A click on the current cell doesn't start editing (EditOnEnter only does on entering a cell): open it.
            if (IsEditColumn(e.ColumnIndex) && !grid.IsCurrentCellInEditMode) grid.BeginEdit(true);
            if (e.ColumnIndex == colRemove.Index)
            {
                rr.Order.Legs.Remove(rr.Leg);
                Changed(rr.Order);
            }
            else if (e.ColumnIndex == colSide.Index)
            {
                rr.Leg.Side = rr.Leg.Side == QuantOrderLeg.Buy ? QuantOrderLeg.Sell : QuantOrderLeg.Buy;
                Changed(rr.Order);
            }
        }

        private void grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_readOnly || _filling || e.RowIndex < 0 || e.ColumnIndex != colQty.Index) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            var rr = row.Tag as RowRef;
            if (rr == null || IsPositionRow(rr) || rr.Order.IsLive) return;
            var l = rr.Leg;
            string s =(Convert.ToString(row.Cells[colQty.Index].Value) ?? "").Trim();
            int n;
            if (int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) && n != 0 && Math.Abs(n) <= 9999)
            {
                string sOld = l.Side + l.Quantity;
                if (s.StartsWith("-")) l.Side = QuantOrderLeg.Sell;
                else if (s.StartsWith("+")) l.Side = QuantOrderLeg.Buy;
                l.Quantity = Math.Abs(n);
                if (sOld == l.Side + l.Quantity) { FillRows(); return; }   // nothing changed
            }
            else
            {
                AlertBox.Show("Quantity: a whole number, e.g. 1, +10 to buy or -10 to sell.", MessageBoxIcon.Warning);
            }
            Changed(rr.Order);
        }

        // A dropdown changed: point the leg at the chosen expiration / strike / type.
        private async void grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_readOnly || _filling || e.RowIndex < 0 || ChainSource == null) return;
            int c = e.ColumnIndex;
            if (c != colExp.Index && c != colStrike.Index && c != colType.Index) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            var rr = row.Tag as RowRef;
            if (rr == null || IsPositionRow(rr) || rr.Order.IsLive) return;
            var l = rr.Leg;
            string sValue = Convert.ToString(row.Cells[c].Value) ?? "";

            try
            {
                QuantOptionExpiration x;
                decimal dStrike = l.Strike;
                string sType = l.OptionType;
                if (c == colExp.Index)
                {
                    var choice = ChainSource.ExpirationChoices().FirstOrDefault(y => ExpLabel(y.Root, y.Date, l.Underlying) == sValue);
                    if (choice == null || choice.Key == l.ExpirationKey) return;
                    x = await ChainSource.GetAsync(choice.Key);
                }
                else
                {
                    x = await ChainSource.GetAsync(l.ExpirationKey);
                    if (c == colStrike.Index) decimal.TryParse(sValue, NumberStyles.Number, CultureInfo.InvariantCulture, out dStrike);
                    else sType = sValue == QuantOrderLeg.Put ? QuantOrderLeg.Put : QuantOrderLeg.Call;
                }
                QuantOptionStrike k = QuantChainCache.NearestStrike(x, dStrike);
                if (k == null) return;
                if (x.Key == l.ExpirationKey && k.Strike == l.Strike && sType == l.OptionType) return;
                QuantChainCache.Apply(l, x, k, sType);
            }
            catch (Exception ex)
            {
                Application.Update(this, () => AlertBox.Show(ex.Message, MessageBoxIcon.Warning));
                return;
            }
            Application.Update(this, () => { if (!IsDisposed) Changed(rr.Order); });
        }

        private void grid_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            if (!_multi || e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var rr = grid.Rows[e.RowIndex].Tag as RowRef;
            if (rr == null) return;
            _menuOrder = rr.Order;
            e.ContextMenu = rr.Order.IsLive ? _liveMenu : _rowMenu;
        }

        // ---------------- price summary (single mode) ----------------

        private void txtPrice_TextChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            _priceTouched = true;
            if (Legs.Count > 0) ShowEffect(QuantOrderMath.NetPrice(Legs.ToList(), Mid));
            ShowTotal();
            if (OrderChanged != null) OrderChanged();
        }

        // Debit or credit: a negative limit means credit; otherwise the user's pick (clicking the label); otherwise the
        // mid's sign (a mid of 0.00, e.g. a far out-of-the-money vertical, would otherwise always look like a debit).
        private string Effect(double? mid)
        {
            decimal d;
            if (decimal.TryParse((txtPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d) && d < 0) return QuantOrder.Credit;
            if (_effect != null) return _effect;
            return (mid ?? 0) < 0 ? QuantOrder.Credit : QuantOrder.Debit;
        }

        private void ShowEffect(double? mid)
        {
            bool fCredit = Effect(mid) == QuantOrder.Credit;
            lblEffect.Text = fCredit ? QuantOrder.Credit : QuantOrder.Debit;
            lblEffect.ForeColor = fCredit ? Up : Down;
        }

        // Click DEBIT / CREDIT to switch it (the limit is then shown as a positive amount).
        private void lblEffect_Click(object sender, EventArgs e)
        {
            if (_multi || _readOnly || Legs.Count == 0) return;
            double? mid = QuantOrderMath.NetPrice(Legs.ToList(), Mid);
            _effect = Effect(mid) == QuantOrder.Credit ? QuantOrder.Debit : QuantOrder.Credit;
            decimal d;
            if (decimal.TryParse((txtPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d) && d < 0)
                SetPrice(Math.Abs(d).ToString("0.00", CultureInfo.InvariantCulture));
            _priceTouched = true;
            ShowEffect(mid);
            ShowTotal();
            if (OrderChanged != null) OrderChanged();
        }

        private void ShowSummary()
        {
            if (_multi) return;
            var legs = Legs.ToList();
            if (legs.Count == 0)
            {
                lblNat.Text = "Click a Bid (sell) or Ask (buy) in the chain to add a leg.";
                lblEffect.Text = "";
                lblTotal.Text = "";
                SetPrice("");
                return;
            }
            double? mid = QuantOrderMath.NetPrice(legs, Mid);
            // Natural prices: buy legs at the ask / sell legs at the bid is what you'd pay right now (and the reverse).
            double? payNow = QuantOrderMath.NetPrice(legs, l => l.Side == QuantOrderLeg.Buy ? Q(l, q => q.Ask) : Q(l, q => q.Bid));
            double? sellNow = QuantOrderMath.NetPrice(legs, l => l.Side == QuantOrderLeg.Buy ? Q(l, q => q.Bid) : Q(l, q => q.Ask));
            bool fCredit = (mid ?? 0) < 0;
            ShowEffect(mid);

            if (!mid.HasValue)
            {
                lblNat.Text = QuantOrderMath.SpreadName(legs) + "   waiting for quotes...";
            }
            else
            {
                // Shown as positive amounts: for a credit, "bid" is the least you'd receive.
                double b = fCredit ? -payNow.GetValueOrDefault() : sellNow.GetValueOrDefault();
                double a = fCredit ? -sellNow.GetValueOrDefault() : payNow.GetValueOrDefault();
                lblNat.Text = QuantOrderMath.SpreadName(legs) + " x" + QuantOrderMath.SpreadQuantity(legs)
                    + "    Bid " + Fmt(b) + "    Mid " + Fmt(Math.Abs(mid.Value)) + "    Ask " + Fmt(a);
                // The limit follows the mid, but at most once a minute (a price jumping while you read it is no use);
                // right away when the legs changed or the box is empty.
                if (!_priceTouched && (DateTime.UtcNow - _priceSetUtc >= PriceRefresh || string.IsNullOrWhiteSpace(txtPrice.Text)))
                {
                    SetPrice(Fmt(Math.Abs(mid.Value)));
                    _priceSetUtc = DateTime.UtcNow;
                }
            }
            ShowTotal();
        }

        private void ShowTotal()
        {
            if (_multi) return;
            if (Legs.Count == 0) { lblTotal.Text = ""; return; }
            QuantOrder o = BuildOrder();
            lblTotal.Text = "Total " + (o.PriceEffect == QuantOrder.Credit ? "CR" : "DR") + " "
                + o.TotalAmount.ToString("$#,##0.00", CultureInfo.InvariantCulture);
        }

        private void SetPrice(string s)
        {
            _filling = true;
            try { txtPrice.Text = s; }
            finally { _filling = false; }
        }

        // ---------------- quotes ----------------

        // Streams every leg of every order (only re-subscribes when the set of options changed).
        private async Task Resubscribe()
        {
            var symbols = _orders.SelectMany(o => o.Legs).Select(l => l.StreamerSymbol).Where(s => s != "").Distinct().OrderBy(s => s).ToArray();
            string sKey = string.Join(",", symbols);
            if (sKey == _subscribedKey && _stream != null) return;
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
                _batcher = new QuantQuoteBatcher(this, ApplyQuotes);
                _stream = QuantStream.Subscribe(symbols, _batcher.Add);
            });
        }

        private void ApplyQuotes(List<QuantQuote> quotes)
        {
            foreach (var q in quotes) _quotes[q.Symbol] = q;
            UpdateLegPrices();
            ShowSummary();
            if (QuotesUpdated != null) QuotesUpdated();
        }

        private void StopStream()
        {
            if (_stream != null) { _stream.Dispose(); _stream = null; }
            if (_batcher != null) { _batcher.Dispose(); _batcher = null; }
            _subscribedKey = "";
        }

        private double? Mid(QuantOrderLeg l)
        {
            return Q(l, q => q.Mark ?? q.Mid);
        }

        private double? Q(QuantOrderLeg l, Func<QuantQuote, double?> pick)
        {
            QuantQuote q = QuoteFor(l);
            return q == null ? null : pick(q);
        }

        private static string P(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
        }

        private static string Fmt(double d)
        {
            return d.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
