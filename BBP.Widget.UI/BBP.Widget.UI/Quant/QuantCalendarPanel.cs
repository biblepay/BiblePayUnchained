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
    // Calendar tab: the dates that need attention for what is held: every option expiration (dailies included), earnings
    // reports and ex-dividend dates. A month grid on the left (each day lists its events; red ones need a decision) and
    // the upcoming list on the right; click a day to jump to it in the list, pick an event to see its legs and why it
    // matters. Only for users who may place orders. Loaded when the tab is shown and every 5 minutes while it stays shown.
    public class QuantCalendarPanel : UserControl
    {
        public event Action<string> ToolboxRequested;
        public event Action<string> AnalyzeRequested;

        private const int MaxChips = 4;
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color Amber = Color.FromArgb(0xb0, 0x60, 0x00);
        private static readonly Color CriticalBack = Color.FromArgb(0xfd, 0xec, 0xea);
        private static readonly Color TodayBack = Color.FromArgb(0xe8, 0xf0, 0xfe);
        private static readonly Color PickedBack = Color.FromArgb(0xff, 0xf6, 0xd6);
        private static readonly Color OtherMonthBack = Color.FromArgb(0xf6, 0xf6, 0xf6);

        private readonly Panel panelTop = new Panel();
        private readonly Button btnPrev = new Button();
        private readonly Button btnNext = new Button();
        private readonly Button btnToday = new Button();
        private readonly Label lblMonth = new Label();
        private readonly CheckBox chkWatch = new CheckBox();
        private readonly Button btnRefresh = new Button();
        private readonly Label lblStatus = new Label();

        private readonly Panel panelMonth = new Panel();
        private readonly Label[] _dayNames = new Label[7];
        private readonly Panel[] _cells = new Panel[42];
        private readonly Label[] _cellDay = new Label[42];
        private readonly Label[] _cellBody = new Label[42];
        private readonly DateTime[] _cellDate = new DateTime[42];

        private readonly Panel panelRight = new Panel();
        private readonly Label lblUpcoming = new Label();
        private readonly DataGridView grid = new DataGridView();
        private readonly DataGridViewTextBoxColumn colDate = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colIn = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colSymbol = new DataGridViewTextBoxColumn();
        private readonly DataGridViewTextBoxColumn colEvent = new DataGridViewTextBoxColumn();
        private readonly Label lblDetail = new Label();
        private readonly Timer timerRefresh = new Timer();
        private readonly ContextMenu _menu = new ContextMenu();
        private string _menuSymbol = "";

        private QuantCalendarResponse _last;
        private DateTime _month;                 // first day of the month shown
        private DateTime? _picked;               // day clicked in the month grid
        private bool _busy;
        private int _version;
        private bool _filling;                 // setting the checkbox from the saved choice: don't reload

        public QuantCalendarPanel()
        {
            Dock = DockStyle.Fill;
            _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            // ---- top bar ----
            panelTop.Dock = DockStyle.Top;
            panelTop.Height = 48;
            btnPrev.Text = "◀"; btnPrev.Location = new Point(10, 9); btnPrev.Size = new Size(36, 30);
            btnPrev.ToolTipText = "Previous month";
            btnPrev.Click += (s, e) => { _month = _month.AddMonths(-1); FillMonth(); };
            lblMonth.Location = new Point(52, 9); lblMonth.Size = new Size(190, 30);
            lblMonth.TextAlign = ContentAlignment.MiddleCenter;
            lblMonth.Font = new Font("@defaultBold", 17F, FontStyle.Bold, GraphicsUnit.Pixel);
            btnNext.Text = "▶"; btnNext.Location = new Point(248, 9); btnNext.Size = new Size(36, 30);
            btnNext.ToolTipText = "Next month";
            btnNext.Click += (s, e) => { _month = _month.AddMonths(1); FillMonth(); };
            btnToday.Text = "Today"; btnToday.Location = new Point(292, 9); btnToday.Size = new Size(70, 30);
            btnToday.Click += (s, e) => { DateTime t = Today(); _month = new DateTime(t.Year, t.Month, 1); Pick(t); };
            chkWatch.Text = "Add earnings for my watchlists"; chkWatch.Location = new Point(380, 12); chkWatch.Size = new Size(240, 24);
            chkWatch.ToolTipText = "Also show earnings dates for the symbols in your watchlists (not only what you hold)";
            chkWatch.CheckedChanged += async (s, e) => { if (!_filling) await LoadAsync(chkWatch.Checked); };   // saved for next time
            btnRefresh.Text = "Refresh"; btnRefresh.Location = new Point(626, 9); btnRefresh.Size = new Size(84, 30);
            btnRefresh.Click += async (s, e) => await LoadAsync();
            lblStatus.Location = new Point(720, 14); lblStatus.Size = new Size(460, 20);
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.AutoEllipsis = true;
            lblStatus.ForeColor = Color.Gray;
            panelTop.Controls.AddRange(new Control[] { btnPrev, lblMonth, btnNext, btnToday, chkWatch, btnRefresh, lblStatus });

            // ---- right: upcoming list + detail ----
            panelRight.Dock = DockStyle.Right;
            panelRight.Width = 470;
            panelRight.Padding = new Padding(8, 0, 8, 8);
            lblUpcoming.Dock = DockStyle.Top; lblUpcoming.Height = 26;
            lblUpcoming.Text = "Upcoming";
            lblUpcoming.Font = new Font("@defaultBold", 14F, FontStyle.Bold, GraphicsUnit.Pixel);
            lblDetail.Dock = DockStyle.Bottom; lblDetail.Height = 170;
            lblDetail.AllowHtml = true;
            lblDetail.BorderStyle = BorderStyle.Solid;
            lblDetail.Padding = new Padding(8);
            lblDetail.TextAlign = ContentAlignment.TopLeft;
            BuildGrid();
            panelRight.Controls.Add(grid);
            panelRight.Controls.Add(lblDetail);
            panelRight.Controls.Add(lblUpcoming);

            // ---- month grid ----
            panelMonth.Dock = DockStyle.Fill;
            panelMonth.Padding = new Padding(8, 0, 0, 8);
            string[] names = CultureInfo.InvariantCulture.DateTimeFormat.AbbreviatedDayNames;
            for (int i = 0; i < 7; i++)
            {
                _dayNames[i] = new Label { Text = names[i], TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.Gray };
                panelMonth.Controls.Add(_dayNames[i]);
            }
            for (int i = 0; i < 42; i++)
            {
                int n = i;
                var cell = new Panel { BorderStyle = BorderStyle.Solid, Cursor = Cursors.Hand };
                var day = new Label { Location = new Point(4, 2), Size = new Size(40, 18), Cursor = Cursors.Hand };
                var body = new Label { Location = new Point(2, 20), AllowHtml = true, Cursor = Cursors.Hand, AutoEllipsis = true };
                EventHandler click = (s, e) => Pick(_cellDate[n]);
                cell.Click += click; day.Click += click; body.Click += click;
                cell.Controls.Add(day);
                cell.Controls.Add(body);
                _cells[i] = cell; _cellDay[i] = day; _cellBody[i] = body;
                panelMonth.Controls.Add(cell);
            }
            panelMonth.Resize += (s, e) => LayoutMonth();

            Controls.Add(panelMonth);
            Controls.Add(panelRight);
            Controls.Add(panelTop);

            timerRefresh.Interval = 5 * 60 * 1000;
            timerRefresh.Tick += async (s, e) => await LoadAsync();
            _menu.MenuItems.Add(new MenuItem("Open on Analyze tab", (s, e) => Raise(AnalyzeRequested, _menuSymbol)));
            _menu.MenuItems.Add(new MenuItem("Toolbox...", (s, e) => Raise(ToolboxRequested, _menuSymbol)));
            FillMonth();
        }

        private void BuildGrid()
        {
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            colDate.HeaderText = "Date"; colDate.Width = 96;
            colIn.HeaderText = "In"; colIn.Width = 50;
            colIn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSymbol.HeaderText = "Symbol"; colSymbol.Width = 70;
            colEvent.HeaderText = "Event"; colEvent.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            grid.Columns.AddRange(new DataGridViewColumn[] { colDate, colIn, colSymbol, colEvent });
            foreach (DataGridViewColumn c in grid.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.SelectionChanged += (s, e) => ShowDetail();
            grid.CellDoubleClick += (s, e) =>
            {
                var ev = EventAt(e.RowIndex);
                if (ev != null) Raise(AnalyzeRequested, ev.Underlying);
            };
            grid.CellContextMenuNeeded += (s, e) =>
            {
                var ev = EventAt(e.RowIndex);
                if (ev == null) return;
                _menuSymbol = ev.Underlying;
                grid.Rows[e.RowIndex].Selected = true;
                e.ContextMenu = _menu;
            };
        }

        // QuantMain: the tab was shown (load now, then every 5 minutes) / hidden (stop refreshing).
        public async Task StartAsync()
        {
            timerRefresh.Start();
            await LoadAsync();
        }

        public void Stop()
        {
            timerRefresh.Stop();
        }

        // fWatchlists: the box was just changed (saved as the user's choice); null loads with the saved choice.
        private async Task LoadAsync(bool? fWatchlists = null)
        {
            if (_busy && !fWatchlists.HasValue) return;
            _busy = true;
            int nVersion = ++_version;   // a load still running from before the box changed must not undo it
            Status(_last == null ? "Loading positions, earnings and dividends..." : "Refreshing...", Color.Gray);
            try
            {
                QuantCalendarResponse r = await Quant.GetCalendar(fWatchlists);
                Application.Update(this, () => { if (nVersion == _version) Show(r); });
            }
            finally
            {
                _busy = false;
            }
        }

        private void Show(QuantCalendarResponse r)
        {
            if (IsDisposed) return;
            if (!String.IsNullOrEmpty(r.Error)) { Status(r.Error, Down); return; }
            _last = r;
            _filling = true;
            try { chkWatch.Checked = r.IncludeWatchlists; }
            finally { _filling = false; }
            FillMonth();
            FillList();
            int nCritical = r.Events.Count(e => e.Critical), nWatch = r.Events.Count(e => e.Watch);
            Status(r.Events.Count + " date" + (r.Events.Count == 1 ? "" : "s")
                + (nCritical > 0 ? ", " + nCritical + " need attention within " + QuantCalendarEvent.CriticalDays + " days" : "")
                + (nWatch > 0 ? ", " + nWatch + " to watch" : "")
                + ", updated " + r.AtUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture) + "." + (r.Note != "" ? "  " + r.Note : ""),
                nCritical > 0 ? Amber : Color.Gray);
        }

        private DateTime Today()
        {
            return _last != null && _last.Today > DateTime.MinValue ? _last.Today.Date : DateTime.Today;
        }

        // ---------------- month grid ----------------

        private void LayoutMonth()
        {
            int x0 = panelMonth.Padding.Left, w = panelMonth.ClientSize.Width - x0 - panelMonth.Padding.Right;
            int hHead = 22, h = panelMonth.ClientSize.Height - hHead - panelMonth.Padding.Bottom;
            if (w < 70 || h < 60) return;
            int cw = w / 7, ch = h / 6;
            for (int i = 0; i < 7; i++) _dayNames[i].SetBounds(x0 + i * cw, 0, cw, hHead);
            for (int i = 0; i < 42; i++)
            {
                _cells[i].SetBounds(x0 + (i % 7) * cw, hHead + (i / 7) * ch, cw - 2, ch - 2);
                _cellBody[i].Size = new Size(Math.Max(10, cw - 8), Math.Max(10, ch - 24));
            }
        }

        private void FillMonth()
        {
            lblMonth.Text = _month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            DateTime first = _month.AddDays(-(int)_month.DayOfWeek);
            DateTime today = Today();
            var byDay = (_last == null ? new List<QuantCalendarEvent>() : _last.Events).GroupBy(e => e.Date.Date).ToDictionary(g => g.Key, g => g.ToList());
            for (int i = 0; i < 42; i++)
            {
                DateTime d = first.AddDays(i);
                _cellDate[i] = d;
                bool fThisMonth = d.Month == _month.Month;
                List<QuantCalendarEvent> evs;
                byDay.TryGetValue(d, out evs);
                evs = evs ?? new List<QuantCalendarEvent>();

                _cellDay[i].Text = d.Day.ToString(CultureInfo.InvariantCulture) + (d == today ? "  today" : "");
                _cellDay[i].Size = new Size(d == today ? 80 : 40, 18);
                _cellDay[i].ForeColor = !fThisMonth ? Color.Silver : d == today ? Color.FromArgb(0x1a, 0x5f, 0xb4) : Color.FromArgb(0x33, 0x33, 0x33);
                _cellDay[i].Font = new Font(d == today ? "@defaultBold" : "@default", 13F, d == today ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                _cells[i].BackColor = _picked == d ? PickedBack : d == today ? TodayBack : evs.Any(e => e.Critical) ? CriticalBack : fThisMonth ? Color.White : OtherMonthBack;
                _cells[i].ToolTipText = string.Join("\r\n", evs.Select(e => e.Underlying + "  " + e.Title + (e.Estimated ? " (estimated)" : "")));

                var chips = evs.OrderBy(e => e.Critical ? 0 : 1).ThenBy(e => e.Held ? 0 : 1).Take(MaxChips).Select(Chip).ToList();
                if (evs.Count > MaxChips) chips.Add("<div style='color:#888;font-size:11px'>+" + (evs.Count - MaxChips) + " more</div>");
                _cellBody[i].Text = string.Join("", chips);
            }
        }

        private static string Chip(QuantCalendarEvent e)
        {
            string sBack, sFore, sText;
            if (e.Kind == QuantCalendarEvent.Expiration)
            {
                sBack = e.Critical ? "#fbd5d1" : "#e6ecf5"; sFore = e.Critical ? "#b3261e" : "#2c4a73";
                sText = e.Underlying + (e.AmSettled ? " last day " : " exp ") + e.Contracts + (e.AmSettled ? " (AM)" : "");
            }
            else if (e.Kind == QuantCalendarEvent.Earnings)
            {
                sBack = !e.Held ? "#f1ecf8" : e.Critical ? "#ead7fb" : "#efe3fb"; sFore = !e.Held ? "#8a7aa3" : "#6a1b9a";
                sText = e.Underlying + " earnings";
            }
            else
            {
                sBack = e.Critical ? "#fde3c2" : "#e3f3e6"; sFore = e.Critical ? "#8a4b00" : "#1e6b34";
                sText = e.Underlying + " ex-div";
            }
            if (e.Estimated) sText = "~" + sText;
            string sEdge = e.Critical ? "border-left:3px solid #d93025;" : e.Watch ? "border-left:3px solid #e69500;" : "";
            return "<div style='background:" + sBack + ";color:" + sFore + ";" + sEdge + "border-radius:3px;padding:0 4px;margin:1px 0;font-size:12px;"
                + "white-space:nowrap;overflow:hidden;text-overflow:ellipsis;" + (e.Critical ? "font-weight:bold;" : "") + (e.Estimated ? "font-style:italic;" : "") + "'>"
                + WebUtility.HtmlEncode(sText) + "</div>";
        }

        private void Pick(DateTime d)
        {
            _picked = d;
            if (d.Year != _month.Year || d.Month != _month.Month) _month = new DateTime(d.Year, d.Month, 1);
            FillMonth();
            // Jump to the first event on that day, or the next one after it.
            foreach (DataGridViewRow row in grid.Rows)
            {
                var ev = row.Tag as QuantCalendarEvent;
                if (ev == null || ev.Date.Date < d) continue;
                grid.ClearSelection();
                row.Selected = true;
                grid.CurrentCell = row.Cells[colDate.Index];
                break;
            }
        }

        // ---------------- upcoming list ----------------

        private void FillList()
        {
            string sKeep = SelectedKey();
            grid.Rows.Clear();
            foreach (QuantCalendarEvent e in _last.Events)
            {
                DataGridViewRow row = grid.Rows[grid.Rows.Add()];
                row.Tag = e;
                row.Cells[colDate.Index].Value = e.Date.ToString("ddd MMM d", CultureInfo.InvariantCulture) + (e.Estimated ? " ~" : "");
                row.Cells[colIn.Index].Value = e.DaysAway == 0 ? "today" : e.DaysAway + "d";
                row.Cells[colSymbol.Index].Value = e.Underlying;
                row.Cells[colEvent.Index].Value = (e.Kind == QuantCalendarEvent.Expiration ? "Expiration: " : "") + e.Title
                    + (!e.Held ? "  (watchlist)" : "") + (e.Warning != "" ? "  ⚠" : "");
                row.Cells[colEvent.Index].ToolTipText = e.Warning;
                if (e.Critical)
                {
                    row.DefaultCellStyle.BackColor = CriticalBack;
                    row.Cells[colEvent.Index].Style.ForeColor = Down;
                }
                else if (e.Watch) row.Cells[colEvent.Index].Style.ForeColor = Amber;
                else if (!e.Held) row.DefaultCellStyle.ForeColor = Color.Gray;
                if (e.DaysAway <= 7) row.Cells[colIn.Index].Style.ForeColor = Down;
                if (KeyOf(e) == sKeep) row.Selected = true;
            }
            if (grid.SelectedRows.Count == 0) grid.ClearSelection();
            ShowDetail();
        }

        private void ShowDetail()
        {
            QuantCalendarEvent e = grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as QuantCalendarEvent : null;
            if (e == null)
            {
                lblDetail.Text = "<span style='color:#888'>Pick a date to see the legs and why it matters. Red means a decision is needed within "
                    + QuantCalendarEvent.CriticalDays + " days: short legs expiring, the short side of a calendar, options held through earnings, "
                    + "or short calls over an ex-dividend date (and a short leg in the money at any distance). Amber is the same, further out. "
                    + "~ means estimated.<br/>Double-click to open it on Analyze; right-click for the Toolbox.</span>";
                return;
            }
            var lines = new List<string>
            {
                "<b>" + WebUtility.HtmlEncode(e.Underlying + "  " + e.Title) + "</b>",
                "<span style='color:#666'>" + e.Date.ToString("dddd, MMMM d, yyyy", CultureInfo.InvariantCulture)
                    + " (" + (e.DaysAway == 0 ? "today" : "in " + e.DaysAway + " day" + (e.DaysAway == 1 ? "" : "s")) + ")"
                    + (e.Estimated ? (e.Kind == QuantCalendarEvent.ExDividend ? " - projected from the last ex-date" : " - estimated date") : "")
                    + (e.AmSettled && e.SettlesOn.HasValue && e.SettlesOn.Value.Date != e.Date.Date
                        ? " - last trading day; settles " + e.SettlesOn.Value.ToString("ddd MMM d", CultureInfo.InvariantCulture) + " AM" : "") + "</span>",
            };
            if (e.Warning != "") lines.Add("<span style='color:" + (e.Critical ? "#b3261e" : "#b06000") + "'>⚠ " + WebUtility.HtmlEncode(e.Warning) + "</span>");
            foreach (string l in e.Legs) lines.Add("<span style='font-family:monospace'>" + WebUtility.HtmlEncode(l) + "</span>");
            lblDetail.Text = string.Join("<br/>", lines);
        }

        private QuantCalendarEvent EventAt(int nRow)
        {
            return nRow >= 0 && nRow < grid.Rows.Count ? grid.Rows[nRow].Tag as QuantCalendarEvent : null;
        }

        private string SelectedKey()
        {
            var e = grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Tag as QuantCalendarEvent : null;
            return e == null ? "" : KeyOf(e);
        }

        private static string KeyOf(QuantCalendarEvent e)
        {
            return e.Kind + "|" + e.Underlying + "|" + e.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) timerRefresh.Dispose();
            base.Dispose(disposing);
        }
    }
}
