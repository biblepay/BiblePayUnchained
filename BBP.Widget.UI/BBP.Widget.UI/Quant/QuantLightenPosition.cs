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
    // Toolbox, Lighten Position: three sliders, -100% to +100%, and the API's proposed order of up to 4 legs.
    //   Close Quantity - how much of each leg held to trade (+10% of 25/25/24/26 = about 3/3/3/3; negative adds).
    //   Delta / Theta  - the change wanted in the position's total, as a % of today's (long 1200 delta at -10% = -120).
    //                    Both start in the middle: no change.
    //   "Allow me to open new strikes" - off: only the legs held, as close as it gets; on: nearby strikes may be opened
    //                    so the delta and theta targets can actually be met.
    // The trade is worked out again a moment after a slider stops moving. Submit reviews it at the broker and sends it
    // (then it's on the Orders tab); Open in Trade tab loads it there to finish by hand.
    public class QuantLightenPosition : Form
    {
        public event Action<string> OrderPlaced;
        public event Action<List<QuantOrderLeg>, string> OpenInTradeTab;

        private readonly string _symbol;
        private readonly TrackBar trkQty = new TrackBar();
        private readonly TrackBar trkDelta = new TrackBar();
        private readonly TrackBar trkTheta = new TrackBar();
        private readonly Label lblQty = new Label();
        private readonly Label lblDelta = new Label();
        private readonly Label lblTheta = new Label();
        private readonly CheckBox chkNew = new CheckBox();
        private readonly Label lblSummary = new Label();
        private readonly Label lblNote = new Label();
        private readonly DataGridView grid = new DataGridView();
        private readonly Label lblNatural = new Label();
        private readonly TextBox txtPrice = new TextBox();
        private readonly Label lblEffect = new Label();
        private readonly CheckBox chkGtc = new CheckBox();
        private readonly Button btnFind = new Button();
        private readonly Button btnTrade = new Button();
        private readonly Button btnSubmit = new Button();
        private readonly Timer _debounce = new Timer();

        private QuantLightenResponse _last;
        private string _effect = QuantOrder.Debit;
        private int _seq;
        private bool _submitting;

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color Amber = Color.FromArgb(0xb0, 0x60, 0x00);

        public QuantLightenPosition(string sSymbol)
        {
            _symbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            Text = "Lighten Position - " + _symbol;
            ClientSize = new Size(900, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;

            AddSlider("Close Quantity", trkQty, lblQty, 14, 10, "How much of each leg held to trade. Negative adds to the legs instead.");
            AddSlider("Delta change", trkDelta, lblDelta, 62, 0, "Change in the position's total delta, as a % of today's.");
            AddSlider("Theta change", trkTheta, lblTheta, 110, 0, "Change in the position's total theta, as a % of today's.");

            chkNew.Text = "Allow me to open new strikes";
            chkNew.Location = new Point(16, 158);
            chkNew.Size = new Size(260, 26);
            chkNew.ToolTipText = "Off: only the legs you hold (as close as it gets). On: nearby strikes in the same expirations may be opened to hit the targets.";
            chkNew.CheckedChanged += (s, e) => Schedule();
            Controls.Add(chkNew);

            btnFind.Text = "Find Trade";
            btnFind.Location = new Point(290, 156);
            btnFind.Size = new Size(110, 30);
            btnFind.Click += async (s, e) => await FindAsync();
            Controls.Add(btnFind);

            lblSummary.Location = new Point(16, 194);
            lblSummary.Size = new Size(868, 44);
            lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(lblSummary);

            lblNote.Location = new Point(16, 238);
            lblNote.Size = new Size(868, 22);
            lblNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblNote.ForeColor = Amber;
            lblNote.AutoEllipsis = true;
            Controls.Add(lblNote);

            BuildGrid();

            lblNatural.Location = new Point(16, 596);
            lblNatural.Size = new Size(330, 22);
            lblNatural.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            Controls.Add(lblNatural);

            Controls.Add(new Label { Text = "Limit", Location = new Point(350, 598), Size = new Size(40, 20), Anchor = AnchorStyles.Bottom | AnchorStyles.Left });
            txtPrice.Location = new Point(390, 592);
            txtPrice.Size = new Size(80, 30);
            txtPrice.TextAlign = HorizontalAlignment.Right;
            txtPrice.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtPrice.TextChanged += (s, e) => ShowEffect();
            Controls.Add(txtPrice);

            lblEffect.Location = new Point(476, 598);
            lblEffect.Size = new Size(64, 20);
            lblEffect.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblEffect.Cursor = Cursors.Hand;
            lblEffect.ToolTipText = "Click to switch between DEBIT and CREDIT (or type a negative limit for a credit)";
            lblEffect.Click += (s, e) =>
            {
                _effect = Effect() == QuantOrder.Credit ? QuantOrder.Debit : QuantOrder.Credit;
                decimal d;
                if (decimal.TryParse((txtPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d) && d < 0)
                    txtPrice.Text = Math.Abs(d).ToString("0.00", CultureInfo.InvariantCulture);
                ShowEffect();
            };
            Controls.Add(lblEffect);

            chkGtc.Text = "GTC";
            chkGtc.Location = new Point(546, 594);
            chkGtc.Size = new Size(64, 26);
            chkGtc.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            chkGtc.ToolTipText = "Good 'til canceled: the order stays working after today's close (off: a Day order, which expires at the close)";
            Controls.Add(chkGtc);

            btnTrade.Text = "Open in Trade tab";
            btnTrade.Location = new Point(620, 590);
            btnTrade.Size = new Size(140, 32);
            btnTrade.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTrade.Enabled = false;
            btnTrade.Click += (s, e) =>
            {
                if (_last == null || _last.Legs.Count == 0) return;
                if (OpenInTradeTab != null) OpenInTradeTab(_last.Legs.Select(l => l.Clone()).ToList(), "Lighten Position: " + Summary(_last));
                Close();
            };
            Controls.Add(btnTrade);

            btnSubmit.Text = "Submit...";
            btnSubmit.Location = new Point(770, 590);
            btnSubmit.Size = new Size(114, 32);
            btnSubmit.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSubmit.Enabled = false;
            btnSubmit.Click += async (s, e) => await SubmitAsync();
            Controls.Add(btnSubmit);

            _debounce.Interval = 800;
            _debounce.Tick += async (s, e) => { _debounce.Stop(); await FindAsync(); };
            this.Disposed += (s, e) => _debounce.Dispose();
            this.Load += async (s, e) => await FindAsync();
        }

        private void AddSlider(string sName, TrackBar trk, Label lbl, int y, int nValue, string sTip)
        {
            Controls.Add(new Label { Text = sName, Location = new Point(16, y + 12), Size = new Size(120, 20), ToolTipText = sTip });
            Controls.Add(new Label { Text = "-100%", Location = new Point(136, y + 12), Size = new Size(44, 20), ForeColor = Color.Gray });
            trk.Location = new Point(180, y);
            trk.Size = new Size(560, 44);
            trk.Minimum = -100;
            trk.Maximum = 100;
            trk.TickFrequency = 10;
            trk.SmallChange = 1;
            trk.LargeChange = 5;
            trk.Value = nValue;
            trk.ToolTipText = sTip;
            trk.ValueChanged += (s, e) => { ShowSliders(); Schedule(); };
            Controls.Add(trk);
            Controls.Add(new Label { Text = "+100%", Location = new Point(744, y + 12), Size = new Size(48, 20), ForeColor = Color.Gray });
            lbl.Location = new Point(800, y + 12);
            lbl.Size = new Size(90, 20);
            lbl.Font = new Font("@defaultBold", 13F, FontStyle.Bold, GraphicsUnit.Pixel);
            Controls.Add(lbl);
            ShowSliders();
        }

        private void BuildGrid()
        {
            grid.Location = new Point(16, 264);
            grid.Size = new Size(868, 320);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowTemplate.Height = 26;
            Col("Side", 70); Col("Qty", 60, true); Col("Exp", 100); Col("Strike", 80, true); Col("Type", 60);
            Col("Held", 70, true); Col("Delta", 70, true); Col("Theta", 70, true);
            Col("Bid", 70, true); Col("Ask", 70, true); Col("Mid", 70, true); Col("", 80);
            Controls.Add(grid);
        }

        private void Col(string sHeader, int nWidth, bool fRight = false)
        {
            var c = new DataGridViewTextBoxColumn { HeaderText = sHeader, Name = "col" + sHeader + grid.Columns.Count, Width = nWidth };
            if (fRight) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(c);
        }

        private void ShowSliders()
        {
            lblQty.Text = Pct(trkQty.Value);
            lblDelta.Text = Pct(trkDelta.Value);
            lblTheta.Text = Pct(trkTheta.Value);
            lblQty.ForeColor = trkQty.Value < 0 ? Down : Color.Black;
        }

        // Work the trade out again a moment after the last change.
        private void Schedule()
        {
            _debounce.Stop();
            _debounce.Start();
        }

        private async Task FindAsync()
        {
            int nSeq = ++_seq;
            var req = new QuantLightenRequest
            {
                Underlying = _symbol,
                QuantityPercent = trkQty.Value,
                DeltaPercent = trkDelta.Value,
                ThetaPercent = trkTheta.Value,
                AllowNewStrikes = chkNew.Checked,
            };
            lblNote.ForeColor = Color.Gray;
            lblNote.Text = "Working out the trade" + (req.AllowNewStrikes ? " (with nearby strikes)" : "") + "...";
            btnSubmit.Enabled = false;
            btnTrade.Enabled = false;
            QuantLightenResponse r = await Quant.GetLightenTrade(req);
            Application.Update(this, () =>
            {
                if (IsDisposed || nSeq != _seq) return;   // a newer request is on its way
                ShowResult(r);
            });
        }

        private void ShowResult(QuantLightenResponse r)
        {
            grid.Rows.Clear();
            if (!String.IsNullOrEmpty(r.Error))
            {
                _last = null;
                lblSummary.Text = "";
                lblNote.ForeColor = Down;
                lblNote.Text = r.Error;
                lblNatural.Text = "";
                txtPrice.Text = "";
                lblEffect.Text = "";
                return;
            }
            _last = r;
            Text = "Lighten Position - " + r.Underlying + "  (account " + r.Account + ")";
            lblSummary.Text = "Position:   delta " + N0(r.PositionDelta) + "   theta " + Money(r.PositionTheta) + "/day   " + r.PositionContracts + " contracts\r\n"
                + "Target:      delta " + Signed(r.TargetDelta) + "   theta " + SignedMoney(r.TargetTheta) + "   " + r.TargetContracts + " contracts"
                + "        This trade:   delta " + Signed(r.TradeDelta) + "   theta " + SignedMoney(r.TradeTheta) + "   " + r.TradeContracts + " contracts";
            lblNote.ForeColor = Amber;
            lblNote.Text = r.Note;

            foreach (var line in r.Lines)
            {
                var l = line.Leg;
                int i = grid.Rows.Add(l.Side, (l.Side == QuantOrderLeg.Buy ? "+" : "-") + l.Quantity, l.ExpirationLabel, QuantOrderMath.Px(l.Strike), l.OptionType,
                    line.NewStrike ? "" : line.Held.ToString("+0;-0;0", CultureInfo.InvariantCulture),
                    line.Delta.ToString("0.00", CultureInfo.InvariantCulture), line.Theta.ToString("0.000", CultureInfo.InvariantCulture),
                    P(line.Bid), P(line.Ask), P(line.Mid), line.NewStrike ? "NEW" : "close");
                if (!line.NewStrike && Math.Sign(line.Held) == (l.Side == QuantOrderLeg.Buy ? 1 : -1)) grid.Rows[i].Cells[11].Value = "add";
                grid.Rows[i].DefaultCellStyle.BackColor = l.Side == QuantOrderLeg.Buy ? Color.FromArgb(0xe8, 0xf5, 0xe9) : Color.FromArgb(0xfc, 0xe8, 0xe6);
                grid.Rows[i].Cells[0].Style.ForeColor = l.Side == QuantOrderLeg.Buy ? Up : Down;
            }

            int g = QuantOrderMath.SpreadQuantity(r.Legs);
            lblNatural.Text = QuantOrderMath.SpreadName(r.Legs) + " x" + g
                + (r.Mid.HasValue ? "   Mid " + Math.Abs(r.Mid.Value).ToString("0.00", CultureInfo.InvariantCulture) + (r.Mid.Value < 0 ? " CR" : " DR") : "   (no quotes)");
            _effect = (r.Mid ?? 0) < 0 ? QuantOrder.Credit : QuantOrder.Debit;
            double dMid = Math.Abs(r.Mid ?? 0);
            txtPrice.Text = Math.Max(0.01, Math.Round(dMid, 2)).ToString("0.00", CultureInfo.InvariantCulture);
            ShowEffect();
            btnSubmit.Enabled = r.Legs.Count > 0;
            btnTrade.Enabled = r.Legs.Count > 0;
        }

        // A negative limit means credit; otherwise the label's choice (starts from the mid's sign).
        private string Effect()
        {
            decimal d;
            if (decimal.TryParse((txtPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d) && d < 0) return QuantOrder.Credit;
            return _effect;
        }

        private void ShowEffect()
        {
            if (_last == null) { lblEffect.Text = ""; return; }
            bool fCredit = Effect() == QuantOrder.Credit;
            lblEffect.Text = fCredit ? QuantOrder.Credit : QuantOrder.Debit;
            lblEffect.ForeColor = fCredit ? Up : Down;
        }

        private QuantOrder BuildOrder()
        {
            var legs = _last.Legs.Select(l => l.Clone()).ToList();
            decimal d;
            decimal.TryParse((txtPrice.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out d);
            return new QuantOrder
            {
                Underlying = _last.Underlying,
                Legs = legs,
                SpreadName = QuantOrderMath.SpreadName(legs),
                Quantity = QuantOrderMath.SpreadQuantity(legs),
                LimitPrice = Math.Abs(d),
                PriceEffect = Effect(),
                TimeInForce = chkGtc.Checked ? "GTC" : "DAY",
            };
        }

        // Same review as the Trade tab: a dry run at the broker, then Yes sends it for real.
        private async Task SubmitAsync()
        {
            if (_submitting || _last == null || _last.Legs.Count == 0) return;
            QuantOrder o = BuildOrder();
            if (o.LimitPrice <= 0) { AlertBox.Show("Enter a limit price.", MessageBoxIcon.Warning); return; }
            _submitting = true;
            btnSubmit.Enabled = false;
            QuantOrderPreviewResponse preview = await Quant.PreviewOrder(o);
            string sClientOrderId = Guid.NewGuid().ToString();
            Application.Update(this, async () =>
            {
                try
                {
                    if (IsDisposed) return;
                    var lines = new List<string> { o.Describe(), "" };
                    var legs = preview != null && preview.Legs.Count == o.Legs.Count ? preview.Legs : o.Legs;
                    foreach (var l in legs)
                        lines.Add((l.Action != "" ? l.Action.ToUpperInvariant() : l.Side) + " " + l.Quantity + "  " + l.Underlying + "  " + l.ExpirationLabel
                            + "  " + QuantOrderMath.Px(l.Strike) + "  " + l.OptionType);
                    lines.Add("");
                    lines.Add("This trade: delta " + Signed(_last.TradeDelta) + ", theta " + SignedMoney(_last.TradeTheta) + "/day, " + _last.TradeContracts + " contracts");
                    lines.Add("Total " + (o.PriceEffect == QuantOrder.Credit ? "CR" : "DR") + " " + o.TotalAmount.ToString("$#,##0.00", CultureInfo.InvariantCulture)
                        + "   (" + o.OrderType + " " + o.TimeInForce + ")");
                    if (preview == null || !String.IsNullOrEmpty(preview.Error))
                    {
                        lines.Add("");
                        lines.Add("The broker's review failed: " + (preview == null ? "no answer" : preview.Error));
                        await MessageBox.ShowAsync(string.Join("\r\n", lines), "Review Order", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    lines.Add("Account " + preview.Account
                        + (preview.BuyingPowerChange.HasValue ? "   Buying power " + (preview.BuyingPowerChange.Value < 0 ? "-" : "+")
                            + Math.Abs(preview.BuyingPowerChange.Value).ToString("$#,##0.00", CultureInfo.InvariantCulture) : "")
                        + (preview.Fees.HasValue ? "   Fees " + preview.Fees.Value.ToString("$#,##0.00", CultureInfo.InvariantCulture) : ""));
                    foreach (string w in preview.Warnings) lines.Add("Warning: " + w);
                    lines.Add("");
                    lines.Add("Send this order to TastyTrade now? It is a REAL order.");
                    if (await MessageBox.ShowAsync(string.Join("\r\n", lines), "Review Order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                    QuantWorkingOrdersResponse r = await Quant.PlaceOrder(o, sClientOrderId);
                    Application.Update(this, () =>
                    {
                        if (IsDisposed) return;
                        if (!String.IsNullOrEmpty(r.Error)) { AlertBox.Show(r.Error, MessageBoxIcon.Warning); return; }
                        var placed = r.Orders.FirstOrDefault(x => x.Id == r.ChangedId);
                        AlertBox.Show("Order sent: " + (placed == null ? "see the Orders tab" : placed.Status) + ".");
                        if (OrderPlaced != null) OrderPlaced(r.ChangedId);
                        Close();
                    });
                }
                finally
                {
                    _submitting = false;
                    if (!IsDisposed) btnSubmit.Enabled = _last != null && _last.Legs.Count > 0;
                }
            });
        }

        private static string Summary(QuantLightenResponse r)
        {
            return "delta " + Signed(r.TradeDelta) + " (target " + Signed(r.TargetDelta) + "), theta " + SignedMoney(r.TradeTheta)
                + " (target " + SignedMoney(r.TargetTheta) + "), " + r.TradeContracts + " contracts. Review the price before you submit.";
        }

        private static string Pct(int n) { return (n > 0 ? "+" : "") + n + "%"; }
        private static string N0(double d) { return d.ToString("#,##0", CultureInfo.InvariantCulture); }
        private static string Signed(double d) { return (d > 0 ? "+" : "") + d.ToString("#,##0", CultureInfo.InvariantCulture); }
        private static string Money(double d) { return (d < 0 ? "-$" : "$") + Math.Abs(d).ToString("#,##0.00", CultureInfo.InvariantCulture); }
        private static string SignedMoney(double d) { return (d > 0 ? "+" : "") + Money(d); }
        private static string P(double? d) { return d.HasValue ? d.Value.ToString("0.00", CultureInfo.InvariantCulture) : ""; }
    }
}
