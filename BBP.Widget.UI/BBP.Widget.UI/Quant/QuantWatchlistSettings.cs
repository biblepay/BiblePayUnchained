using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Quant settings (the gear on the Home tab's watchlist).
    // Watchlists: pick which list is shown, create, rename or delete lists.
    // Order settings (per user, stored by the API, saved on Close): auto-work's max price move (default 25%), the
    // price step for Give / Take and auto-work (default 1%), and auto-work's pause between steps (default 10 s).
    // "Give" always means toward the market: a higher price on a debit (buy), a lower one on a credit (sell).
    // Summary tab: show Net Liquidation Value / Option Buying Power (each off unless ticked; saved on Close too).
    // All the work goes through the panel, which calls the API and redraws; this dialog just redraws its picker
    // whenever the panel says the lists changed.
    public partial class QuantWatchlistSettings : Form
    {
        private readonly QuantWatchlistPanel _panel;
        private bool _filling;

        public QuantWatchlistSettings(QuantWatchlistPanel panel)
        {
            InitializeComponent();
            BuildProfitGroup();
            _panel = panel;
            _panel.ListsChanged += Panel_ListsChanged;
            this.FormClosed += (s, e) => _panel.ListsChanged -= Panel_ListsChanged;
            FillCombo();
        }

        private void Panel_ListsChanged()
        {
            if (!IsDisposed) FillCombo();
        }

        private void FillCombo()
        {
            _filling = true;
            try
            {
                cboLists.Items.Clear();
                int nSel = -1;
                for (int i = 0; i < _panel.Lists.Count; i++)
                {
                    var l = _panel.Lists[i];
                    cboLists.Items.Add(l.Name + " (" + l.Symbols.Count + ")");
                    if (l.Id == _panel.CurrentId) nSel = i;
                }
                cboLists.SelectedIndex = nSel;
                txtName.Text = nSel >= 0 ? _panel.Lists[nSel].Name : "";
                btnDelete.Enabled = _panel.Lists.Count > 1;   // always keep one list
            }
            finally
            {
                _filling = false;
            }
        }

        private async void cboLists_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_filling) return;
            int i = cboLists.SelectedIndex;
            if (i < 0 || i >= _panel.Lists.Count) return;
            await _panel.SelectListAsync(_panel.Lists[i].Id);
            FillCombo();
            Flush();
        }

        private async void btnNew_Click(object sender, EventArgs e)
        {
            string sName = txtName.Text.Trim();
            if (sName == "") { AlertBox.Show("Type a name for the new list first."); return; }
            await _panel.CreateListAsync(sName);
            FillCombo();
            Flush();
        }

        private async void btnRename_Click(object sender, EventArgs e)
        {
            string sName = txtName.Text.Trim();
            if (sName == "") { AlertBox.Show("Type the new name first."); return; }
            await _panel.RenameCurrentListAsync(sName);
            FillCombo();
            Flush();
        }

        private async void btnDelete_Click(object sender, EventArgs e)
        {
            int i = cboLists.SelectedIndex;
            if (i < 0 || i >= _panel.Lists.Count) return;
            var list = _panel.Lists[i];
            if (await MessageBox.ShowAsync("Delete the watchlist '" + list.Name + "' and its " + list.Symbols.Count + " symbols?",
                    "Delete Watchlist", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            await _panel.DeleteCurrentListAsync();
            FillCombo();
            Flush();
        }

        // ---------------- profit alert (Summary tab), built here ----------------

        private readonly GroupBox grpProfit = new GroupBox();
        private readonly NumericUpDown numProfitDollars = new NumericUpDown();
        private readonly NumericUpDown numProfitPercent = new NumericUpDown();
        private readonly NumericUpDown numJumpDollars = new NumericUpDown();
        private readonly NumericUpDown numJumpMinutes = new NumericUpDown();

        // Under the Summary group; the dialog grows to fit and Close moves below it.
        private void BuildProfitGroup()
        {
            grpProfit.Text = "Profit alert (Summary tab, 0 = off)";
            grpProfit.Location = new System.Drawing.Point(12, 498);
            grpProfit.Size = new System.Drawing.Size(416, 170);
            Num(numProfitDollars, "Up at least ($)", 26, 0, 100000000m, 2, 100m,
                "Alert when a symbol's open P/L reaches this many dollars.");
            Num(numProfitPercent, "Up at least (% of debit / credit)", 64, 0, 10000m, 1, 5m,
                "Alert when a symbol's open P/L reaches this % of what it was opened for (the net debit paid or credit received).");
            Num(numJumpDollars, "Up this much ($) ...", 102, 0, 100000000m, 2, 100m,
                "Alert when a symbol's P/L rises this many dollars within the minutes below (a sudden gain you can't explain).");
            Num(numJumpMinutes, "... within (minutes)", 136, 1, 390, 0, 5m, "The window for the jump above.");
            numProfitPercent.Value = QuantUserSettings.DefaultProfitAlertPercent;
            numJumpMinutes.Value = QuantUserSettings.DefaultProfitJumpMinutes;
            Controls.Add(grpProfit);
            ClientSize = new System.Drawing.Size(ClientSize.Width, 724);
            btnClose.Location = new System.Drawing.Point(btnClose.Left, 680);
        }

        private void Num(NumericUpDown n, string sLabel, int y, decimal min, decimal max, int nDecimals, decimal step, string sTip)
        {
            grpProfit.Controls.Add(new Label { Text = sLabel, Location = new System.Drawing.Point(12, y + 6), Size = new System.Drawing.Size(270, 20), ToolTipText = sTip });
            n.Location = new System.Drawing.Point(296, y);
            n.Size = new System.Drawing.Size(100, 30);
            n.Minimum = min;
            n.Maximum = max;
            n.DecimalPlaces = nDecimals;
            n.Increment = step;
            n.TextAlign = HorizontalAlignment.Right;
            n.ToolTipText = sTip;
            grpProfit.Controls.Add(n);
        }

        // ---------------- order settings (saved on Close) ----------------

        private QuantUserSettings _loaded;
        private bool _closing;

        private async void QuantWatchlistSettings_Load(object sender, EventArgs e)
        {
            grpOrder.Enabled = false;
            grpSummary.Enabled = false;
            grpProfit.Enabled = false;
            QuantUserSettings s = await Quant.GetUserSettings();
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                if (!String.IsNullOrEmpty(s.Error))
                {
                    lblOrderHint.Text = "Couldn't load your order settings: " + s.Error;
                    lblOrderHint.ForeColor = System.Drawing.Color.FromArgb(0xd9, 0x30, 0x25);
                    return;
                }
                _loaded = s;
                numMaxCap.Value = Clamp(numMaxCap, s.OrderMaxCapPercent);
                numStep.Value = Clamp(numStep, s.OrderStepPercent);
                numInterval.Value = Clamp(numInterval, s.OrderStepIntervalSeconds);
                chkNetLiq.Checked = s.ShowNetLiquidation;
                chkOptionBp.Checked = s.ShowOptionBuyingPower;
                numProfitDollars.Value = Clamp(numProfitDollars, s.ProfitAlertDollars);
                numProfitPercent.Value = Clamp(numProfitPercent, s.ProfitAlertPercent);
                numJumpDollars.Value = Clamp(numJumpDollars, s.ProfitJumpDollars);
                numJumpMinutes.Value = Clamp(numJumpMinutes, s.ProfitJumpMinutes);
                grpOrder.Enabled = true;
                grpSummary.Enabled = true;
                grpProfit.Enabled = true;
            });
        }

        private bool OrderSettingsChanged()
        {
            return _loaded != null && (numMaxCap.Value != _loaded.OrderMaxCapPercent || numStep.Value != _loaded.OrderStepPercent
                || (int)numInterval.Value != _loaded.OrderStepIntervalSeconds
                || chkNetLiq.Checked != _loaded.ShowNetLiquidation || chkOptionBp.Checked != _loaded.ShowOptionBuyingPower
                || numProfitDollars.Value != _loaded.ProfitAlertDollars || numProfitPercent.Value != _loaded.ProfitAlertPercent
                || numJumpDollars.Value != _loaded.ProfitJumpDollars || (int)numJumpMinutes.Value != _loaded.ProfitJumpMinutes);
        }

        private async void btnClose_Click(object sender, EventArgs e)
        {
            if (OrderSettingsChanged())
            {
                btnClose.Enabled = false;
                QuantUserSettings r = await Quant.SaveUserSettings(new QuantUserSettings
                {
                    OrderMaxCapPercent = numMaxCap.Value,
                    OrderStepPercent = numStep.Value,
                    OrderStepIntervalSeconds = (int)numInterval.Value,
                    ShowNetLiquidation = chkNetLiq.Checked,
                    ShowOptionBuyingPower = chkOptionBp.Checked,
                    ProfitAlertDollars = numProfitDollars.Value,
                    ProfitAlertPercent = numProfitPercent.Value,
                    ProfitJumpDollars = numJumpDollars.Value,
                    ProfitJumpMinutes = (int)numJumpMinutes.Value,
                });
                if (!String.IsNullOrEmpty(r.Error))
                {
                    Application.Update(this, () =>
                    {
                        btnClose.Enabled = true;
                        AlertBox.Show("Couldn't save the order settings: " + r.Error, MessageBoxIcon.Warning);
                    });
                    return;
                }
                QuantUserSettingsCache.Set(r);
                _loaded = r;
            }
            Application.Update(this, () => { _closing = true; Close(); });
        }

        // The title bar's X saves too.
        private void QuantWatchlistSettings_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_closing || !OrderSettingsChanged()) return;
            e.Cancel = true;
            btnClose_Click(this, EventArgs.Empty);
        }

        private static decimal Clamp(NumericUpDown n, decimal d)
        {
            return Math.Max(n.Minimum, Math.Min(n.Maximum, d));
        }

        // Push changes made after an await to the browser now (Wisej already answered the click).
        private void Flush()
        {
            Application.Update(this, () => { });
        }
    }
}
