using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Scan tab, stage 1: TastyTrade market metrics for every symbol of a list (TastyTrade has no market-wide screener,
    // so a scan starts from one of its public watchlists or one of the user's own). The API fetches and caches the
    // metrics (5 minutes); the filters here only hide rows, so changing them never calls the API.
    // Double-click a row to open the symbol on the Analyze tab; right-click for Home (chart) or Build New Trade.
    public partial class QuantScanPanel : UserControl
    {
        // A symbol picked from the results: (symbol, "analyze" | "home" | "trade").
        public event Action<string, string> SymbolChosen;

        private const string DefaultUniverse = "pub:Liquid Symbols";
        private readonly ContextMenu _menu = new ContextMenu();
        private string _menuSymbol = "";
        private QuantScanResponse _last;
        private bool _loaded, _busy, _filling;

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color Warn = Color.FromArgb(0xe6, 0x7e, 0x22);

        private class UniverseItem
        {
            public QuantScanUniverse U;
            public override string ToString()
            {
                return (U.Group == "My watchlists" ? "My: " : "") + U.Name + (U.Count > 0 ? "  (" + U.Count + ")" : "");
            }
        }

        public QuantScanPanel()
        {
            InitializeComponent();
            cboLiq.Items.AddRange(new object[] { "Any", "1 ★", "2 ★", "3 ★", "4 ★" });
            cboLiq.SelectedIndex = 0;
            cboTerm.Items.AddRange(new object[] { "Any term structure", "Front rich (backwardation)", "Back rich (contango)" });
            cboTerm.SelectedIndex = 0;
            _menu.MenuItems.Add(new MenuItem("Open on Analyze tab", (s, e) => Choose(_menuSymbol, "analyze")));
            _menu.MenuItems.Add(new MenuItem("Show quote and chart (Home)", (s, e) => Choose(_menuSymbol, "home")));
            _menu.MenuItems.Add(new MenuItem("Build New Trade", (s, e) => Choose(_menuSymbol, "trade")));
            grid.CellContextMenuNeeded += grid_CellContextMenuNeeded;
            grid.Sorted += (s, e) => { if (!_filling) SaveSoon(); };
            BuildParity();
        }

        // Called by QuantMain when the tab is shown: loads the user's saved list and filters and the lists, then runs
        // the first scan, the first time only.
        public async Task ShowAsync()
        {
            if (_loaded) return;
            _loaded = true;
            Status("Loading the lists to scan...", Color.Gray);
            Task<QuantScanSettings> tSettings = Quant.GetScanSettings();
            QuantScanUniversesResponse r = await Quant.GetScanUniverses();
            QuantScanSettings saved = await tSettings;
            if (!String.IsNullOrEmpty(saved.Error)) saved = new QuantScanSettings();   // the defaults; not worth an error
            bool fScan = false;
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                if (!String.IsNullOrEmpty(r.Error))
                {
                    _loaded = false;   // try again on the next visit
                    Status(r.Error, Down);
                    return;
                }
                _filling = true;
                ApplySettings(saved);
                cboUniverse.Items.Clear();
                foreach (var u in r.Universes) cboUniverse.Items.Add(new UniverseItem { U = u });
                _canslimListShown = false;
                ApplyUniverseForType();   // the scan type's own saved list (CANSLIM keeps its own)
                _filling = false;
                fScan = cboUniverse.SelectedIndex >= 0;
                if (!fScan) Status("No lists to scan.", Down);
                else if (ParityMode)
                {
                    fScan = false;   // the parity scan quotes options: run it when asked
                    Status("Press Scan to run the parity scan (it quotes options for every hard-to-borrow name, so it can take a minute).", Color.Gray);
                }
                else if (CanslimMode)
                {
                    fScan = false;
                    Status("Press Scan to run the CANSLIM scan (the first run of the day fetches SEC filings and a year of candles, so it can take a minute or two).", Color.Gray);
                }
            });
            if (fScan) await ScanAsync();
        }

        private async void cboUniverse_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            RememberUniverse();
            SaveSoon();
            await ScanAsync();
        }

        private async void btnScan_Click(object sender, EventArgs e)
        {
            await ScanAsync();
        }

        private void Filter_Changed(object sender, EventArgs e)
        {
            if (_filling) return;
            if (CanslimMode) FillCanslim();
            else if (ParityMode) FillParity();
            else if (_last != null) Fill();
            SaveSoon();
        }

        // ---------------- saved settings (per user) ----------------

        private string _sortColumn = "";
        private bool _sortDescending = true;
        private int _saveVersion;

        private void ApplySettings(QuantScanSettings s)
        {
            nudIvr.Value = Math.Max(nudIvr.Minimum, Math.Min(nudIvr.Maximum, s.IvRankMin));
            nudIvp.Value = Math.Max(nudIvp.Minimum, Math.Min(nudIvp.Maximum, s.IvPercentileMin));
            cboLiq.SelectedIndex = Math.Max(0, Math.Min(cboLiq.Items.Count - 1, s.LiquidityMin));
            cboTerm.SelectedIndex = Math.Max(0, Math.Min(cboTerm.Items.Count - 1, s.Term));
            chkIvHv.Checked = s.IvAboveHv;
            chkEarn.Checked = s.NoEarnings;
            nudEarn.Value = Math.Max(nudEarn.Minimum, Math.Min(nudEarn.Maximum, s.EarningsDays));
            txtFind.Text = s.Find ?? "";
            _sortColumn = s.SortColumn ?? "";
            _sortDescending = s.SortDescending;
            chkEasy.Checked = s.ParityIncludeEasy;
            nudGap.Value = Math.Max(nudGap.Minimum, Math.Min(nudGap.Maximum, s.ParityGapMin));
            chkExec.Checked = s.ParityExecutableOnly;
            nudPrice.Value = Math.Max(nudPrice.Minimum, Math.Min(nudPrice.Maximum, s.ParityPriceMin));
            nudRange.Value = Math.Max(nudRange.Minimum, Math.Min(nudRange.Maximum, s.ParityMaxRange));
            _ivUniverse = s.Universe ?? "";
            _canslimUniverse = String.IsNullOrEmpty(s.CanslimUniverse) ? SecAllKey : s.CanslimUniverse;
            nudEpsQ.Value = Math.Max(nudEpsQ.Minimum, Math.Min(nudEpsQ.Maximum, s.CanslimEpsQ));
            nudSalesQ.Value = Math.Max(nudSalesQ.Minimum, Math.Min(nudSalesQ.Maximum, s.CanslimSalesQ));
            nudEpsY.Value = Math.Max(nudEpsY.Minimum, Math.Min(nudEpsY.Maximum, s.CanslimEpsY));
            nudRoe.Value = Math.Max(nudRoe.Minimum, Math.Min(nudRoe.Maximum, s.CanslimRoe));
            chkUs.Checked = s.CanslimUsOnly;
            nudVol.Value = Math.Max(nudVol.Minimum, Math.Min(nudVol.Maximum, s.CanslimAvgVolK));
            nudHigh.Value = Math.Max(nudHigh.Minimum, Math.Min(nudHigh.Maximum, s.CanslimNearHigh));
            cboType.SelectedIndex = Math.Max(0, Math.Min(cboType.Items.Count - 1, s.ScanType));
            ShowType();
        }

        private QuantScanSettings CurrentSettings()
        {
            var u = cboUniverse.SelectedItem as UniverseItem;
            if (grid.SortedColumn != null)
            {
                _sortColumn = grid.SortedColumn.Name;
                _sortDescending = grid.SortOrder == SortOrder.Descending;
            }
            return new QuantScanSettings
            {
                Universe = _canslimListShown ? _ivUniverse : (u == null ? "" : u.U.Key),
                CanslimUniverse = _canslimListShown ? (u == null ? SecAllKey : u.U.Key) : _canslimUniverse,
                CanslimEpsQ = (int)nudEpsQ.Value,
                CanslimSalesQ = (int)nudSalesQ.Value,
                CanslimEpsY = (int)nudEpsY.Value,
                CanslimRoe = (int)nudRoe.Value,
                CanslimUsOnly = chkUs.Checked,
                CanslimAvgVolK = (int)nudVol.Value,
                CanslimNearHigh = (int)nudHigh.Value,
                IvRankMin = (int)nudIvr.Value,
                IvPercentileMin = (int)nudIvp.Value,
                LiquidityMin = Math.Max(0, cboLiq.SelectedIndex),
                Term = Math.Max(0, cboTerm.SelectedIndex),
                IvAboveHv = chkIvHv.Checked,
                NoEarnings = chkEarn.Checked,
                EarningsDays = (int)nudEarn.Value,
                Find = (txtFind.Text ?? "").Trim(),
                SortColumn = _sortColumn,
                SortDescending = _sortDescending,
                ScanType = Math.Max(0, cboType.SelectedIndex),
                ParityIncludeEasy = chkEasy.Checked,
                ParityGapMin = (int)nudGap.Value,
                ParityExecutableOnly = chkExec.Checked,
                ParityPriceMin = (int)nudPrice.Value,
                ParityMaxRange = (int)nudRange.Value,
            };
        }

        // Saves a couple of seconds after the last change, so typing or spinning a box saves once.
        private async void SaveSoon()
        {
            if (!_loaded) return;
            int n = ++_saveVersion;
            await Task.Delay(2000);
            if (n != _saveVersion || IsDisposed) return;
            QuantScanSettings s = null;
            Application.Update(this, () => { if (!IsDisposed) s = CurrentSettings(); });
            if (s == null) return;
            QuantScanSettings r = await Quant.SaveScanSettings(s);
            if (!String.IsNullOrEmpty(r.Error)) Application.Update(this, () => { if (!IsDisposed) Status("Couldn't save your scan settings: " + r.Error, Down); });
        }

        private async Task ScanAsync()
        {
            if (ParityMode)
            {
                await ParityScanAsync();
                return;
            }
            if (CanslimMode)
            {
                await CanslimScanAsync();
                return;
            }
            var item = cboUniverse.SelectedItem as UniverseItem;
            if (item == null || _busy) return;
            _busy = true;
            btnScan.Enabled = false;
            Status("Scanning " + item.U.Name + " (" + item.U.Count + " symbols)...", Color.Gray);
            try
            {
                QuantScanResponse r = await Quant.RunScan(item.U.Key);
                Application.Update(this, () =>
                {
                    if (IsDisposed) return;
                    if (!String.IsNullOrEmpty(r.Error))
                    {
                        Status(r.Error, Down);
                        return;
                    }
                    _last = r;
                    Fill();
                });
            }
            finally
            {
                _busy = false;
                Application.Update(this, () => { if (!IsDisposed) btnScan.Enabled = true; });
            }
        }

        // Applies the filters to the last scan and redraws the grid, keeping the user's sort.
        private void Fill()
        {
            var rows = _last.Rows.Where(Passes).ToList();
            // The user's sort: the grid's own once they've clicked a header, else the saved one, else IV Rank high first.
            DataGridViewColumn sortCol = grid.SortedColumn;
            ListSortDirection sortDir = grid.SortOrder == SortOrder.Ascending ? ListSortDirection.Ascending : ListSortDirection.Descending;
            if (sortCol == null)
            {
                sortCol = (_sortColumn != "" && grid.Columns.Contains(_sortColumn)) ? grid.Columns[_sortColumn] : colIvr;
                sortDir = _sortDescending ? ListSortDirection.Descending : ListSortDirection.Ascending;
            }
            bool fWasFilling = _filling;
            _filling = true;   // the re-sort below is ours, not the user's: don't save it

            grid.Rows.Clear();
            DateTime today = DateTime.Today;
            foreach (QuantScanRow x in rows)
            {
                int i = grid.Rows.Add();
                DataGridViewRow row = grid.Rows[i];
                row.Tag = x;
                row.Cells[colSymbol.Index].Value = x.Symbol;
                Set(row, colIvr, x.IvRank);
                Set(row, colIvp, x.IvPercentile);
                Set(row, colIv, x.IvIndex);
                Set(row, colIv5d, x.Iv5dChange);
                Set(row, colHv, x.Hv30);
                Set(row, colIvHv, x.IvHv);
                Set(row, colIv30, x.Iv30);
                Set(row, colIv90, x.Iv90);
                Set(row, colTerm, x.Term);
                row.Cells[colLiq.Index].Value = x.Liquidity.HasValue ? (object)x.Liquidity.Value : null;
                row.Cells[colEarn.Index].Value = x.EarningsDate.HasValue ? (object)x.EarningsDate.Value : null;
                Set(row, colBeta, x.Beta);
                Set(row, colCorr, x.CorrSpy);
                Set(row, colDiv, x.DividendYield > 0 ? x.DividendYield : null);
                Set(row, colCap, x.MarketCap / 1e9);
                row.Cells[colSector.Index].Value = x.Sector;

                // Colors: what stands out for an options seller / calendar trader.
                if (x.IvRank >= 50) Bold(row.Cells[colIvr.Index], Warn);
                if (x.IvPercentile >= 80) Bold(row.Cells[colIvp.Index], Warn);
                Sign(row.Cells[colIvHv.Index], x.IvHv);
                Sign(row.Cells[colTerm.Index], x.Term);
                Sign(row.Cells[colIv5d.Index], x.Iv5dChange);
                if (x.Liquidity.HasValue && x.Liquidity.Value <= 1) row.Cells[colLiq.Index].Style.ForeColor = Color.Gray;
                if (x.EarningsDate.HasValue)
                {
                    int nDays = (int)Math.Round((x.EarningsDate.Value - today).TotalDays);
                    row.Cells[colEarn.Index].ToolTipText = x.EarningsDate.Value.ToString("ddd MMM d, yyyy", CultureInfo.InvariantCulture)
                        + " (" + (nDays <= 0 ? "today" : nDays + " day" + (nDays == 1 ? "" : "s")) + ")" + (x.EarningsEstimated ? ", estimated" : "");
                    if (nDays <= 14) Bold(row.Cells[colEarn.Index], Warn);
                }
                if (x.Lendability != "" && !x.Lendability.StartsWith("Easy", StringComparison.OrdinalIgnoreCase))
                {
                    row.Cells[colSymbol.Index].ToolTipText = x.Lendability + (x.BorrowRate > 0 ? ", borrow rate " + x.BorrowRate.Value.ToString("0.##", CultureInfo.InvariantCulture) + "%" : "");
                    row.Cells[colSymbol.Index].Style.ForeColor = Down;
                }
            }
            grid.Sort(sortCol, sortDir);
            _filling = fWasFilling;

            lblEmpty.Text = _last.Rows.Count == 0 ? "TastyTrade returned no metrics for this list." : "No symbols pass the filters.";
            lblEmpty.Visible = rows.Count == 0;
            string sSkipped = _last.Skipped > 0 ? "  (" + _last.Skipped + " futures, crypto or past the 2,500 cap not scanned)" : "";
            string sMissing = _last.Asked > _last.Rows.Count ? "  " + (_last.Asked - _last.Rows.Count) + " had no metrics." : "";
            Status(rows.Count + " of " + _last.Rows.Count + " match.  " + _last.UniverseName + ", scanned "
                + _last.AtUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture) + "." + sMissing + sSkipped
                + "  Double-click a row to analyze it.", Color.Gray);
        }

        private bool Passes(QuantScanRow x)
        {
            if (nudIvr.Value > 0 && (x.IvRank ?? -1) < (double)nudIvr.Value) return false;
            if (nudIvp.Value > 0 && (x.IvPercentile ?? -1) < (double)nudIvp.Value) return false;
            if (cboLiq.SelectedIndex > 0 && (x.Liquidity ?? -1) < cboLiq.SelectedIndex) return false;
            if (cboTerm.SelectedIndex == 1 && !(x.Term < 0)) return false;
            if (cboTerm.SelectedIndex == 2 && !(x.Term > 0)) return false;
            if (chkIvHv.Checked && !(x.IvHv > 0)) return false;
            if (chkEarn.Checked && x.EarningsDate.HasValue && (x.EarningsDate.Value - DateTime.Today).TotalDays <= (double)nudEarn.Value) return false;
            string sFind = (txtFind.Text ?? "").Trim();
            if (sFind != "" && x.Symbol.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0
                && x.Sector.IndexOf(sFind, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private static void Set(DataGridViewRow row, DataGridViewColumn col, double? d)
        {
            row.Cells[col.Index].Value = d.HasValue ? (object)d.Value : null;
        }

        private static void Bold(DataGridViewCell c, Color color)
        {
            c.Style.ForeColor = color;
            c.Style.Font = new Font("@defaultBold", 13F, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        private static void Sign(DataGridViewCell c, double? d)
        {
            if (d.HasValue && d.Value != 0) c.Style.ForeColor = d.Value > 0 ? Up : Down;
        }

        private void Status(string s, Color c)
        {
            lblStatus.Text = s;
            lblStatus.ForeColor = c;
        }

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var x = grid.Rows[e.RowIndex].Tag as QuantScanRow;
            if (x != null) Choose(x.Symbol, "analyze");
        }

        private void grid_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var x = grid.Rows[e.RowIndex].Tag as QuantScanRow;
            if (x == null) return;
            _menuSymbol = x.Symbol;
            grid.Rows[e.RowIndex].Selected = true;
            e.ContextMenu = _menu;
        }

        private void Choose(string sSymbol, string sTarget)
        {
            if (!String.IsNullOrEmpty(sSymbol) && SymbolChosen != null) SymbolChosen(sSymbol, sTarget);
        }
    }
}
