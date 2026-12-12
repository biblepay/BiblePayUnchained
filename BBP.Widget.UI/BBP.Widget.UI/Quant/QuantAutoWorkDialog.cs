using BBPModelShared.Quant;
using System;
using System.Drawing;
using System.Globalization;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Auto-work settings for one working order: step (% of the price), the pause between steps, the max move (% from
    // the price now) and the cap (the most to pay for a debit / the least to take for a credit). Step, pause and max
    // move start from the user's Order settings (Home tab gear). Raising the max move above that default is allowed
    // for this one order, e.g. a cheap option on an illiquid ticker, but it turns red with a warning so it's deliberate.
    // The API does the stepping, so it keeps going with Quant closed.
    public class QuantAutoWorkDialog : Form
    {
        private readonly NumericUpDown numStep = new NumericUpDown();
        private readonly NumericUpDown numInterval = new NumericUpDown();
        private readonly NumericUpDown numMaxMove = new NumericUpDown();
        private readonly Label lblMoveWarn = new Label();
        private readonly TextBox txtCap = new TextBox();
        private readonly Label lblCapInfo = new Label();
        private readonly NumericUpDown numMaxSteps = new NumericUpDown();
        private readonly bool _debit;
        private readonly decimal _price;
        private readonly QuantUserSettings _user;
        private bool _filling;

        private static readonly Color Warn = Color.FromArgb(0xd9, 0x30, 0x25);
        private static readonly Color WarnBack = Color.FromArgb(0xfc, 0xe8, 0xe6);

        public QuantAutoWork Settings { get; private set; }

        public QuantAutoWorkDialog(QuantWorkingOrder o, decimal dSuggestedCap, QuantUserSettings user)
        {
            _debit = o.PriceEffect == QuantOrder.Debit;
            _price = o.LimitPrice;
            _user = user ?? new QuantUserSettings();
            Text = "Auto-work " + o.Underlying + " " + o.SpreadName;
            ClientSize = new Size(470, 420);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Fixed;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new Label
            {
                Location = new Point(16, 12),
                Size = new Size(440, 60),
                Text = "While the order is live (market open), give a step every pause until it fills, never past the cap. "
                    + "Now @" + F(_price) + (_debit ? " DR: each step pays more." : " CR: each step asks less."),
            });

            AddRow("Step (% of price)", numStep, 80);
            numStep.DecimalPlaces = 1;
            numStep.Increment = 0.5m;
            numStep.Minimum = 0.1m;
            numStep.Maximum = 10m;
            numStep.Value = Clamp(numStep, _user.OrderStepPercent);

            AddRow("Pause between steps (sec)", numInterval, 120);
            numInterval.Minimum = 10;
            numInterval.Maximum = 3600;
            numInterval.Increment = 5;
            numInterval.Value = Clamp(numInterval, _user.OrderStepIntervalSeconds);

            // Warning line above the max move box, shown when it's above the user's default.
            lblMoveWarn.Location = new Point(196, 156);
            lblMoveWarn.Size = new Size(260, 20);
            lblMoveWarn.ForeColor = Warn;
            lblMoveWarn.Visible = false;
            Controls.Add(lblMoveWarn);

            AddRow("Max move (% from now)", numMaxMove, 178);
            numMaxMove.DecimalPlaces = 1;
            numMaxMove.Minimum = 1m;
            numMaxMove.Maximum = 500m;
            numMaxMove.Increment = 5m;
            numMaxMove.Value = Clamp(numMaxMove, _user.OrderMaxCapPercent);
            numMaxMove.ValueChanged += (s, e) => MaxMoveChanged();

            AddRow(_debit ? "Cap: pay at most" : "Cap: take at least", txtCap, 218);
            txtCap.TextAlign = HorizontalAlignment.Right;
            txtCap.TextChanged += (s, e) => { if (!_filling) ShowCapInfo(); };
            lblCapInfo.Location = new Point(324, 224);
            lblCapInfo.Size = new Size(140, 20);
            lblCapInfo.ForeColor = Color.Gray;
            Controls.Add(lblCapInfo);
            decimal limit0 = Limit();
            SetCap(_debit ? Math.Min(dSuggestedCap, limit0) : Math.Max(dSuggestedCap, limit0));

            AddRow("Max steps", numMaxSteps, 258);
            numMaxSteps.Minimum = 1;
            numMaxSteps.Maximum = 200;
            numMaxSteps.Value = 50;

            Controls.Add(new Label
            {
                Location = new Point(16, 300),
                Size = new Size(440, 54),
                ForeColor = Color.Gray,
                Text = "At least one tick per step. It stops on a fill, a cancel, at the cap (the order keeps working there), or after Max steps. "
                    + "Your defaults are in Home, gear, Order settings.",
            });

            var btnStart = new Button { Text = "Start", Location = new Point(246, 374), Size = new Size(100, 30) };
            var btnCancel = new Button { Text = "Cancel", Location = new Point(356, 374), Size = new Size(100, 30) };
            btnStart.Click += (s, e) => Start();
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnStart);
            Controls.Add(btnCancel);
            AcceptButton = btnStart;
            CancelButton = btnCancel;
            MaxMoveChanged();
        }

        private void AddRow(string sLabel, Control c, int y)
        {
            Controls.Add(new Label { Text = sLabel, Location = new Point(16, y + 6), Size = new Size(176, 20) });
            c.Location = new Point(196, y);
            c.Size = new Size(120, 30);
            Controls.Add(c);
        }

        // The furthest the cap may go with the max move shown now.
        private decimal Limit()
        {
            return QuantUserSettings.CapLimit(_price, _debit, numMaxMove.Value);
        }

        // Above the default: red, with a warning, but allowed. The cap follows the new limit when it was sitting on
        // the old one (or is now past it).
        private void MaxMoveChanged()
        {
            bool fOver = numMaxMove.Value > _user.OrderMaxCapPercent;
            numMaxMove.ForeColor = fOver ? Warn : Color.Empty;
            numMaxMove.BackColor = fOver ? WarnBack : Color.Empty;
            lblMoveWarn.Visible = fOver;
            lblMoveWarn.Text = "Over your " + Pct(_user.OrderMaxCapPercent) + " default: this order only";

            decimal cap;
            decimal limit = Limit();
            if (TryCap(out cap) && (_debit ? cap > limit : cap < limit)) SetCap(limit);
            else ShowCapInfo();
        }

        private void SetCap(decimal d)
        {
            _filling = true;
            try { txtCap.Text = F(d); }
            finally { _filling = false; }
            ShowCapInfo();
        }

        // "+18.5%" next to the cap; red when it's past the limit.
        private void ShowCapInfo()
        {
            decimal cap;
            if (!TryCap(out cap) || _price <= 0) { lblCapInfo.Text = ""; return; }
            decimal pct = (cap - _price) / _price * 100m;
            bool fPast = _debit ? cap > Limit() : cap < Limit();
            lblCapInfo.Text = (pct >= 0 ? "+" : "") + pct.ToString("0.#", CultureInfo.InvariantCulture) + "%" + (fPast ? "  past max move" : "");
            lblCapInfo.ForeColor = fPast ? Warn : Color.Gray;
            txtCap.ForeColor = fPast ? Warn : Color.Empty;
        }

        private bool TryCap(out decimal cap)
        {
            return decimal.TryParse((txtCap.Text ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out cap) && cap > 0;
        }

        private void Start()
        {
            decimal cap;
            if (!TryCap(out cap))
            {
                AlertBox.Show("Enter a cap above zero.", MessageBoxIcon.Warning);
                return;
            }
            if (_debit ? cap <= _price : cap >= _price)
            {
                AlertBox.Show("The cap must be " + (_debit ? "above" : "below") + " the order's price (" + F(_price) + ").", MessageBoxIcon.Warning);
                return;
            }
            decimal limit = Limit();
            if (_debit ? cap > limit : cap < limit)
            {
                AlertBox.Show("That cap is past the " + Pct(numMaxMove.Value) + " max move (" + F(limit) + "). Raise Max move to go further.", MessageBoxIcon.Warning);
                return;
            }
            Settings = new QuantAutoWork
            {
                StepPercent = numStep.Value,
                IntervalSeconds = (int)numInterval.Value,
                MaxMovePercent = numMaxMove.Value,
                Cap = Math.Round(cap, 2),
                MaxSteps = (int)numMaxSteps.Value,
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private static decimal Clamp(NumericUpDown n, decimal d)
        {
            return Math.Max(n.Minimum, Math.Min(n.Maximum, d));
        }

        private static string Pct(decimal d)
        {
            return d.ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        private static string F(decimal d)
        {
            return d.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
