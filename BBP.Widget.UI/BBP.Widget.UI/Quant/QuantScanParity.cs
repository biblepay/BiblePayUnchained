using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Scan type 2: hard-to-borrow put-call parity. The same list picker as the IV scan; its own filters and grid,
    // shown in place of the IV ones when the scan type is switched. The API does the work (ParityScanService):
    // the borrow rate the options imply, near the money, for the expirations nearest 30/60/90 days, against the
    // broker's borrow rate. Built in code (no designer) so the IV scan's designer file stays as it was.
    public partial class QuantScanPanel
    {
        private ComboBox cboType;
        private CheckBox chkEasy, chkExec;
        private Label lblGap, lblPrice, lblRange;
        private NumericUpDown nudGap, nudPrice, nudRange;
        private DataGridView gridParity;
        private DataGridViewTextBoxColumn pSymbol, pPrice, pLend, pBorrow, pImplied, pLow, pHigh, pGap, pEdge, pExp, pE1, pE2, pE3, pDiv, pLiq, pNote;
        private QuantParityResponse _lastParity;

        private bool ParityMode { get { return cboType != null && cboType.SelectedIndex == 1; } }

        private void BuildParity()
        {
            cboType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(488, 7), Size = new Size(210, 30), Name = "cboType" };
            cboType.Items.AddRange(new object[] { "IV metrics", "Hard-to-borrow parity", "CANSLIM growth" });
            cboType.SelectedIndex = 0;
            cboType.ToolTipText = "IV metrics: IV rank, percentile and term structure.  Hard-to-borrow parity: the borrow rate the options imply, against the broker's.  "
                + "CANSLIM growth: EPS and sales growth, ROE (SEC filings), relative strength and liquidity.";
            cboType.SelectedIndexChanged += cboType_SelectedIndexChanged;
            panelTop.Controls.Add(cboType);
            lblStatus.Left = 708;
            lblStatus.Width = Math.Max(200, panelTop.Width - 718);

            chkEasy = new CheckBox { Location = new Point(10, 48), Size = new Size(180, 26), Text = "Include easy to borrow", Visible = false };
            chkEasy.ToolTipText = "Also scan names the broker marks easy to borrow (finds parity gaps the broker's rate doesn't show). Rescan after changing.";
            chkEasy.CheckedChanged += (s, e) => { if (!_filling) SaveSoon(); };
            lblGap = new Label { Location = new Point(196, 50), Size = new Size(44, 20), Text = "Gap ≥", Visible = false };
            nudGap = new NumericUpDown { Location = new Point(240, 46), Size = new Size(54, 30), Maximum = 1000, Increment = 5, Visible = false };
            nudGap.ToolTipText = "Only names whose implied borrow differs from the broker's rate by at least this many points";
            nudGap.ValueChanged += Filter_Changed;
            chkExec = new CheckBox { Location = new Point(464, 48), Size = new Size(240, 26), Text = "Only gaps beyond the spread", Visible = false };
            chkExec.ToolTipText = "Only reversals and conversions: the broker's rate is outside the implied range you get when crossing the bid/ask";
            chkExec.CheckedChanged += Filter_Changed;
            lblPrice = new Label { Location = new Point(712, 50), Size = new Size(56, 20), Text = "Price ≥", Visible = false };
            nudPrice = new NumericUpDown { Location = new Point(768, 46), Size = new Size(66, 30), Maximum = 10000, Value = 10, Visible = false };
            nudPrice.ToolTipText = "Only underlyings at least this price, $. Applied before the 100-name cap, so rescan after lowering it. "
                + "Under about $10 a one-tick option spread swamps the implied borrow.";
            nudPrice.ValueChanged += Filter_Changed;
            lblRange = new Label { Location = new Point(842, 50), Size = new Size(78, 20), Text = "Max range", Visible = false };
            nudRange = new NumericUpDown { Location = new Point(920, 46), Size = new Size(70, 30), Maximum = 10000, Value = 50, Increment = 10, Visible = false };
            nudRange.ToolTipText = "Hide names whose High - Low (how far the bid/ask spread alone moves the implied borrow) is wider than this many points; 0 = any";
            nudRange.ValueChanged += Filter_Changed;
            // Each scan type's own filters live in a row panel of their own, shown or hidden as a whole (hiding the
            // controls one by one left an IV filter showing through the parity ones). Liquidity and Find are shared
            // and stay on panelTop, in front of both rows.
            panelIvRow = RowPanel("panelIvRow");
            foreach (Control c in new Control[] { lblIvr, nudIvr, lblIvp, nudIvp, cboTerm, chkIvHv, chkEarn, nudEarn, lblDays })
            {
                panelTop.Controls.Remove(c);
                c.Top -= RowTop;
                panelIvRow.Controls.Add(c);
            }
            panelParityRow = RowPanel("panelParityRow");
            panelParityRow.Visible = false;
            foreach (Control c in new Control[] { chkEasy, lblGap, nudGap, chkExec, lblPrice, nudPrice, lblRange, nudRange })
            {
                c.Top -= RowTop;
                c.Visible = true;
                panelParityRow.Controls.Add(c);
            }
            panelTop.Controls.Add(panelIvRow);
            panelTop.Controls.Add(panelParityRow);
            panelIvRow.SendToBack();
            panelParityRow.SendToBack();

            gridParity = new DataGridView
            {
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, Dock = DockStyle.Fill,
                MultiSelect = false, Name = "gridParity", ReadOnly = true, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, Visible = false,
            };
            gridParity.RowTemplate.Height = 26;
            pSymbol = Col("pSymbol", "Symbol", 80, null, typeof(string), "Double-click to open it on the Analyze tab; right-click for more");
            pPrice = Col("pPrice", "Price", 76, "#,0.00", typeof(double), "The underlying price used");
            pLend = Col("pLend", "Lendability", 110, null, typeof(string), "The broker's lendability");
            pBorrow = Col("pBorrow", "Borrow %", 76, "0.00", typeof(double), "The broker's borrow rate, % a year (n/a: hard to borrow, but the broker publishes no rate)");
            pBorrow.DefaultCellStyle.NullValue = "n/a";
            pImplied = Col("pImplied", "Implied %", 80, "0.00", typeof(double), "The borrow rate the options imply from the mids, % a year (the best-quoted expiration, see Exp)");
            pLow = Col("pLow", "Low", 64, "0.00", typeof(double), "Implied borrow when crossing the spread one way (call ask - put bid)");
            pHigh = Col("pHigh", "High", 64, "0.00", typeof(double), "Implied borrow when crossing the spread the other way (call bid - put ask)");
            pGap = Col("pGap", "Gap", 66, "+0.00;-0.00;0.00", typeof(double), "Implied minus the broker's rate, points: above 0 the puts are rich (options price more borrow than you'd pay)");
            pEdge = Col("pEdge", "Edge", 100, null, typeof(string), "Reversal: the broker's rate is below Low (short stock, buy call, sell put).  Conversion: above High (long stock, sell call, buy put).  Within spread: the gap doesn't survive the bid/ask.");
            pExp = Col("pExp", "Exp", 76, "MMM d", typeof(DateTime), "The expiration Implied, Low and High are from");
            pE1 = Col("pE1", "~30d", 64, "0.00", typeof(double), "Implied borrow, expiration nearest 30 days (hover for details)");
            pE2 = Col("pE2", "~60d", 64, "0.00", typeof(double), "Implied borrow, expiration nearest 60 days (hover for details)");
            pE3 = Col("pE3", "~90d", 64, "0.00", typeof(double), "Implied borrow, expiration nearest 90 days (hover for details)");
            pDiv = Col("pDiv", "Div %", 58, "0.00", typeof(double), "Dividend yield, taken out of the implied borrow");
            pLiq = Col("pLiq", "Liq", 54, "0 ★", typeof(int), "TastyTrade's option liquidity rating, 0 to 4 stars");
            pNote = Col("pNote", "Note", 100, null, typeof(string), "");
            pNote.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            pLiq.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            gridParity.Columns.AddRange(new DataGridViewColumn[] { pSymbol, pPrice, pLend, pBorrow, pImplied, pLow, pHigh, pGap, pEdge, pExp, pE1, pE2, pE3, pDiv, pLiq, pNote });
            gridParity.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= gridParity.Rows.Count) return;
                var x = gridParity.Rows[e.RowIndex].Tag as QuantParityRow;
                if (x != null) Choose(x.Symbol, "analyze");
            };
            gridParity.CellContextMenuNeeded += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= gridParity.Rows.Count) return;
                var x = gridParity.Rows[e.RowIndex].Tag as QuantParityRow;
                if (x == null) return;
                _menuSymbol = x.Symbol;
                gridParity.Rows[e.RowIndex].Selected = true;
                e.ContextMenu = _menu;
            };
            Controls.Add(gridParity);
            gridParity.BringToFront();
            lblEmpty.BringToFront();
            BuildCanslim();
        }

        private const int RowTop = 40;   // the filter row's top within panelTop
        private Panel panelIvRow, panelParityRow;

        private Panel RowPanel(string sName)
        {
            return new Panel
            {
                Name = sName, Location = new Point(0, RowTop), Size = new Size(panelTop.Width, panelTop.Height - RowTop),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            };
        }

        private static DataGridViewTextBoxColumn Col(string sName, string sHeader, int nWidth, string sFormat, Type t, string sTip)
        {
            var c = new DataGridViewTextBoxColumn { Name = sName, HeaderText = sHeader, Width = nWidth, ValueType = t, ToolTipText = sTip };
            if (sFormat != null) c.DefaultCellStyle.Format = sFormat;
            if (t == typeof(double)) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            return c;
        }

        private void cboType_SelectedIndexChanged(object sender, EventArgs e)
        {
            ShowType();
            if (_filling) return;
            SwapUniverse();
            SaveSoon();
            if (CanslimMode && _lastCanslim == null) Status("Press Scan to run the CANSLIM scan (the first run of the day fetches SEC filings and a year of candles, so it can take a minute or two).", Color.Gray);
            else if (CanslimMode) FillCanslim();
            else if (ParityMode && _lastParity == null) Status("Press Scan to run the parity scan (it quotes options for every hard-to-borrow name, so it can take a minute).", Color.Gray);
            else if (ParityMode) FillParity();
            else if (_last != null) Fill();
            else { var t = ScanAsync(); }
        }

        // Shows the controls and grid of the selected scan type.
        private void ShowType()
        {
            int n = cboType.SelectedIndex;
            panelIvRow.Visible = n == 0;
            panelParityRow.Visible = n == 1;
            panelCanslimRow.Visible = n == 2;
            lblLiq.Visible = cboLiq.Visible = n != 2;   // option liquidity: not a CANSLIM measure
            txtFind.Left = n == 0 ? 1058 : n == 1 ? 1000 : 1112;   // CANSLIM's row is wider
            txtFind.Width = n == 0 ? 130 : 150;
            grid.Visible = n == 0;
            gridParity.Visible = n == 1;
            gridCanslim.Visible = n == 2;
            lblEmpty.Visible = false;
            btnScan.ToolTipText = n == 1 ? "Run the parity scan (quotes are at most 5 minutes old)"
                : n == 2 ? "Run the CANSLIM scan (SEC figures refresh weekly, candles every few hours)"
                : "Scan the list again (metrics are at most 5 minutes old)";
        }

        private async Task ParityScanAsync()
        {
            var item = cboUniverse.SelectedItem as UniverseItem;
            if (item == null || _busy) return;
            _busy = true;
            btnScan.Enabled = false;
            Status("Parity scan of " + item.U.Name + ": quoting options for the " + (chkEasy.Checked ? "" : "hard-to-borrow ") + "names (up to a minute)...", Color.Gray);
            try
            {
                QuantParityResponse r = await Quant.RunParityScan(item.U.Key, chkEasy.Checked, (double)nudPrice.Value);
                Application.Update(this, () =>
                {
                    if (IsDisposed) return;
                    if (!String.IsNullOrEmpty(r.Error))
                    {
                        Status(r.Error, Down);
                        return;
                    }
                    _lastParity = r;
                    if (ParityMode) FillParity();
                });
            }
            finally
            {
                _busy = false;
                Application.Update(this, () => { if (!IsDisposed) btnScan.Enabled = true; });
            }
        }

        private void FillParity()
        {
            if (_lastParity == null) return;
            var rows = _lastParity.Rows.Where(PassesParity).ToList();
            DataGridViewColumn sortCol = gridParity.SortedColumn ?? pGap;
            ListSortDirection sortDir = gridParity.SortedColumn == null || gridParity.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            gridParity.Rows.Clear();
            foreach (QuantParityRow x in rows)
            {
                int i = gridParity.Rows.Add();
                DataGridViewRow row = gridParity.Rows[i];
                row.Tag = x;
                row.Cells[pSymbol.Index].Value = x.Symbol;
                Set(row, pPrice, x.Price);
                row.Cells[pLend.Index].Value = x.Lendability;
                Set(row, pBorrow, x.BorrowRate);
                Set(row, pImplied, x.Implied);
                Set(row, pLow, x.Low);
                Set(row, pHigh, x.High);
                Set(row, pGap, x.Gap);
                row.Cells[pEdge.Index].Value = x.Edge;
                row.Cells[pExp.Index].Value = x.MainExpiration.HasValue ? (object)x.MainExpiration.Value : null;
                if (x.MainExpiration.HasValue) row.Cells[pExp.Index].ToolTipText = x.MainExpiration.Value.ToString("ddd MMM d, yyyy", CultureInfo.InvariantCulture) + " (" + x.MainDays + " days)";
                var cols = new[] { pE1, pE2, pE3 };
                for (int k = 0; k < cols.Length && k < x.Expiries.Count; k++)
                {
                    QuantParityExpiry e = x.Expiries[k];
                    Set(row, cols[k], e.Implied);
                    row.Cells[cols[k].Index].ToolTipText = e.Expiration.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " (" + e.Days + " days): implied "
                        + F(e.Implied) + "%, spread range " + F(e.Low) + " to " + F(e.High) + ", " + e.Strikes + " strike" + (e.Strikes == 1 ? "" : "s");
                }
                Set(row, pDiv, x.DividendYield > 0 ? x.DividendYield : null);
                row.Cells[pLiq.Index].Value = x.Liquidity.HasValue ? (object)x.Liquidity.Value : null;
                row.Cells[pNote.Index].Value = x.Note;

                Sign(row.Cells[pGap.Index], x.Gap);
                if (x.Edge == "Reversal") Bold(row.Cells[pEdge.Index], Up);
                else if (x.Edge == "Conversion") Bold(row.Cells[pEdge.Index], Warn);
                else if (x.Edge != "") row.Cells[pEdge.Index].Style.ForeColor = Color.Gray;
                if (x.Lendability != "" && !x.Lendability.StartsWith("Easy", StringComparison.OrdinalIgnoreCase)) row.Cells[pSymbol.Index].Style.ForeColor = Down;
                if (x.Liquidity.HasValue && x.Liquidity.Value <= 1) row.Cells[pLiq.Index].Style.ForeColor = Color.Gray;
            }
            gridParity.Sort(sortCol, sortDir);

            lblEmpty.Text = _lastParity.Rows.Count == 0
                ? (_lastParity.Candidates == 0 ? "No hard-to-borrow names in this list. Tick \"Include easy to borrow\" and scan again to check them all." : "None of the candidates had two-sided option quotes.")
                : "No names pass the filters.";
            lblEmpty.Visible = rows.Count == 0;
            string sCap = _lastParity.Skipped > 0 ? "  " + _lastParity.Skipped + " past the " + (_lastParity.Candidates - _lastParity.BelowPrice - _lastParity.Skipped)
                + "-name cap (highest borrow rates first) not scanned." : "";
            string sNo = _lastParity.NoOptions > 0 ? "  " + _lastParity.NoOptions + " had no usable options." : "";
            if (_lastParity.BelowPrice > 0) sNo += "  " + _lastParity.BelowPrice + " under the price floor.";
            Status(rows.Count + " of " + _lastParity.Rows.Count + " match.  " + _lastParity.UniverseName + ": " + _lastParity.Candidates + " of " + _lastParity.Asked
                + (chkEasy.Checked ? " scanned" : " hard to borrow") + ", " + _lastParity.AtUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture)
                + ", rate " + _lastParity.RatePct.ToString("0.##", CultureInfo.InvariantCulture) + "%." + sNo + sCap
                + "  Quotes after the close can be stale.", Color.Gray);
        }

        private bool PassesParity(QuantParityRow x)
        {
            if (nudGap.Value > 0 && !(Math.Abs(x.Gap ?? 0) >= (double)nudGap.Value)) return false;
            if (nudPrice.Value > 0 && (x.Price ?? 0) < (double)nudPrice.Value) return false;
            if (nudRange.Value > 0 && !(x.Range <= (double)nudRange.Value)) return false;
            if (chkExec.Checked && x.Edge != "Reversal" && x.Edge != "Conversion") return false;
            if (cboLiq.SelectedIndex > 0 && (x.Liquidity ?? -1) < cboLiq.SelectedIndex) return false;
            string sFind = (txtFind.Text ?? "").Trim();
            if (sFind != "" && x.Symbol.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private static string F(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "-";
        }
    }
}
