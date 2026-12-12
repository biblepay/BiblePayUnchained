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
    // History tab: the user's filled option orders, straight from TastyTrade (so fills from TastyTrade's own app show
    // too), newest first, over the chosen number of days and optionally one symbol. Loaded on the first visit and on
    // Refresh (not polled: it can be a long list).
    // Right-click an order:
    //   Enter Closing Order                - the same legs flipped, same size, into the Trade tab.
    //   Enter Closing Order - Max Quantity - sized to everything the account still holds of that spread (bought the
    //                                        same butterfly 11 times: closes all 11).
    // Either way it only fills in the Trade tab; Submit there reviews it and sends it.
    public partial class QuantHistoryPanel : UserControl
    {
        // A closing order is ready (legs, and a note to show, e.g. how the max quantity was worked out).
        public event Action<List<QuantOrderLeg>, string> ClosingOrderReady;

        private readonly ContextMenu _menu = new ContextMenu();
        private QuantWorkingOrder _menuOrder;
        private bool _loaded, _busy;

        private static readonly Color Up = Color.FromArgb(0x1e, 0x8e, 0x3e);
        private static readonly Color Down = Color.FromArgb(0xd9, 0x30, 0x25);

        public QuantHistoryPanel()
        {
            InitializeComponent();
            cboDays.Items.AddRange(new object[] { "7 days", "30 days", "90 days", "180 days", "365 days" });
            cboDays.SelectedIndex = 1;
            _menu.MenuItems.Add(new MenuItem("Enter Closing Order", async (s, e) => await EnterClosing(_menuOrder, fMax: false)));
            _menu.MenuItems.Add(new MenuItem("Enter Closing Order - Max Quantity", async (s, e) => await EnterClosing(_menuOrder, fMax: true)));
            grid.CellContextMenuNeeded += grid_CellContextMenuNeeded;
        }

        // Called by QuantMain when the tab is shown: loads the first time only.
        public async Task ShowAsync()
        {
            if (!_loaded) await LoadAsync();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadAsync();
        }

        private async void cboDays_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_loaded) await LoadAsync();
        }

        private async void chkOpenOnly_CheckedChanged(object sender, EventArgs e)
        {
            if (_loaded) await LoadAsync();
        }

        private async void txtSymbol_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) await LoadAsync();
        }

        private int Days()
        {
            int n;
            string s = Convert.ToString(cboDays.SelectedItem) ?? "30";
            return int.TryParse(s.Split(' ')[0], out n) ? n : 30;
        }

        private async Task LoadAsync()
        {
            if (_busy) return;
            _busy = true;
            _loaded = true;
            lblStatus.Text = "Loading filled orders from TastyTrade...";
            lblStatus.ForeColor = Color.Gray;
            try
            {
                QuantWorkingOrdersResponse r = await Quant.GetOrderHistory(Days(), (txtSymbol.Text ?? "").Trim().ToUpperInvariant(), chkOpenOnly.Checked);
                Application.Update(this, () => Show(r));
            }
            finally
            {
                _busy = false;
            }
        }

        private void Show(QuantWorkingOrdersResponse r)
        {
            if (IsDisposed) return;
            if (!String.IsNullOrEmpty(r.Error))
            {
                lblStatus.Text = r.Error;
                lblStatus.ForeColor = Down;
                return;
            }
            grid.Rows.Clear();
            foreach (var o in r.Orders)
            {
                int i = grid.Rows.Add();
                DataGridViewRow row = grid.Rows[i];
                row.Tag = o;
                row.Cells[colFilled.Index].Value = QuantOptionPricing.ToCentral(o.Updated)
                    .ToString("MM/dd/yy HH:mm", CultureInfo.InvariantCulture);
                row.Cells[colSymbol.Index].Value = o.Underlying;
                row.Cells[colOrder.Index].Value = QuantWorkingOrdersPanel.Describe(o);
                row.Cells[colOrder.Index].ToolTipText = string.Join("\r\n", o.Legs.Select(l =>
                    (l.Action != "" ? l.Action : l.Side) + " " + l.Quantity + " " + l.ExpirationLabel + " " + QuantOrderMath.Px(l.Strike) + " " + l.OptionType));
                row.Cells[colPrice.Index].Value = o.LimitPrice.ToString("0.00", CultureInfo.InvariantCulture) + (o.PriceEffect == QuantOrder.Credit ? " CR" : " DR");
                row.Cells[colPrice.Index].Style.ForeColor = o.PriceEffect == QuantOrder.Credit ? Up : Down;
                row.Cells[colOpenClose.Index].Value = OpenClose(o);
                row.Cells[colAccount.Index].Value = o.Account;
                row.Cells[colSource.Index].Value = o.Source == "QUANT" ? "Quant" + (o.ReplaceCount > 0 ? " r" + o.ReplaceCount : "")
                    + (o.AutoWork != null ? " auto" : "") : "TastyTrade";
            }
            lblEmpty.Text = chkOpenOnly.Checked ? "No filled orders in this period that are still open." : "No filled option orders in this period.";
            lblEmpty.Visible = r.Orders.Count == 0;
            lblStatus.Text = r.Orders.Count + (chkOpenOnly.Checked ? " still-open" : "") + " filled order" + (r.Orders.Count == 1 ? "" : "s")
                + " in " + Days() + " days.  Right-click one to close it.";
            lblStatus.ForeColor = Color.Gray;
        }

        // OPEN / CLOSE / MIXED, from the legs' broker actions.
        private static string OpenClose(QuantWorkingOrder o)
        {
            bool fOpen = o.Legs.Any(l => l.Action.EndsWith("Open", StringComparison.OrdinalIgnoreCase));
            bool fClose = o.Legs.Any(l => l.Action.EndsWith("Close", StringComparison.OrdinalIgnoreCase));
            return fOpen && fClose ? "MIXED" : fOpen ? "OPEN" : fClose ? "CLOSE" : "";
        }

        private void grid_CellContextMenuNeeded(object sender, DataGridViewCellContextMenuNeededEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var o = grid.Rows[e.RowIndex].Tag as QuantWorkingOrder;
            if (o == null) return;
            _menuOrder = o;
            grid.Rows[e.RowIndex].Selected = true;
            e.ContextMenu = _menu;
        }

        private async Task EnterClosing(QuantWorkingOrder o, bool fMax)
        {
            if (o == null) return;
            lblStatus.Text = fMax ? "Checking the account's positions..." : "Preparing the closing order...";
            lblStatus.ForeColor = Color.Gray;
            QuantClosingOrderResponse r = await Quant.GetClosingOrder(o, fMax);
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                if (!String.IsNullOrEmpty(r.Error))
                {
                    lblStatus.Text = r.Error;
                    lblStatus.ForeColor = Down;
                    AlertBox.Show(r.Error, MessageBoxIcon.Warning);
                    return;
                }
                lblStatus.Text = "Closing order sent to the Trade tab." + (r.Note != "" ? "  " + r.Note : "");
                if (ClosingOrderReady != null) ClosingOrderReady(r.Legs, r.Note);
            });
        }
    }
}
