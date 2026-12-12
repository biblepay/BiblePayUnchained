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
    // Scan type 3: CANSLIM growth. The API (CanslimService) joins SEC fundamentals (EPS and sales growth, ROE) with
    // TastyTrade market data (average volume, 52-week high, relative strength); the minimums for the fundamentals are
    // sent with the scan, the volume / near-high / find filters only hide rows. It keeps its own list: by default
    // "All US stocks (SEC filers)", which only this scan offers.
    public partial class QuantScanPanel
    {
        private const string SecAllKey = "sec:all";
        private Panel panelCanslimRow;
        private NumericUpDown nudEpsQ, nudSalesQ, nudEpsY, nudRoe, nudVol, nudHigh;
        private CheckBox chkUs;
        private DataGridView gridCanslim;
        private DataGridViewTextBoxColumn cSymbol, cPrice, cScore, cEpsQ, cEpsQPrior, cSalesQ, cEpsY, cEpsY1, cRoe, cSurprise, cRs, cVsSpy, cFromHigh, cVol, cCap, cSector, cNote;
        private QuantCanslimResponse _lastCanslim;
        private string _ivUniverse = "", _canslimUniverse = SecAllKey;
        private bool _canslimListShown;

        private bool CanslimMode { get { return cboType != null && cboType.SelectedIndex == 2; } }

        private void BuildCanslim()
        {
            panelCanslimRow = RowPanel("panelCanslimRow");
            panelCanslimRow.Visible = false;
            int x = 10;
            nudEpsQ = Min(ref x, "EPS Q ≥", 60, 25, "Latest quarter's EPS vs the same quarter a year ago, % growth at least (0 = any). Turning profitable counts. Rescan to apply.");
            nudSalesQ = Min(ref x, "Sales Q ≥", 70, 25, "Latest quarter's revenue vs a year ago, % growth at least (0 = any). Rescan to apply.");
            nudEpsY = Min(ref x, "EPS 12m ≥", 72, 25, "The last 12 months' EPS vs the 12 before, % growth at least (0 = any). Turning profitable counts. Rescan to apply.");
            nudRoe = Min(ref x, "ROE ≥", 48, 15, "Return on equity, trailing 12 months, % at least (0 = any; companies whose filings don't give it pass). Rescan to apply.");
            chkUs = new CheckBox { Location = new Point(x, 8), Size = new Size(84, 26), Text = "US only", Checked = true };
            chkUs.ToolTipText = "Only companies whose SEC filing address is in the US. Rescan to apply.";
            chkUs.CheckedChanged += Canslim_MinChanged;
            panelCanslimRow.Controls.Add(chkUs);
            x += 90;
            nudVol = Min(ref x, "Avg vol ≥", 70, 300, "20-day average volume, thousands of shares (0 = any)");
            nudVol.Maximum = 1000000;
            nudVol.Width = 96;   // room for 4 digits
            x += 14;
            nudVol.Increment = 100;
            nudVol.ValueChanged -= Canslim_MinChanged;
            nudVol.ValueChanged += Filter_Changed;
            nudHigh = Min(ref x, "Within % of high", 118, 0, "Within this % of the 52-week high (0 = any). CANSLIM's N: leaders make new highs.");
            nudHigh.Maximum = 100;
            nudHigh.ValueChanged -= Canslim_MinChanged;
            nudHigh.ValueChanged += Filter_Changed;
            panelTop.Controls.Add(panelCanslimRow);
            panelCanslimRow.SendToBack();

            gridCanslim = new DataGridView
            {
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, Dock = DockStyle.Fill,
                MultiSelect = false, Name = "gridCanslim", ReadOnly = true, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, Visible = false,
            };
            gridCanslim.RowTemplate.Height = 26;
            cSymbol = Col("cSymbol", "Symbol", 80, null, typeof(string), "Double-click to open it on the Analyze tab; right-click for more (hover for the company)");
            cPrice = Col("cPrice", "Price", 76, "#,0.00", typeof(double), "Last close");
            cScore = Col("cScore", "Score", 62, "0", typeof(double), "0-100: the average percentile of EPS Q, Sales Q, EPS Y, ROE and RS among the results");
            cEpsQ = Col("cEpsQ", "EPS Q %", 74, "+#,0;-#,0;0", typeof(double), "C: latest quarter's diluted EPS vs the same quarter a year ago (hover for the figures)");
            cEpsQPrior = Col("cEpsQPrior", "Prior Q %", 76, "+#,0;-#,0;0", typeof(double), "The quarter before's EPS growth: EPS Q above it = accelerating");
            cSalesQ = Col("cSalesQ", "Sales Q %", 76, "+#,0;-#,0;0", typeof(double), "Latest quarter's revenue vs a year ago");
            cEpsY = Col("cEpsY", "EPS 12m %", 82, "+#,0;-#,0;0", typeof(double), "A: the last 12 months' EPS vs the 12 before (hover for the fiscal years)");
            cEpsY1 = Col("cEpsY1", "FY %", 60, "+#,0;-#,0;0", typeof(double), "The last fiscal year's EPS growth");
            cRoe = Col("cRoe", "ROE %", 62, "0.0", typeof(double), "Return on equity, trailing 12 months");
            cSurprise = Col("cSurprise", "Surprise %", 82, "+0.0;-0.0;0.0", typeof(double), "Last reported quarter's EPS vs the consensus estimate (TastyTrade)");
            // Hidden: TastyTrade's actual EPS and consensus don't match the same quarter (nearly every name showed -30 to -90%).
            cSurprise.Visible = false;
            cRs = Col("cRs", "RS", 50, "0", typeof(int), "L: relative strength rating 1-99 among the results (12-month return, the last 3 months weighted double)");
            cVsSpy = Col("cVsSpy", "vs SPY", 66, "+0;-0;0", typeof(double), "The same weighted return minus SPY's, points");
            cFromHigh = Col("cFromHigh", "From High %", 90, "0.0", typeof(double), "N: % below the 52-week high (0 = at the high)");
            cVol = Col("cVol", "Avg Vol K", 100, "#,0", typeof(double), "20-day average volume, thousands of shares");
            cCap = Col("cCap", "Mkt Cap $B", 86, "#,0.0", typeof(double), "");
            cSector = Col("cSector", "Sector", 130, null, typeof(string), "");
            cNote = Col("cNote", "Note", 100, null, typeof(string), "");
            cNote.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            cRs.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            foreach (var c in new[] { cEpsQ, cEpsQPrior, cSalesQ, cEpsY, cEpsY1, cRoe, cSurprise, cVsSpy, cFromHigh, cVol, cCap, cPrice, cScore }) c.DefaultCellStyle.NullValue = "";
            gridCanslim.Columns.AddRange(new DataGridViewColumn[] { cSymbol, cPrice, cScore, cEpsQ, cEpsQPrior, cSalesQ, cEpsY, cEpsY1, cRoe, cSurprise, cRs, cVsSpy, cFromHigh, cVol, cCap, cSector, cNote });
            gridCanslim.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= gridCanslim.Rows.Count) return;
                var r = gridCanslim.Rows[e.RowIndex].Tag as QuantCanslimRow;
                if (r != null) Choose(r.Symbol, "analyze");
            };
            gridCanslim.CellContextMenuNeeded += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= gridCanslim.Rows.Count) return;
                var r = gridCanslim.Rows[e.RowIndex].Tag as QuantCanslimRow;
                if (r == null) return;
                _menuSymbol = r.Symbol;
                gridCanslim.Rows[e.RowIndex].Selected = true;
                e.ContextMenu = _menu;
            };
            Controls.Add(gridCanslim);
            gridCanslim.BringToFront();
            lblEmpty.BringToFront();
        }

        // A label and a numeric box at x on the CANSLIM row; moves x past them.
        private NumericUpDown Min(ref int x, string sLabel, int nLabelWidth, int nValue, string sTip)
        {
            var lbl = new Label { Location = new Point(x, 10), Size = new Size(nLabelWidth, 20), Text = sLabel };
            x += nLabelWidth;
            var nud = new NumericUpDown { Location = new Point(x, 6), Size = new Size(82, 30), Maximum = 10000, Increment = 5, Value = nValue, ToolTipText = sTip };
            nud.ValueChanged += Canslim_MinChanged;
            x += 92;
            panelCanslimRow.Controls.Add(lbl);
            panelCanslimRow.Controls.Add(nud);
            return nud;
        }

        private void Canslim_MinChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            SaveSoon();
            if (_lastCanslim != null) Status("Press Scan to apply the new minimums.", Color.Gray);
        }

        // ---------------- the list: CANSLIM keeps its own ----------------

        // Called when the user picks a list: remembers it for the scan type showing.
        private void RememberUniverse()
        {
            var u = cboUniverse.SelectedItem as UniverseItem;
            if (u == null) return;
            if (_canslimListShown) _canslimUniverse = u.U.Key; else _ivUniverse = u.U.Key;
        }

        // The scan type changed: switch the list to that type's own (and offer "All US stocks" only to CANSLIM).
        private void SwapUniverse()
        {
            if (CanslimMode == _canslimListShown) return;
            ApplyUniverseForType();
        }

        // Shows the list choices for the current scan type and selects its saved list.
        private void ApplyUniverseForType()
        {
            bool fWas = _filling;
            _filling = true;
            bool c = CanslimMode;
            int iSec = -1;
            for (int i = 0; i < cboUniverse.Items.Count; i++)
                if (cboUniverse.Items[i] is UniverseItem it && it.U.Key == SecAllKey) iSec = i;
            if (c && iSec < 0) cboUniverse.Items.Insert(0, new UniverseItem { U = new QuantScanUniverse { Key = SecAllKey, Name = "All US stocks (SEC filers)", Group = "SEC" } });
            if (!c && iSec >= 0) cboUniverse.Items.RemoveAt(iSec);
            string sKey = c ? _canslimUniverse : _ivUniverse;
            int iSel = -1;
            for (int i = 0; i < cboUniverse.Items.Count; i++)
                if (cboUniverse.Items[i] is UniverseItem it && it.U.Key == sKey) iSel = i;
            if (iSel < 0)
                for (int i = 0; i < cboUniverse.Items.Count; i++)
                    if (cboUniverse.Items[i] is UniverseItem it && it.U.Key == (c ? SecAllKey : DefaultUniverse)) iSel = i;
            cboUniverse.SelectedIndex = cboUniverse.Items.Count == 0 ? -1 : Math.Max(0, iSel);
            _canslimListShown = c;
            _filling = fWas;
        }

        // ---------------- scan and grid ----------------

        private async Task CanslimScanAsync()
        {
            var item = cboUniverse.SelectedItem as UniverseItem;
            if (item == null || _busy) return;
            _busy = true;
            btnScan.Enabled = false;
            Status("CANSLIM scan of " + item.U.Name + ": SEC fundamentals, then a year of candles for the best (a minute or two the first time)...", Color.Gray);
            try
            {
                var req = new QuantCanslimRequest
                {
                    Universe = item.U.Key, EpsQMin = (double)nudEpsQ.Value, SalesQMin = (double)nudSalesQ.Value,
                    EpsYMin = (double)nudEpsY.Value, RoeMin = (double)nudRoe.Value, UsOnly = chkUs.Checked,
                };
                QuantCanslimResponse r = await Quant.RunCanslimScan(req);
                Application.Update(this, () =>
                {
                    if (IsDisposed) return;
                    if (!String.IsNullOrEmpty(r.Error))
                    {
                        Status(r.Error, Down);
                        return;
                    }
                    _lastCanslim = r;
                    if (CanslimMode) FillCanslim();
                });
            }
            finally
            {
                _busy = false;
                Application.Update(this, () => { if (!IsDisposed) btnScan.Enabled = true; });
            }
        }

        private void FillCanslim()
        {
            if (_lastCanslim == null) return;
            var rows = _lastCanslim.Rows.Where(PassesCanslim).ToList();
            DataGridViewColumn sortCol = gridCanslim.SortedColumn ?? cScore;
            ListSortDirection sortDir = gridCanslim.SortedColumn == null || gridCanslim.SortOrder == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            gridCanslim.Rows.Clear();
            foreach (QuantCanslimRow x in rows)
            {
                int i = gridCanslim.Rows.Add();
                DataGridViewRow row = gridCanslim.Rows[i];
                row.Tag = x;
                row.Cells[cSymbol.Index].Value = x.Symbol;
                row.Cells[cSymbol.Index].ToolTipText = x.Name + (x.Location != "" ? " (" + x.Location + ")" : "");
                Set(row, cPrice, x.Price);
                row.Cells[cScore.Index].Value = x.Score;
                Set(row, cEpsQ, x.EpsQ);
                if (x.EpsQ == null && x.Eps > 0) { row.Cells[cEpsQ.Index].Value = null; row.Cells[cEpsQ.Index].Style.NullValue = "new +"; }
                row.Cells[cEpsQ.Index].ToolTipText = (x.QuarterEnd.HasValue ? "Quarter ended " + x.QuarterEnd.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + ": " : "")
                    + "EPS " + F(x.Eps) + " vs " + F(x.EpsYearAgo) + " a year earlier";
                Set(row, cEpsQPrior, x.EpsQPrior);
                Set(row, cSalesQ, x.SalesQ);
                Set(row, cEpsY, x.EpsY);
                row.Cells[cEpsY.Index].ToolTipText = "EPS growth: last 12 months " + Pct(x.EpsY) + "; by fiscal year, the last " + Pct(x.EpsY1) + " and the one before " + Pct(x.EpsY2);
                Set(row, cEpsY1, x.EpsY1);
                Set(row, cRoe, x.Roe);
                Set(row, cSurprise, x.Surprise);
                row.Cells[cRs.Index].Value = x.Rs.HasValue ? (object)x.Rs.Value : null;
                Set(row, cVsSpy, x.VsSpy);
                Set(row, cFromHigh, x.FromHigh);
                Set(row, cVol, x.AvgVolume / 1000);
                Set(row, cCap, x.MarketCap / 1e9);
                row.Cells[cSector.Index].Value = x.Sector;
                row.Cells[cNote.Index].Value = x.Note;

                if (x.Score >= 80) Bold(row.Cells[cScore.Index], Up);
                if (x.EpsQ.HasValue && x.EpsQPrior.HasValue && x.EpsQ > x.EpsQPrior) row.Cells[cEpsQ.Index].Style.ForeColor = Up;
                if (x.Rs >= 80) Bold(row.Cells[cRs.Index], Up);
                Sign(row.Cells[cSurprise.Index], x.Surprise);
                Sign(row.Cells[cVsSpy.Index], x.VsSpy);
                if (x.FromHigh <= 5) Bold(row.Cells[cFromHigh.Index], Up);
                if (x.AvgVolume.HasValue && x.AvgVolume.Value < 300000) row.Cells[cVol.Index].Style.ForeColor = Color.Gray;
            }
            gridCanslim.Sort(sortCol, sortDir);

            lblEmpty.Text = _lastCanslim.Rows.Count == 0 ? "No companies meet the minimums. Lower them and scan again." : "No companies pass the filters.";
            lblEmpty.Visible = rows.Count == 0;
            var r = _lastCanslim;
            Status(rows.Count + " of " + r.Rows.Count + " match.  " + r.UniverseName + ": " + r.WithFundamentals.ToString("N0", CultureInfo.InvariantCulture)
                + " with SEC figures, " + r.PassedFundamentals + " meet the minimums" + (r.Charted < r.PassedFundamentals ? ", the best " + r.Charted + " charted" : "")
                + ".  " + r.Market + "  SEC figures from " + r.FundamentalsAtUtc.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture) + ".", Color.Gray);
        }

        private bool PassesCanslim(QuantCanslimRow x)
        {
            if (nudVol.Value > 0 && !(x.AvgVolume >= (double)nudVol.Value * 1000)) return false;
            if (nudHigh.Value > 0 && !(x.FromHigh <= (double)nudHigh.Value)) return false;
            string sFind = (txtFind.Text ?? "").Trim();
            if (sFind != "" && x.Symbol.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0
                && x.Sector.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0
                && x.Name.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private static string Pct(double? d)
        {
            return d.HasValue ? (d.Value >= 0 ? "+" : "") + d.Value.ToString("0", CultureInfo.InvariantCulture) + "%" : "-";
        }
    }
}
