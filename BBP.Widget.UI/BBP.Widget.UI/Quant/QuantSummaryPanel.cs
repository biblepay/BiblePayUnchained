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
    // Summary tab: everything held in the broker accounts, one row per symbol with its totals (contracts, shares, net
    // delta, gamma, theta, vega, P/L), its legs folded underneath (click the symbol to show them). The wrench on a
    // symbol opens the Toolbox on it; double-click opens it on the Analyze tab. Only for users who may place orders.
    // Loaded when the tab is shown and every minute while it stays shown (TastyTrade positions + MarketDataHub Greeks).
    public partial class QuantSummaryPanel : UserControl
    {
        // The wrench on a symbol: open the Toolbox on it.  A symbol to open on the Analyze tab.
        public event Action<string> ToolboxRequested;
        public event Action<string> AnalyzeRequested;
        // Get Me Out on a symbol (the button on a profit alert row, or the right-click menu).
        public event Action<string> GetMeOutRequested;

        // Profit alert: the user's thresholds (gear), each symbol's recent P/L for the jump test, and the symbols
        // already announced (a popup once per symbol until its alert clears).
        private QuantUserSettings _settings = new QuantUserSettings();
        private readonly Dictionary<string, List<Tuple<DateTime, double>>> _pnlHistory = new Dictionary<string, List<Tuple<DateTime, double>>>(StringComparer.Ordinal);
        private readonly HashSet<string> _profitAnnounced = new HashSet<string>(StringComparer.Ordinal);
        private readonly DataGridViewTextBoxColumn colExit = new DataGridViewTextBoxColumn();
        private static readonly Color ProfitBack = Color.FromArgb(0xd7, 0xf5, 0xdd);
        private static readonly Color ProfitFore = Color.FromArgb(0x0b, 0x6b, 0x2e);

        private readonly HashSet<string> _expanded = new HashSet<string>(StringComparer.Ordinal);
        private readonly ContextMenu _menu = new ContextMenu();
        private string _menuSymbol = "";
        private QuantSummaryResponse _last;
        private bool _busy;

        private const string Hidden = "visibility:hidden";
        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color ParentBack = Color.FromArgb(0xf4, 0xf6, 0xf8);
        private static readonly Color AlertParentBack = Color.FromArgb(0xfd, 0xe2, 0xdf);
        private static readonly Color AlertLegBack = Color.FromArgb(0xf9, 0xc6, 0xc0);
        private static readonly Color AlertFore = Color.FromArgb(0xa5, 0x1d, 0x15);

        // Symbols opened automatically for an alert (once, so they can be closed again).
        private readonly HashSet<string> _autoExpanded = new HashSet<string>(StringComparer.Ordinal);

        public QuantSummaryPanel()
        {
            InitializeComponent();
            foreach (DataGridViewColumn c in grid.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;   // legs stay under their symbol
            _menu.MenuItems.Add(new MenuItem("Open on Analyze tab", (s, e) => Raise(AnalyzeRequested, _menuSymbol)));
            _menu.MenuItems.Add(new MenuItem("Toolbox...", (s, e) => Raise(ToolboxRequested, _menuSymbol)));
            _menu.MenuItems.Add(new MenuItem("Get Me Out (close it all)...", (s, e) => Raise(GetMeOutRequested, _menuSymbol)));
            grid.CellContextMenuNeeded += grid_CellContextMenuNeeded;

            // The Get Me Out button: shown only on a profit alert row.
            colExit.HeaderText = " ";
            colExit.Name = "colExit";
            colExit.Width = 110;
            colExit.ReadOnly = true;
            colExit.SortMode = DataGridViewColumnSortMode.NotSortable;
            colExit.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.Columns.Insert(colTool.Index + 1, colExit);
            BuildStress();
        }

        // QuantMain: the tab was shown (load now, then every minute) / hidden (stop refreshing, unless profit alerts
        // are on: then it keeps checking in the background and pops up an alert wherever the user is).
        public async Task StartAsync()
        {
            timerRefresh.Start();
            await LoadAsync();
        }

        public void Stop()
        {
            if (!_settings.ProfitAlertsOn) timerRefresh.Stop();
        }

        // QuantMain, once it knows the user holds broker positions: start watching for profit alerts in the background.
        public async Task WatchAsync()
        {
            _settings = await QuantUserSettingsCache.GetAsync();
            if (!_settings.ProfitAlertsOn) return;
            timerRefresh.Start();
            await LoadAsync();
        }

        private async void timerRefresh_Tick(object sender, EventArgs e)
        {
            await LoadAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadAsync();
        }

        private void btnExpand_Click(object sender, EventArgs e)
        {
            if (_last == null) return;
            bool fAll = _last.Positions.All(p => _expanded.Contains(p.Underlying));
            _expanded.Clear();
            if (!fAll) foreach (var p in _last.Positions) _expanded.Add(p.Underlying);
            ApplyExpanded();
        }

        private async Task LoadAsync()
        {
            if (_busy) return;
            _busy = true;
            if (_last == null) Status("Loading positions and live Greeks...", Color.Gray);
            try
            {
                _settings = await QuantUserSettingsCache.GetAsync();   // the gear may have changed the thresholds
                QuantSummaryResponse r = await Quant.GetPositionSummary();
                Application.Update(this, () => Show(r));
            }
            finally
            {
                _busy = false;
            }
        }

        private void Show(QuantSummaryResponse r)
        {
            if (IsDisposed) return;
            if (!String.IsNullOrEmpty(r.Error))
            {
                Status(r.Error, Down);
                return;
            }
            _last = r;
            string sSelected = SelectedKey();
            grid.Rows.Clear();
            foreach (QuantSummaryPosition p in r.Positions)
            {
                DataGridViewRow row = grid.Rows[grid.Rows.Add()];
                row.Tag = p;
                row.DefaultCellStyle.BackColor = ParentBack;
                row.DefaultCellStyle.Font = new Font("@defaultBold", 13F, FontStyle.Bold, GraphicsUnit.Pixel);
                row.Cells[colSymbol.Index].Value = p.Underlying;
                row.Cells[colQty.Index].Value = (p.Contracts > 0 ? p.Contracts + " contract" + (p.Contracts == 1 ? "" : "s") : "")
                    + (p.Shares != 0 ? (p.Contracts > 0 ? ", " : "") + Signed(p.Shares) + " sh" : "");
                row.Cells[colPrice.Index].Value = p.Price.HasValue ? Px(p.Price.Value) : "-";
                Greeks(row, p.Delta, p.Gamma, p.Theta, p.Vega, p.PnL);
                if (p.MissingGreeks > 0)
                {
                    row.Cells[colDelta.Index].ToolTipText = p.MissingGreeks + " leg(s) have no live Greeks yet and aren't in the totals.";
                    row.Cells[colDelta.Index].Style.BackColor = Color.FromArgb(0xfd, 0xf2, 0xe0);
                }
                if (p.MissingMarks > 0) row.Cells[colPnl.Index].ToolTipText = p.MissingMarks + " leg(s) have no mark or open price and aren't in the P/L.";
                row.Cells[colExp.Index].Value = p.DaysToNextExpiration.HasValue ? p.NextExpiration + " (" + p.DaysToNextExpiration + "d)" : "";
                if (p.DaysToNextExpiration <= 7) row.Cells[colExp.Index].Style.ForeColor = Down;
                row.Cells[colAccount.Index].Value = p.Accounts;
                row.Cells[colTool.Index].ToolTipText = "Toolbox for " + p.Underlying;
                row.Cells[colStress.Index].ToolTipText = "Stress test " + p.Underlying + " alone (-50% .. +50%), to hedge it";
                if (p.Alerts > 0)
                {
                    // Early assignment risk: the symbol row goes red, and opens once so the leg shows.
                    row.DefaultCellStyle.BackColor = AlertParentBack;
                    row.DefaultCellStyle.ForeColor = AlertFore;
                    row.Cells[colSymbol.Index].Value = "⚠ " + p.Underlying;
                    row.Cells[colSymbol.Index].ToolTipText = p.Alerts + " short put" + (p.Alerts == 1 ? "" : "s") + " at risk of early assignment: open the legs.";
                    if (_autoExpanded.Add(p.Underlying)) _expanded.Add(p.Underlying);
                }
                else _autoExpanded.Remove(p.Underlying);   // alerts again later: open it again

                // Profit alert: green (red early-assignment colors win), the Get Me Out button, a popup the first time.
                string sProfit = ProfitAlert(p, r.AtUtc);
                if (sProfit != "")
                {
                    if (p.Alerts == 0)
                    {
                        row.DefaultCellStyle.BackColor = ProfitBack;
                        row.DefaultCellStyle.ForeColor = ProfitFore;
                        row.Cells[colSymbol.Index].Value = "▲ " + p.Underlying;
                        row.Cells[colSymbol.Index].ToolTipText = sProfit;
                    }
                    row.Cells[colPnl.Index].ToolTipText = sProfit;
                    var exit = row.Cells[colExit.Index];
                    exit.Value = "Get Me Out";
                    exit.ToolTipText = sProfit + "\r\nClick to close the whole position (Close Entire Position).";
                    exit.Style.BackColor = Color.FromArgb(0xd9, 0x30, 0x25);
                    exit.Style.ForeColor = Color.White;
                    exit.Style.CssStyle = "cursor:pointer;border-radius:4px";
                    if (_profitAnnounced.Add(p.Underlying))
                        AlertBox.Show(p.Underlying + ": " + sProfit + " Get Me Out is on its Summary tab row.",
                            MessageBoxIcon.Information, true, ContentAlignment.TopRight, 15000);
                }
                else _profitAnnounced.Remove(p.Underlying);

                foreach (QuantSummaryLeg l in p.Legs)
                {
                    DataGridViewRow c = grid.Rows[grid.Rows.Add()];
                    c.Tag = l;
                    c.Cells[colSymbol.Index].Value = "      " + l.Description;
                    c.Cells[colQty.Index].Value = Signed(l.Quantity) + (l.Kind == QuantSummaryLeg.Stock ? " sh" : "");
                    c.Cells[colQty.Index].Style.ForeColor = l.Quantity < 0 ? Down : Up;
                    c.Cells[colPrice.Index].Value = l.Mark.HasValue ? Px(l.Mark.Value) : "-";
                    c.Cells[colPrice.Index].ToolTipText = (l.OpenPrice.HasValue ? "Opened at " + Px(l.OpenPrice.Value) + " (average)" : "")
                        + (l.Extrinsic.HasValue ? (l.OpenPrice.HasValue ? "\r\n" : "") + "Extrinsic " + Px(l.Extrinsic.Value) : "")
                        + (l.Kind == QuantSummaryLeg.Option ? (l.American ? "  (American)" : "  (European)") : "");
                    Greeks(c, l.Delta, l.Gamma, l.Theta, l.Vega, l.PnL);
                    c.Cells[colExp.Index].Value = l.Kind == QuantSummaryLeg.Option ? l.DaysToExpiration + "d" : "";
                    c.Cells[colAccount.Index].Value = l.Account;
                    c.Cells[colTool.Index].Style.CssStyle = Hidden;
                    c.Cells[colStress.Index].Style.CssStyle = Hidden;
                    c.Cells[colExit.Index].Value = "";
                    c.Cells[colExpand.Index].Value = "";
                    if (l.Alert != "")
                    {
                        c.DefaultCellStyle.BackColor = AlertLegBack;
                        c.DefaultCellStyle.ForeColor = AlertFore;
                        c.DefaultCellStyle.Font = new Font("@defaultBold", 13F, FontStyle.Bold, GraphicsUnit.Pixel);
                        c.Cells[colSymbol.Index].Value = "    ⚠ " + l.Description;
                        foreach (DataGridViewCell x in c.Cells) x.ToolTipText = l.Alert;
                    }
                }
            }
            ApplyExpanded();
            Reselect(sSelected);

            lblTotals.Text = Totals(r);
            lblEmpty.Visible = r.Positions.Count == 0;
            UpdateStress();
            int nProfit = grid.Rows.Cast<DataGridViewRow>().Count(x => x.Tag is QuantSummaryPosition && Convert.ToString(x.Cells[colExit.Index].Value) != "");
            Status(r.Positions.Count + " symbol" + (r.Positions.Count == 1 ? "" : "s") + ", updated "
                + r.AtUtc.ToLocalTime().ToString("h:mm:ss tt", CultureInfo.InvariantCulture) + "."
                + (nProfit > 0 ? "  " + nProfit + " profit alert" + (nProfit == 1 ? "" : "s") + ": take it with Get Me Out." : "")
                + (r.Note != "" ? "  " + r.Note : "") + "  Click a symbol for its legs; the wrench opens the Toolbox.",
                r.Positions.Any(p => p.Alerts > 0) ? Down : nProfit > 0 ? ProfitFore : r.Note != "" ? Color.FromArgb(0xb0, 0x60, 0x00) : Color.Gray);
        }

        // Why this symbol's profit alert is on ("" when it isn't). Every load (with every mark in) adds to its P/L
        // history for the jump test. Positions with a leg missing a mark are skipped: their P/L isn't the whole story.
        private string ProfitAlert(QuantSummaryPosition p, DateTime atUtc)
        {
            var s = _settings;
            if (!s.ProfitAlertsOn || p.MissingMarks > 0 || p.Legs.Count == 0) return "";

            List<Tuple<DateTime, double>> h;
            if (!_pnlHistory.TryGetValue(p.Underlying, out h)) _pnlHistory[p.Underlying] = h = new List<Tuple<DateTime, double>>();
            if (h.Count == 0 || h[h.Count - 1].Item1 != atUtc) h.Add(Tuple.Create(atUtc, p.PnL));
            DateTime since = atUtc.AddMinutes(-Math.Max(1, s.ProfitJumpMinutes));
            h.RemoveAll(x => x.Item1 < since);

            var why = new List<string>();
            if (s.ProfitAlertDollars > 0 && p.PnL >= (double)s.ProfitAlertDollars)
                why.Add("up " + Money(p.PnL) + " (alert at " + Money((double)s.ProfitAlertDollars) + ")");
            double basis = Math.Abs(p.OpenValue);
            if (s.ProfitAlertPercent > 0 && basis >= 1)
            {
                double pct = p.PnL / basis * 100;
                if (pct >= (double)s.ProfitAlertPercent)
                    why.Add("up " + pct.ToString("0", CultureInfo.InvariantCulture) + "% of the " + Money(basis) + (p.OpenValue < 0 ? " credit" : " debit")
                        + " (alert at " + s.ProfitAlertPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%)");
            }
            if (s.ProfitJumpDollars > 0 && h.Count > 1)
            {
                double low = h.Min(x => x.Item2);
                if (p.PnL - low >= (double)s.ProfitJumpDollars)
                    why.Add("jumped " + Money(p.PnL - low) + " in the last " + s.ProfitJumpMinutes + " min");
            }
            return why.Count == 0 ? "" : "Profit alert: " + string.Join("; ", why) + ".";
        }

        // Shows each symbol's legs when it is expanded, and the arrow that says so.
        private void ApplyExpanded()
        {
            bool fShow = false;
            foreach (DataGridViewRow row in grid.Rows)
            {
                var p = row.Tag as QuantSummaryPosition;
                if (p != null)
                {
                    fShow = _expanded.Contains(p.Underlying);
                    row.Cells[colExpand.Index].Value = p.Legs.Count == 0 ? "" : fShow ? "▾" : "▸";
                }
                else row.Visible = fShow;
            }
            btnExpand.Text = _last != null && _last.Positions.Count > 0 && _last.Positions.All(p => _expanded.Contains(p.Underlying))
                ? "Collapse all" : "Expand all";
        }

        // Account balances (only those the user turned on in the gear; the API sends nothing otherwise), then the totals.
        private static string Totals(QuantSummaryResponse r)
        {
            string sBal = Balances(r);
            string sPos = PositionTotals(r);
            return sBal == "" ? sPos : sPos == "" ? sBal : sBal + "&nbsp;&nbsp;&nbsp;<span style='color:#ccc'>|</span>&nbsp;&nbsp;&nbsp;" + sPos;
        }

        // "Net Liq $123,456.78  Option BP $45,678.90": every account added up; hover for each account.
        private static string Balances(QuantSummaryResponse r)
        {
            var b = r.Balances ?? new List<QuantAccountBalance>();
            var parts = new List<string>();
            Func<string, Func<QuantAccountBalance, decimal?>, string> one = (sName, get) =>
            {
                var have = b.Where(x => get(x).HasValue).ToList();
                if (have.Count == 0) return null;
                decimal sum = have.Sum(x => get(x).Value);
                string sTip = string.Join("&#10;", have.Select(x => WebUtility.HtmlEncode(x.Account) + ": " + Dollars(get(x).Value)));
                return "<span title='" + sTip + "'><span style='color:#888'>" + sName + "</span> <b>" + Dollars(sum) + "</b></span>";
            };
            string s1 = one("Net Liq", x => x.NetLiquidation);
            string s2 = one("Option BP", x => x.OptionBuyingPower);
            if (s1 != null) parts.Add(s1);
            if (s2 != null) parts.Add(s2);
            return string.Join("&nbsp;&nbsp;&nbsp;", parts);
        }

        private static string Dollars(decimal d)
        {
            return (d < 0 ? "-$" : "$") + Math.Abs(d).ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        private static string PositionTotals(QuantSummaryResponse r)
        {
            if (r.Positions.Count == 0) return "";
            double d = r.Positions.Sum(p => p.Delta), t = r.Positions.Sum(p => p.Theta), v = r.Positions.Sum(p => p.Vega), pl = r.Positions.Sum(p => p.PnL);
            Func<double, string> color = x => x > 0 ? "#1e8e3e" : x < 0 ? "#d93025" : "#555";
            Func<string, string, double, string> item = (k, s, x) =>
                "<span style='color:#888'>" + k + "</span> <b style='color:" + color(x) + "'>" + WebUtility.HtmlEncode(s) + "</b>";
            return "All positions:&nbsp;&nbsp;" + string.Join("&nbsp;&nbsp;&nbsp;", new[]
            {
                item("Delta", Num(d), d),
                item("Theta", Money(t) + "/day", t),
                item("Vega", Money(v), v),
                item("P/L", Money(pl), pl),
            }) + "&nbsp;&nbsp;&nbsp;<span style='color:#888'>(delta adds each symbol's shares as they are, not beta-weighted)</span>";
        }

        private void Greeks(DataGridViewRow row, double? d, double? g, double? t, double? v, double? pl)
        {
            Cell(row.Cells[colDelta.Index], d, Num(d), false);
            Cell(row.Cells[colGamma.Index], g, g.HasValue ? g.Value.ToString("+#,0.0;-#,0.0;0", CultureInfo.InvariantCulture) : "-", false);
            Cell(row.Cells[colTheta.Index], t, Money(t), true);
            Cell(row.Cells[colVega.Index], v, Money(v), false);
            Cell(row.Cells[colPnl.Index], pl, Money(pl), true);
        }

        private static void Cell(DataGridViewCell c, double? x, string s, bool fColor)
        {
            c.Value = s;
            if (fColor && x.HasValue && Math.Round(x.Value) != 0) c.Style.ForeColor = x.Value > 0 ? Up : Down;
        }

        private static string Num(double? d)
        {
            return d.HasValue ? d.Value.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture) : "-";
        }

        private static string Money(double? d)
        {
            return d.HasValue ? d.Value.ToString("+$#,0;-$#,0;$0", CultureInfo.InvariantCulture) : "-";
        }

        private static string Signed(int n)
        {
            return (n > 0 ? "+" : "") + n.ToString("#,0", CultureInfo.InvariantCulture);
        }

        private static string Px(double d)
        {
            return d.ToString("#,0.00", CultureInfo.InvariantCulture);
        }

        // Keeps the selection on the same symbol / leg across a refresh.
        private string SelectedKey()
        {
            if (grid.SelectedRows.Count == 0) return "";
            object t = grid.SelectedRows[0].Tag;
            var p = t as QuantSummaryPosition;
            if (p != null) return "P|" + p.Underlying;
            var l = t as QuantSummaryLeg;
            return l != null ? "L|" + l.Account + "|" + l.Symbol : "";
        }

        private void Reselect(string sKey)
        {
            if (sKey == "") return;
            foreach (DataGridViewRow row in grid.Rows)
            {
                var p = row.Tag as QuantSummaryPosition;
                var l = row.Tag as QuantSummaryLeg;
                string k = p != null ? "P|" + p.Underlying : l != null ? "L|" + l.Account + "|" + l.Symbol : "";
                if (k == sKey && row.Visible) { row.Selected = true; return; }
            }
        }

        private string SymbolOf(int nRow)
        {
            if (nRow < 0 || nRow >= grid.Rows.Count) return "";
            object t = grid.Rows[nRow].Tag;
            var p = t as QuantSummaryPosition;
            if (p != null) return p.Underlying;
            for (int i = nRow - 1; i >= 0; i--)   // a leg: its symbol is the row above it
            {
                p = grid.Rows[i].Tag as QuantSummaryPosition;
                if (p != null) return p.Underlying;
            }
            return "";
        }

        private void grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var p = grid.Rows[e.RowIndex].Tag as QuantSummaryPosition;
            if (p == null) return;
            if (e.ColumnIndex == colTool.Index) { Raise(ToolboxRequested, p.Underlying); return; }
            if (e.ColumnIndex == colStress.Index) { OpenStress(p.Underlying); return; }
            if (e.ColumnIndex == colExit.Index)
            {
                if (Convert.ToString(grid.Rows[e.RowIndex].Cells[colExit.Index].Value) != "") Raise(GetMeOutRequested, p.Underlying);
                return;
            }
            if (e.ColumnIndex == colExpand.Index || e.ColumnIndex == colSymbol.Index)
            {
                if (!_expanded.Remove(p.Underlying)) _expanded.Add(p.Underlying);
                ApplyExpanded();
            }
        }

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == colTool.Index || e.ColumnIndex == colExpand.Index || e.ColumnIndex == colExit.Index
                || e.ColumnIndex == colStress.Index) return;
            string s = SymbolOf(e.RowIndex);
            if (s != "") Raise(AnalyzeRequested, s);
        }

        private void grid_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            string s = SymbolOf(e.RowIndex);
            if (s == "") return;
            _menuSymbol = s;
            grid.Rows[e.RowIndex].Selected = true;
            e.ContextMenu = _menu;
        }

        private static void Raise(Action<string> a, string s)
        {
            if (a != null && !String.IsNullOrEmpty(s)) a(s);
        }

        private void Status(string s, Color c)
        {
            lblStatus.Text = s;
            lblStatus.ForeColor = c;
        }
    }
}
