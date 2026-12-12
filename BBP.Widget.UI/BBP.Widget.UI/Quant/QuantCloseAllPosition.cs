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
    // Toolbox, Close Entire Position ("get me out of here"): the API's closing orders for everything held in the
    // symbol, 4 legs each while 4 are left (QuantCloseAllRequest). By default each order is sized to be delta neutral,
    // so whichever fill first, the position left isn't pushed one way.
    // "Get Me Out..." reviews every order at the broker (dry run), asks once, then sends them all at the mid; with
    // Auto-work on, each is then stepped toward its natural price (held within the user's max move, Home tab gear).
    public class QuantCloseAllPosition : Form
    {
        public event Action<string> OrderPlaced;

        private readonly string _symbol;
        private readonly CheckBox chkNeutral = new CheckBox();
        private readonly CheckBox chkAuto = new CheckBox();
        private readonly CheckBox chkGtc = new CheckBox();
        private readonly Button btnRefresh = new Button();
        private readonly Label lblSummary = new Label();
        private readonly Label lblNote = new Label();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblTotal = new Label();
        private readonly Button btnGo = new Button();

        private QuantCloseAllResponse _last;
        private int _seq;
        private bool _sending;

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color Amber = Color.FromArgb(0xb0, 0x60, 0x00);
        private static readonly Color BandA = Color.White;
        private static readonly Color BandB = Color.FromArgb(0xf1, 0xf4, 0xf9);

        public QuantCloseAllPosition(string sSymbol)
        {
            _symbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            Text = "Close Entire Position - " + _symbol;
            ClientSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;

            chkNeutral.Text = "Delta neutral orders";
            chkNeutral.Checked = true;
            chkNeutral.Location = new Point(16, 12);
            chkNeutral.Size = new Size(190, 26);
            chkNeutral.ToolTipText = "On: each 4-leg order is sized so its own delta is about zero, so whichever orders fill first you aren't left leaning one way. "
                + "Off: each order closes the same number of every leg in it.";
            chkNeutral.CheckedChanged += async (s, e) => await LoadAsync();
            Controls.Add(chkNeutral);

            chkAuto.Text = "Auto-work toward the natural price";
            chkAuto.Checked = true;
            chkAuto.Location = new Point(216, 12);
            chkAuto.Size = new Size(270, 26);
            chkAuto.ToolTipText = "After sending, each order starts at its mid and steps toward the natural price (crossing the market), "
                + "never past your max move (Home tab gear). Off: they just sit at the mid.";
            Controls.Add(chkAuto);

            chkGtc.Text = "GTC";
            chkGtc.Location = new Point(496, 12);
            chkGtc.Size = new Size(64, 26);
            chkGtc.ToolTipText = "Good 'til canceled: the orders stay working after today's close (off: Day orders)";
            Controls.Add(chkGtc);

            btnRefresh.Text = "Refresh";
            btnRefresh.Location = new Point(576, 10);
            btnRefresh.Size = new Size(90, 30);
            btnRefresh.Click += async (s, e) => await LoadAsync();
            Controls.Add(btnRefresh);

            lblSummary.Location = new Point(16, 46);
            lblSummary.Size = new Size(968, 22);
            lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lblSummary);

            lblNote.Location = new Point(16, 70);
            lblNote.Size = new Size(968, 40);
            lblNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblNote.ForeColor = Amber;
            Controls.Add(lblNote);

            grid.Location = new Point(16, 112);
            grid.Size = new Size(968, 470);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowTemplate.Height = 26;
            Col("Order", 70); Col("Side", 70); Col("Qty", 70, true); Col("Exp", 110); Col("Strike", 90, true); Col("Type", 70);
            Col("Mid", 110, true); Col("Natural", 110, true); Col("Delta", 90, true); Col("Theta", 100, true);
            grid.Columns[6].ToolTipText = "The order's price at the mid (per spread unit): where it starts";
            grid.Columns[7].ToolTipText = "Crossing the market now (buy legs at the ask, sell legs at the bid): where auto-work heads";
            grid.Columns[8].ToolTipText = "What the order does to the position's share delta";
            Controls.Add(grid);

            lblTotal.Location = new Point(16, 596);
            lblTotal.Size = new Size(760, 22);
            lblTotal.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lblTotal);

            btnGo.Text = "Get Me Out...";
            btnGo.Location = new Point(844, 590);
            btnGo.Size = new Size(140, 34);
            btnGo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnGo.BackColor = Down;
            btnGo.ForeColor = Color.White;
            btnGo.Enabled = false;
            btnGo.Click += async (s, e) => await SendAllAsync();
            Controls.Add(btnGo);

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
            int nSeq = ++_seq;
            btnGo.Enabled = false;
            lblNote.ForeColor = Color.Gray;
            lblNote.Text = "Working out the closing orders...";
            QuantCloseAllResponse r = await Quant.GetCloseAllTrades(new QuantCloseAllRequest { Underlying = _symbol, DeltaNeutral = chkNeutral.Checked });
            Application.Update(this, () =>
            {
                if (IsDisposed || nSeq != _seq) return;
                ShowPlan(r);
            });
        }

        private void ShowPlan(QuantCloseAllResponse r)
        {
            grid.Rows.Clear();
            if (!String.IsNullOrEmpty(r.Error))
            {
                _last = null;
                lblSummary.Text = "";
                lblTotal.Text = "";
                lblNote.ForeColor = Down;
                lblNote.Text = r.Error;
                return;
            }
            _last = r;
            Text = "Close Entire Position - " + r.Underlying + "  (account " + r.Account + ")";
            int nContracts = r.Orders.Sum(o => o.Contracts);
            lblSummary.Text = "Position:  " + r.PositionContracts + " contracts   delta " + Signed(r.PositionDelta) + "   theta " + SignedMoney(r.PositionTheta) + "/day"
                + "        To close:  " + nContracts + " contracts in " + r.Orders.Count + " order" + (r.Orders.Count == 1 ? "" : "s");
            lblNote.ForeColor = Amber;
            lblNote.Text = r.Note;

            for (int n = 0; n < r.Orders.Count; n++)
            {
                var o = r.Orders[n];
                Color band = n % 2 == 0 ? BandA : BandB;
                for (int i = 0; i < o.Legs.Count; i++)
                {
                    var l = o.Legs[i];
                    bool fFirst = i == 0;
                    int ix = grid.Rows.Add(
                        fFirst ? "#" + (n + 1) : "",
                        l.Side, (l.Side == QuantOrderLeg.Buy ? "+" : "-") + l.Quantity, l.ExpirationLabel, QuantOrderMath.Px(l.Strike), l.OptionType,
                        fFirst ? Price(o.Mid) : "", fFirst ? Price(o.NaturalPay) : "",
                        fFirst ? Signed(o.Delta) : "", fFirst ? SignedMoney(o.Theta) : "");
                    var row = grid.Rows[ix];
                    row.DefaultCellStyle.BackColor = band;
                    row.Cells[1].Style.ForeColor = l.Side == QuantOrderLeg.Buy ? Up : Down;
                    row.Cells[2].Style.ForeColor = l.Side == QuantOrderLeg.Buy ? Up : Down;
                    if (fFirst)
                    {
                        row.Cells[0].Style.Font = new Font("@defaultBold", 13F, FontStyle.Bold, GraphicsUnit.Pixel);
                        row.Cells[8].ToolTipText = o.Neutral ? "Sized to be delta neutral" : "Not delta neutral";
                        if (!o.Neutral) row.Cells[8].Style.ForeColor = Amber;
                    }
                }
            }

            double dMid = r.Orders.Sum(o => (o.Mid ?? 0) * Units(o) * Multiplier(o));
            lblTotal.Text = r.Orders.Count + (r.Orders.Count == 1 ? " order, " : " orders, ") + nContracts + " contracts.   At the mid: " + (dMid < 0 ? "credit " : "debit ")
                + Math.Abs(dMid).ToString("$#,##0.00", CultureInfo.InvariantCulture) + " in all.";
            btnGo.Enabled = r.Orders.Count > 0 && r.Orders.All(o => o.Mid.HasValue);
            if (r.Orders.Any(o => !o.Mid.HasValue))
            {
                lblNote.ForeColor = Down;
                lblNote.Text = "Some legs have no quotes yet (market closed?). Refresh in a moment.  " + r.Note;
            }
        }

        // ---------------- sending ----------------

        private QuantOrder BuildOrder(QuantCloseAllOrder p)
        {
            var legs = p.Legs.Select(l => l.Clone()).ToList();
            double mid = p.Mid ?? 0;
            decimal price = Math.Max(0.01m, Math.Round((decimal)Math.Abs(mid), 2));
            return new QuantOrder
            {
                Underlying = _last.Underlying,
                Legs = legs,
                SpreadName = QuantOrderMath.SpreadName(legs),
                Quantity = QuantOrderMath.SpreadQuantity(legs),
                LimitPrice = price,
                PriceEffect = mid < 0 ? QuantOrder.Credit : QuantOrder.Debit,
                TimeInForce = chkGtc.Checked ? "GTC" : "DAY",
            };
        }

        // Auto-work's cap: the natural price on the give side (crossing the market), held within the user's max move;
        // null when there's no room to step (the cap would be the price itself).
        private static decimal? Cap(QuantOrder o, QuantCloseAllOrder p, QuantUserSettings us)
        {
            bool fDebit = o.PriceEffect == QuantOrder.Debit;
            decimal limit = us.CapLimit(o.LimitPrice, fDebit);
            decimal cap = limit;
            if (p.NaturalPay.HasValue)
            {
                // NaturalPay is signed like the mid: + debit, - credit.
                decimal nat = Math.Round((decimal)p.NaturalPay.Value, 2);
                if (fDebit && nat > o.LimitPrice) cap = Math.Min(nat, limit);
                else if (!fDebit && nat < 0 && -nat < o.LimitPrice) cap = Math.Max(-nat, limit);
            }
            if (fDebit ? cap <= o.LimitPrice : cap >= o.LimitPrice) return null;
            return cap;
        }

        private async Task SendAllAsync()
        {
            if (_sending || _last == null || _last.Orders.Count == 0) return;
            _sending = true;
            btnGo.Enabled = false;
            var plan = _last;
            var orders = plan.Orders.Select(p => Tuple.Create(p, BuildOrder(p))).ToList();
            bool fAuto = chkAuto.Checked;
            lblNote.ForeColor = Color.Gray;
            lblNote.Text = "Reviewing " + orders.Count + " orders at TastyTrade...";

            // Dry run of each at the broker first: a refusal shows before anything is sent.
            var reviews = new List<QuantOrderPreviewResponse>();
            foreach (var t in orders) reviews.Add(await Quant.PreviewOrder(t.Item2));
            QuantUserSettings us = await QuantUserSettingsCache.GetAsync();

            Application.Update(this, async () =>
            {
                try
                {
                    if (IsDisposed) return;
                    lblNote.Text = plan.Note;
                    lblNote.ForeColor = Amber;
                    var lines = new List<string> { "Close everything held in " + plan.Underlying + " (account " + plan.Account + "):", "" };
                    decimal dBp = 0, dFees = 0;
                    var problems = new List<string>();
                    for (int i = 0; i < orders.Count; i++)
                    {
                        QuantOrder o = orders[i].Item2;
                        var rv = reviews[i];
                        string sCap = "";
                        if (fAuto)
                        {
                            decimal? cap = Cap(o, orders[i].Item1, us);
                            sCap = cap.HasValue ? ", auto-work to " + cap.Value.ToString("0.00", CultureInfo.InvariantCulture) : ", no room to auto-work";
                        }
                        lines.Add("#" + (i + 1) + "  " + o.Describe() + sCap);
                        if (rv == null || !String.IsNullOrEmpty(rv.Error)) problems.Add("#" + (i + 1) + ": " + (rv == null ? "no answer" : rv.Error));
                        else
                        {
                            dBp += rv.BuyingPowerChange ?? 0;
                            dFees += rv.Fees ?? 0;
                            foreach (string w in rv.Warnings) problems.Add("#" + (i + 1) + " warning: " + w);
                        }
                    }
                    lines.Add("");
                    lines.Add("Buying power " + (dBp < 0 ? "-" : "+") + Math.Abs(dBp).ToString("$#,##0.00", CultureInfo.InvariantCulture)
                        + "   Fees " + dFees.ToString("$#,##0.00", CultureInfo.InvariantCulture));
                    if (problems.Count > 0)
                    {
                        lines.Add("");
                        lines.AddRange(problems);
                    }
                    bool fRefused = reviews.Any(rv => rv == null || !String.IsNullOrEmpty(rv.Error));
                    if (fRefused)
                    {
                        lines.Add("");
                        lines.Add("The broker refused at least one order in review: nothing was sent.");
                        await MessageBox.ShowAsync(string.Join("\r\n", lines), "Close Entire Position", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    lines.Add("");
                    lines.Add("Send these " + orders.Count + " orders to TastyTrade now? They are REAL orders.");
                    if (await MessageBox.ShowAsync(string.Join("\r\n", lines), "Close Entire Position", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;

                    lblNote.ForeColor = Color.Gray;
                    lblNote.Text = "Sending...";
                    var sent = new List<string>();
                    var failed = new List<string>();
                    // This run's orders, for its fill cost report (only these count, never other orders in the symbol).
                    var batch = new QuantCloseBatchRequest { BatchId = Guid.NewGuid().ToString(), Underlying = plan.Underlying };
                    for (int i = 0; i < orders.Count; i++)
                    {
                        QuantOrder o = orders[i].Item2;
                        QuantWorkingOrdersResponse r = await Quant.PlaceOrder(o, Guid.NewGuid().ToString());
                        if (!String.IsNullOrEmpty(r.Error)) { failed.Add("#" + (i + 1) + ": " + r.Error); continue; }
                        var p = orders[i].Item1;
                        batch.Items.Add(new QuantCloseBatchItem
                        {
                            OrderId = r.ChangedId, Mid = p.Mid ?? 0, Natural = p.NaturalPay, Multiplier = Multiplier(p),
                        });
                        string sMsg = "#" + (i + 1) + " sent";
                        if (fAuto)
                        {
                            decimal? cap = Cap(o, orders[i].Item1, us);
                            if (cap.HasValue)
                            {
                                var aw = new QuantAutoWork
                                {
                                    StepPercent = us.OrderStepPercent,
                                    IntervalSeconds = us.OrderStepIntervalSeconds,
                                    Cap = cap.Value,
                                };
                                QuantWorkingOrdersResponse a = await Quant.StartAutoWork(r.ChangedId, aw);
                                sMsg += String.IsNullOrEmpty(a.Error) ? ", auto-working to " + cap.Value.ToString("0.00", CultureInfo.InvariantCulture) : " (auto-work not started: " + a.Error + ")";
                            }
                        }
                        sent.Add(sMsg);
                        if (OrderPlaced != null) OrderPlaced(r.ChangedId);
                    }

                    bool fRecorded = false;
                    if (batch.Items.Count > 0)
                    {
                        QuantCloseReportResponse rec = await Quant.RecordCloseBatch(batch);
                        fRecorded = String.IsNullOrEmpty(rec.Error);
                    }

                    var report = new List<string>();
                    report.AddRange(sent);
                    if (failed.Count > 0)
                    {
                        report.Add("");
                        report.Add("Not sent:");
                        report.AddRange(failed);
                    }
                    if (fRecorded)
                    {
                        report.Add("");
                        report.Add("Open the fill cost report? It follows these orders as they fill (Toolbox: Get Me Out Report).");
                    }
                    var answer = await MessageBox.ShowAsync(string.Join("\r\n", report), "Close Entire Position",
                        fRecorded ? MessageBoxButtons.YesNo : MessageBoxButtons.OK, failed.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                    if (fRecorded && answer == DialogResult.Yes) new QuantCloseReport(batch.BatchId).Show();
                    if (failed.Count == 0) Close();
                    else await LoadAsync();   // what's left (the sent ones now count as working)
                }
                finally
                {
                    _sending = false;
                    if (!IsDisposed) btnGo.Enabled = _last != null && _last.Orders.Count > 0;
                }
            });
        }

        // ---------------- formatting ----------------

        private static int Units(QuantCloseAllOrder o) { return QuantOrderMath.SpreadQuantity(o.Legs); }
        private static int Multiplier(QuantCloseAllOrder o) { return o.Legs.Count == 0 ? 100 : o.Legs[0].Multiplier; }
        private static string Price(double? d) { return d.HasValue ? Math.Abs(d.Value).ToString("0.00", CultureInfo.InvariantCulture) + (d.Value < 0 ? " CR" : " DR") : ""; }
        private static string Signed(double d) { return (d > 0 ? "+" : "") + d.ToString("#,##0", CultureInfo.InvariantCulture); }
        private static string Money(double d) { return (d < 0 ? "-$" : "$") + Math.Abs(d).ToString("#,##0.00", CultureInfo.InvariantCulture); }
        private static string SignedMoney(double d) { return (d > 0 ? "+" : "") + Money(d); }
    }
}
