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
    // Get Me Out fill cost report: how one run's orders filled against their mid when sent. It covers exactly the
    // trades that run sent (recorded as a batch), never another order in the same symbol. Refreshes every 15 s while
    // any of them is still working. The picker shows the user's recent runs.
    public class QuantCloseReport : Form
    {
        private readonly ComboBox cboRuns = new ComboBox();
        private readonly Button btnRefresh = new Button();
        private readonly Label lblSummary = new Label();
        private readonly Label lblNote = new Label();
        private readonly DataGridView grid = new DataGridView();
        private readonly Timer _timer = new Timer();

        private string _batchId;
        private QuantCloseReportResponse _last;
        private bool _filling, _busy;

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color Amber = Color.FromArgb(0xb0, 0x60, 0x00);

        public QuantCloseReport(string sBatchId)
        {
            _batchId = sBatchId ?? "";
            Text = "Get Me Out - Fill Cost Report";
            ClientSize = new Size(1060, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;

            Controls.Add(new Label { Text = "Run", Location = new Point(16, 18), Size = new Size(40, 20) });
            cboRuns.Location = new Point(56, 12);
            cboRuns.Size = new Size(340, 30);
            cboRuns.DropDownStyle = ComboBoxStyle.DropDownList;
            cboRuns.SelectedIndexChanged += async (s, e) =>
            {
                if (_filling || _last == null || cboRuns.SelectedIndex < 0) return;
                _batchId = _last.Batches[cboRuns.SelectedIndex].BatchId;
                await LoadAsync();
            };
            Controls.Add(cboRuns);

            btnRefresh.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            btnRefresh.Location = new Point(404, 12);
            btnRefresh.Size = new Size(30, 30);
            btnRefresh.ToolTipText = "Load again (it refreshes every 15 seconds while an order is still working)";
            btnRefresh.Click += async (s, e) => await LoadAsync();
            Controls.Add(btnRefresh);

            lblSummary.Location = new Point(16, 50);
            lblSummary.Size = new Size(1028, 48);
            lblSummary.AllowHtml = true;
            lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lblSummary);

            lblNote.Location = new Point(16, 100);
            lblNote.Size = new Size(1028, 22);
            lblNote.ForeColor = Amber;
            lblNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lblNote);

            grid.Location = new Point(16, 126);
            grid.Size = new Size(1028, 418);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowTemplate.Height = 26;
            Col("#", 44); Col("Order", 190); Col("Filled", 80, true); Col("Status", 110); Col("Mid sent", 90, true); Col("Natural sent", 100, true);
            Col("Price now", 90, true); Col("Fill", 90, true); Col("Cost", 100, true); Col("Cost %", 80, true);
            grid.Columns[5].ToolTipText = "Crossing the market when the order was sent";
            grid.Columns[8].ToolTipText = "The filled part: (fill - mid when sent) x units x multiplier. Positive = gave up that much against the mid.";
            Controls.Add(grid);

            _timer.Interval = 15000;
            _timer.Tick += async (s, e) => await LoadAsync();
            this.Disposed += (s, e) => _timer.Dispose();
            this.Load += async (s, e) => await LoadAsync();
        }

        private void Col(string sHeader, int nWidth, bool fRight = false)
        {
            var c = new DataGridViewTextBoxColumn { HeaderText = sHeader, Name = "col" + grid.Columns.Count, Width = nWidth };
            if (fRight) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(c);
        }

        private async Task LoadAsync()
        {
            if (_busy) return;
            _busy = true;
            try
            {
                if (_last == null) lblSummary.Text = "Loading...";
                QuantCloseReportResponse r = await Quant.GetCloseReport(_batchId);
                Application.Update(this, () => { if (!IsDisposed) ShowReport(r); });
            }
            finally
            {
                _busy = false;
            }
        }

        private void ShowReport(QuantCloseReportResponse r)
        {
            if (!String.IsNullOrEmpty(r.Error))
            {
                lblSummary.Text = "<span style='color:#d93025'>" + WebUtility.HtmlEncode(r.Error) + "</span>";
                _timer.Stop();
                return;
            }
            _last = r;
            _batchId = r.BatchId;
            _filling = true;
            try
            {
                cboRuns.Items.Clear();
                foreach (var b in r.Batches)
                    cboRuns.Items.Add(b.Underlying + "   " + b.Created.ToLocalTime().ToString("MM/dd h:mm tt", CultureInfo.InvariantCulture) + "   (" + b.Orders + " order" + (b.Orders == 1 ? "" : "s") + ")");
                cboRuns.SelectedIndex = r.Batches.FindIndex(b => b.BatchId == r.BatchId);
            }
            finally
            {
                _filling = false;
            }

            int nAll = r.Lines.Count;
            string sCost = r.MidDollars > 0
                ? "<b style='color:" + (r.CostDollars > 0 ? "#d93025" : "#1e8e3e") + "'>" + SignedDollars(r.CostDollars) + " (" + Pct(r.CostPercent) + ")</b> against the mid when sent"
                    + " <span style='color:#888'>on " + Dollars(r.MidDollars) + " filled at the mid</span>"
                : "<span style='color:#888'>nothing filled yet</span>";
            string sNat = r.NaturalCostDollars.HasValue && r.MidDollars > 0
                ? "<br/><span style='color:#888'>Crossing the market when sent would have cost</span> " + SignedDollars(r.NaturalCostDollars.Value)
                    + " <span style='color:#888'>on the same fills: auto-work saved</span> <b style='color:#1e8e3e'>" + Dollars(r.NaturalCostDollars.Value - r.CostDollars) + "</b>"
                : "";
            lblSummary.Text = "<b>" + WebUtility.HtmlEncode(r.Underlying) + "</b>  " + r.OrdersFilled + " of " + nAll + " orders filled.   Cost: " + sCost + sNat;
            lblNote.Text = r.Note;

            grid.Rows.Clear();
            foreach (var l in r.Lines)
            {
                double? pct = l.MidDollars > 0 ? l.CostDollars / l.MidDollars * 100 : (double?)null;
                int i = grid.Rows.Add("#" + l.Seq, l.SpreadName + " x" + l.Units, l.FilledUnits + " / " + l.Units,
                    l.Status + (l.AutoWork ? " (auto)" : ""), Price(l.MidAtSend), l.NaturalAtSend.HasValue ? Price(l.NaturalAtSend.Value) : "",
                    Price(l.LimitNow), l.FillPrice.HasValue ? Price(l.FillPrice.Value) : "",
                    l.FillPrice.HasValue ? SignedDollars(l.CostDollars) : "", pct.HasValue ? Pct(pct.Value) : "");
                var row = grid.Rows[i];
                if (l.FillPrice.HasValue)
                {
                    row.Cells[8].Style.ForeColor = l.CostDollars > 0 ? Down : Up;
                    row.Cells[9].Style.ForeColor = l.CostDollars > 0 ? Down : Up;
                }
                if (l.Status == "Filled") row.DefaultCellStyle.BackColor = Color.FromArgb(0xe8, 0xf5, 0xe9);
                else if (!l.Working) row.DefaultCellStyle.ForeColor = Color.Gray;
            }

            if (r.OrdersWorking > 0) _timer.Start(); else _timer.Stop();
        }

        // Signed per-unit price like a mid: "0.45 CR" / "1.20 DR".
        private static string Price(double d) { return Math.Abs(d).ToString("0.00", CultureInfo.InvariantCulture) + (d < 0 ? " CR" : " DR"); }
        private static string Dollars(double d) { return (d < 0 ? "-$" : "$") + Math.Abs(d).ToString("#,##0.00", CultureInfo.InvariantCulture); }
        private static string SignedDollars(double d) { return (d > 0 ? "+" : "") + Dollars(d); }
        private static string Pct(double d) { return (d > 0 ? "+" : "") + d.ToString("0.0", CultureInfo.InvariantCulture) + "%"; }
    }
}
