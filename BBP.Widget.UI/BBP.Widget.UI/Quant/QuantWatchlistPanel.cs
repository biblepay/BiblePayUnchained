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
    // Quant watchlist: the signed-in user's named lists (stored by the API in brokerage.Watchlist), shown as a live grid.
    // Prices: a snapshot when a list opens, then live pushes from QuantStream for exactly the symbols on screen.
    // Symbols are edited in place: type in the empty last row to add one, clear a symbol to remove it (or type over it
    // to replace it). Lists are managed in QuantWatchlistSettings (the gear). Selecting a row raises SymbolSelected,
    // which drives the rest of the Quant page.
    public partial class QuantWatchlistPanel : UserControl
    {
        public event Action<string> SymbolSelected;
        public event Action ListsChanged;   // the settings dialog listens to redraw its list picker

        private List<QuantWatchlist> _lists = new List<QuantWatchlist>();
        private string _currentId = "";
        private readonly Dictionary<string, DataGridViewRow> _rows = new Dictionary<string, DataGridViewRow>(StringComparer.Ordinal);
        private List<string> _shown = new List<string>();
        private DataGridViewRow _newRow;   // the empty row at the bottom for adding a symbol
        private IDisposable _stream;
        private bool _busy;
        private bool _filling;
        private string _lastRaised = "";

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);

        public QuantWatchlistPanel()
        {
            InitializeComponent();
            // Disposed also runs when the Wisej session ends, so the stream subscription can't outlive the page.
            this.Disposed += (s, e) => StopStream();
        }

        public string SelectedSymbol
        {
            get
            {
                var r = grid.SelectedRows.Count > 0 ? grid.SelectedRows[0] : null;
                return r == null ? "" : (r.Tag as string ?? "");
            }
        }

        public IReadOnlyList<QuantWatchlist> Lists { get { return _lists; } }
        public string CurrentId { get { return _currentId; } }

        private QuantWatchlist Current
        {
            get { return _lists.FirstOrDefault(l => l.Id == _currentId); }
        }

        public async Task LoadAsync()
        {
            await Run(() => Quant.GetWatchlists());
        }

        // ---------------- list actions (called by the settings dialog) ----------------

        public async Task SelectListAsync(string sId)
        {
            if (sId == _currentId || !_lists.Any(l => l.Id == sId)) return;
            _currentId = sId;
            ShowTitle();
            await ShowCurrentList();
            Flush();
        }

        public async Task<bool> CreateListAsync(string sName)
        {
            QuantWatchlistResponse r = await Run(() => Quant.CreateWatchlist(sName));
            if (r == null || !String.IsNullOrEmpty(r.Error)) return false;
            var created = r.Watchlists.FirstOrDefault(l => String.Equals(l.Name, sName, StringComparison.OrdinalIgnoreCase));
            if (created != null) await SelectListAsync(created.Id);
            if (ListsChanged != null) ListsChanged();
            return true;
        }

        public async Task<bool> RenameCurrentListAsync(string sName)
        {
            if (Current == null) return false;
            QuantWatchlistResponse r = await Run(() => Quant.RenameWatchlist(_currentId, sName));
            return r != null && String.IsNullOrEmpty(r.Error);
        }

        public async Task<bool> DeleteCurrentListAsync()
        {
            var list = Current;
            if (list == null) return false;
            _currentId = "";   // fall back to the first remaining list
            QuantWatchlistResponse r = await Run(() => Quant.DeleteWatchlist(list.Id));
            return r != null && String.IsNullOrEmpty(r.Error);
        }

        private async void btnSettings_Click(object sender, EventArgs e)
        {
            var dlg = new QuantWatchlistSettings(this);
            await dlg.ShowDialogAsync(FindForm());
        }

        // ---------------- in-grid symbol editing ----------------

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == colSymbol.Index) grid.BeginEdit(true);
        }

        private async void grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (_filling || e.RowIndex < 0 || e.ColumnIndex != colSymbol.Index || Current == null) return;
            DataGridViewRow row = grid.Rows[e.RowIndex];
            string sOld = row.Tag as string ?? "";
            string sNew = (Convert.ToString(row.Cells[colSymbol.Index].Value) ?? "").Trim().ToUpperInvariant();
            if (sNew == sOld) { row.Cells[colSymbol.Index].Value = sOld; return; }   // only the case changed, or nothing

            if (_busy)
            {
                row.Cells[colSymbol.Index].Value = sOld;
                return;
            }

            QuantWatchlistResponse r;
            if (sOld == "")
            {
                // The empty row: add.
                r = await Run(() => Quant.AddWatchlistSymbol(_currentId, sNew), fRedraw: false);
            }
            else if (sNew == "")
            {
                // A symbol cleared: remove.
                r = await Run(() => Quant.RemoveWatchlistSymbol(_currentId, sOld), fRedraw: false);
            }
            else
            {
                // Typed over: add the new one, and drop the old one only if that worked.
                r = await Run(() => Quant.AddWatchlistSymbol(_currentId, sNew), fRedraw: false);
                if (r != null && String.IsNullOrEmpty(r.Error))
                    r = await Run(() => Quant.RemoveWatchlistSymbol(_currentId, sOld), fRedraw: false);
            }

            if (r != null && r.Watchlists != null && r.Watchlists.Count > 0) _lists = r.Watchlists;
            ShowTitle();
            // Redraw from the server's truth: a rejected symbol puts the cell back as it was.
            _shown = null;
            await ShowCurrentList();
            if (r != null && String.IsNullOrEmpty(r.Error) && sNew != "") SelectRow(sNew);
            if (ListsChanged != null) ListsChanged();
            Flush();
        }

        private void grid_SelectionChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            RaiseSelected(SelectedSymbol);
        }

        // Tells the page which symbol is selected, once per change. Called both from the grid's SelectionChanged
        // and after selecting a row in code: when the grid fills it already selects the first row on its own
        // (while _filling), so selecting it again raises no SelectionChanged, and the page would never hear of it.
        private void RaiseSelected(string s)
        {
            if (String.IsNullOrEmpty(s) || s == _lastRaised) return;
            _lastRaised = s;
            if (SymbolSelected != null) SymbolSelected(s);
        }

        // Runs one API call, shows its error (if any), and (unless told not to) redraws from the lists it returns.
        private async Task<QuantWatchlistResponse> Run(Func<Task<QuantWatchlistResponse>> call, bool fRedraw = true)
        {
            if (_busy) return null;
            _busy = true;
            try
            {
                QuantWatchlistResponse r = await call();
                if (!String.IsNullOrEmpty(r.Error)) AlertBox.Show(r.Error, MessageBoxIcon.Warning);
                if (fRedraw && r.Watchlists != null && r.Watchlists.Count > 0)
                {
                    _lists = r.Watchlists;
                    if (Current == null) _currentId = _lists[0].Id;
                    ShowTitle();
                    await ShowCurrentList();
                    if (ListsChanged != null) ListsChanged();
                    Flush();
                }
                return r;
            }
            finally
            {
                _busy = false;
            }
        }

        private void ShowTitle()
        {
            if (Current == null && _lists.Count > 0) _currentId = _lists[0].Id;
            lblList.Text = Current == null ? "" : Current.Name;
        }

        // Code after an await runs once Wisej has already answered the user's action, so push the changes now
        // instead of waiting for the next click.
        private void Flush()
        {
            Application.Update(this, () => { });
        }

        // ---------------- grid and live prices ----------------

        private async Task ShowCurrentList()
        {
            var list = Current;
            var symbols = list == null ? new List<string>() : list.Symbols.ToList();
            string sKeep = SelectedSymbol;

            // Rebuild the rows only when the symbols changed, so a rename doesn't flicker the grid.
            if (_shown == null || !symbols.SequenceEqual(_shown))
            {
                _shown = symbols;
                StopStream();
                _filling = true;
                try
                {
                    grid.Rows.Clear();
                    _rows.Clear();
                    foreach (string s in symbols)
                    {
                        int i = grid.Rows.Add(s, "", "", "", "");
                        grid.Rows[i].Tag = s;
                        _rows[s] = grid.Rows[i];
                    }
                    int n = grid.Rows.Add("", "", "", "", "");
                    _newRow = grid.Rows[n];
                    _newRow.Tag = "";
                    _newRow.Cells[colSymbol.Index].ToolTipText = "Type a symbol here to add it";
                }
                finally
                {
                    _filling = false;
                }

                if (symbols.Count > 0)
                {
                    // Snapshot first so prices show at once, then live pushes for exactly these symbols.
                    QuantQuoteResponse snap = await Quant.GetQuotes(symbols.ToArray());
                    if (snap.Quotes != null) foreach (var q in snap.Quotes) UpdateRow(q);
                    _stream = QuantStream.Subscribe(symbols, OnPushedQuote);
                }
            }
            SelectRow(_rows.ContainsKey(sKeep) ? sKeep : symbols.FirstOrDefault());
        }

        private void OnPushedQuote(QuantQuote q)
        {
            Application.Update(this, () =>
            {
                if (!IsDisposed) UpdateRow(q);
            });
        }

        private void UpdateRow(QuantQuote q)
        {
            DataGridViewRow row;
            if (q == null || !_rows.TryGetValue(q.Symbol, out row)) return;   // from a list no longer shown
            if (grid.IsCurrentCellInEditMode && grid.CurrentCell != null && grid.CurrentCell.OwningRow == row) return;
            double? last = q.Last ?? q.Mark;
            row.Cells["colLast"].Value = Px(last);
            row.Cells["colChange"].Value = q.Change.HasValue ? Signed(q.Change.Value, "0.00") : "";
            row.Cells["colChangePct"].Value = q.ChangePercent.HasValue ? Signed(q.ChangePercent.Value, "0.00") + "%" : "";
            row.Cells["colVolume"].Value = q.Volume.HasValue ? Compact(q.Volume.Value) : "";
            Color c = (q.Change ?? 0) >= 0 ? Up : Down;
            row.Cells["colChange"].Style.ForeColor = c;
            row.Cells["colChangePct"].Style.ForeColor = c;
        }

        private void SelectRow(string s)
        {
            DataGridViewRow row;
            if (String.IsNullOrEmpty(s) || !_rows.TryGetValue(s, out row)) return;
            row.Selected = true;
            RaiseSelected(s);
        }

        private void StopStream()
        {
            if (_stream != null)
            {
                _stream.Dispose();
                _stream = null;
            }
        }

        private static string Px(double? d)
        {
            return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
        }

        private static string Signed(double d, string sFormat)
        {
            return (d >= 0 ? "+" : "") + d.ToString(sFormat, CultureInfo.InvariantCulture);
        }

        // 54,214,929 -> 54.2M (keeps the column narrow).
        private static string Compact(double d)
        {
            if (d >= 1e9) return (d / 1e9).ToString("0.0", CultureInfo.InvariantCulture) + "B";
            if (d >= 1e6) return (d / 1e6).ToString("0.0", CultureInfo.InvariantCulture) + "M";
            if (d >= 1e3) return (d / 1e3).ToString("0.0", CultureInfo.InvariantCulture) + "K";
            return d.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
