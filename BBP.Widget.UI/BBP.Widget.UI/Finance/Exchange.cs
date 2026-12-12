
using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Wisej.Web;
using DataGridView = Wisej.Web.DataGridView;

namespace BBP.WIDGET.UI
{

    public partial class Exchange : Form
    {
        public Exchange()
        {
            InitializeComponent();
            dgvSell.RowHeadersVisible = false;
            dgvBuy.RowHeadersVisible = false;
            bool f1 = Init("Load").Result;
        }

        //private User _CurrentUser = null;
        private ERC20Balance _erc20balance = new ERC20Balance(1);
        private static string BBP_ROUTER = "0xF4D7A0C6d97960A5A28ef4A4A1F511e978A76e90";   // router V2 (2026-11-20); V1 was 0x64c8F28B2f4a5cfA2c141B406F10CF7fCa816d5b

        private async Task<bool> Init(string sRefreshType)
        {
            _erc20balance = new ERC20Balance(1);
            await PopulateExchangeMain(sRefreshType);
            Application.Update(this);
            return true;
        }


        private static OrderBook _lastOrderBook = null;

        private async Task<bool> PopulateExchangeMain(string sRefreshType)
        {
            Order oRefresh = new Order();
            oRefresh.Action = sRefreshType;
            OrderBook ob = await BBPAPI.Interface.Core.GetOrderBook(oRefresh);
            await PopulateExchange(dgvSell, ob.Sells, "SELL");
            await PopulateExchange(dgvBuy, ob.Buys, "BUY");
            lblMidPrice.Text = ob.Mid.ToString();

            lblBBPBalance.Text = _erc20balance.GetBal("BBP").ToStr();
            lblShibBalance.Text = _erc20balance.GetBal("SHIBA").ToStr();
            lblBSCBalance.Text = _erc20balance.GetBal("BSC").ToStr();
            txtAddress.Text = AppSession.BBP.ERC20Address;
            //Application.Session.Erc. _erc20balance.ERC20Address;

            txtQuantity.BackColor = Color.LightGray;
            txtPrice.BackColor = Color.LightGray;
            txtAddress.BackColor = Color.LightGray;
            string sDiag = Math.Round(ob.SquarenessBuy, 2).ToString() + ":" + Math.Round(ob.SquarenessSell, 2).ToString();
            lblDiag.Text = sDiag;
            // Shiba/USD
            ModelNew.Shared.PriceQuote pq = new ModelNew.Shared.PriceQuote();
            pq.Symbol = "SHIB/USD";
            OrderResult orShibPrice = await BBPAPI.Interface.Core.GetPriceQuote(pq);
            pq.Symbol = "BTC/USD";
            OrderResult orBTC = await BBPAPI.Interface.Core.GetPriceQuote(pq);
            lblBBPShibPrice.Text = ob.Mid.ToString();
            double nShibUSD = ob.Mid * orShibPrice.Price;
            lblBBPUSD.Text = nShibUSD.ToString();
            lblShibUSDPrice.Text = orShibPrice.Price.ToString();
            // Do we need to do a TOAST?
            await ToastMatchedOrders(ob, _lastOrderBook);
            _lastOrderBook = ob;
            return true;
        }

        private async Task<Order> GetMissingOrder(List<Order> oLast, List<Order> oCur)
        {
            for (int i = 0; i < oLast.Count; i++)
            {
                bool fFound = false;
                for (int j = 0; j < oCur.Count; j++)
                {
                    if (oCur[j].GetHash() == oLast[i].GetHash())
                    {
                        fFound = true;
                        break;
                    }

                }
                if (!fFound)
                {
                    return oLast[i];
                }
            }
            return null;
        }

        private async Task<bool> ToastMatchedOrders(OrderBook oCur, OrderBook oLast)
        {
            if (oLast == null || oCur == null) return false;
            Order oMissing = await GetMissingOrder(oLast.Buys, oCur.Buys);
            Order oMissingSell = await GetMissingOrder(oLast.Sells, oCur.Sells);
            if (oMissing != null)
            {
                var toast = new Toast("Filled: " + oMissing.GetQuantity.ToString() + " " + oMissing.GetBid.ToStr() + " BBP");
                toast.Show();

            }
            if (oMissingSell != null)
            {
                var toast = new Toast("Filled: " + oMissingSell.GetQuantity.ToString() + " " + oMissingSell.GetBid.ToStr() + " SHIBA");
                toast.Show();
            }
            Application.Update(this);

            return true;
        }
        private DataGridViewCellStyle HighlightStyle;
        private void SetRowStyle(DataGridViewRow row, DataGridViewCellStyle style)
        {
            foreach (DataGridViewCell cell in row.Cells)
            {
                cell.Style = style;
            }
        }

        private async Task<bool> PopulateExchange(DataGridView dgv, List<Order> lO, string sAction)
        {

            this.BackColor = Color.DarkGray;
            List<Order> l = null;
            if (sAction == "BUY")
            {
                l = lO.OrderByDescending(a => a.BidAmount).ToList();
            }
            else
            {
                l = lO.OrderByDescending(a => a.BidAmount).ToList();
            }


            dgv.Columns.Clear();
            dgv.Rows.Clear();

            // Manually create columns
            dgv.Columns.Add("Price", "Price");
            dgv.Columns.Add("Qty", "Qty");
            dgv.Columns.Add("Total", "Total");
            dgv.Columns.Add("ID", "ID");
            dgv.Columns.Add("Age", "Age");
            dgv.Columns.Add("Flags", "Flags");
            // Optional: Set column types
            dgv.Columns["Price"].ValueType = typeof(double);
            dgv.Columns["Qty"].ValueType = typeof(double);
            dgv.Columns["Total"].ValueType = typeof(double);
            dgv.Columns["Age"].ValueType = typeof(double);
            double nRunningTotal = 0;

            // Define the highlight style.
            HighlightStyle = new DataGridViewCellStyle();
            HighlightStyle.ForeColor = Color.Black;
            HighlightStyle.BackColor = Color.Yellow;
            
            //HighlightStyle.Font = new Font(dgvValues.Font, FontStyle.Bold);

            for (int i = 0; i < l.Count;i++)
            {
                Order o = l[i];
                if (o.Quantity > 0)
                {
                    double nAmt = o.GetBid * o.GetQuantity;
                    nRunningTotal += nAmt;
                    double nElapsed = (long)BMSCommon.Common.UnixTimestamp() - o.Time.ToDouble();
                    dgv.Rows.Add(o.GetBid, o.GetQuantity, Math.Round( nRunningTotal,4), o.Ptr, nElapsed, "");
                    //SetRowStyle(dgv.Rows[dgv.Rows.Count-1], HighlightStyle);
                }
            }

            //dgv.BackColor = System.Drawing.Color.DarkGray;
            //dgv.DefaultCellStyle.BackColor = System.Drawing.Color.White;
            dgv.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            dgv.SelectionChanged += DataGridView_SelectionChanged;
            return true;
        }

        private int iHighlightedRowSell = -1;
        private int iHighlightedRowBuy = -1;


        private void DataGridView_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                DataGridView dgv = (DataGridView)sender;    
                if (dgv.SelectedRows.Count > 0)
                {
                    // Get the first selected row
                    Wisej.Web.DataGridViewRow selectedRow = dgv.SelectedRows[0];
                    object idValue = selectedRow.Cells["Id"].Value;
                    lblAction.Text = dgv.Name == "dgvSell" ? "SELL" : "BUY";
                    lblID.Text = idValue.ToString();
                    txtQuantity.Text = selectedRow.Cells["Qty"].Value.ToDouble().ToString();
                    txtPrice.Text = selectedRow.Cells["Price"].Value.ToDouble().ToString();
                }
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
        }

        private async void btnBuy_Click(object sender, EventArgs e)
        {
            btnBuy.Enabled = false;

            Order o = new Order();
            o.Action = "BUY";
            double nPrice = txtPrice.Text.ToDouble();
            o.BidAmount = new BigInteger(nPrice * 10000);
            double nQty = txtQuantity.Text.ToDouble();
            o.Quantity = new BigInteger(nQty * 10000);
            o.Time = BMSCommon.Common.UnixTimestamp();
            if (AppSession.BBP == null)
            {
                MessageBox.Show("Sorry, your exchange session has expired.  Please log off and log back in.");
                this.Close();
                return;
            }
            o.Session = AppSession.BBP;
            string sScript2 = MetaMask.Exchange_PlaceBuyTrade(BBP_ROUTER,  nQty, nPrice) + "PlaceBuyTrade();";
            this.Eval(sScript2);
            /*
            OrderResult o0 = await BBPAPI.Interface.Core.PlaceExchangeTrade(o);
            if (o0.Error.Length > 0)
            {
                MessageBox.Show(o0.Error, "Buy Error");
            }
            */
            btnBuy.Enabled = true;

            await Init("load");
        }

        private async void btnSell_Click(object sender, EventArgs e)
        {
            btnSell.Enabled = false;

            Order o = new Order();
            o.Action = "SELL";
            o.Session = AppSession.BBP;
            double nPrice = txtPrice.Text.ToDouble();
            o.BidAmount = new BigInteger(nPrice * 10000);
            double nQty = txtQuantity.Text.ToDouble();
            o.Quantity = new BigInteger(nQty * 10000);
            o.Time = BMSCommon.Common.UnixTimestamp();
            o.SessionID = AppSession.BBP.SessionID;


            string sScript2 = MetaMask.Exchange_PlaceSellTrade(BBP_ROUTER, nQty, nPrice) + "PlaceSellTrade();";
            this.Eval(sScript2);

            btnSell.Enabled = true;

            await Init("load");
        }


        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await Init("refresh");
        }

        private async void btnCancel_Click(object sender, EventArgs e)
        {
            btnCancel.Enabled = false;

            Order o = new Order();
            o.SessionID = AppSession.BBP.SessionID;
            o.Session = AppSession.BBP;
            o.Action = "CANCEL" + lblAction.Text.ToString();
            o.Ptr = (BigInteger)lblID.Text.ToDouble();
            if (o.Ptr >= 0 && (lblAction.Text == "BUY" || lblAction.Text=="SELL"))
            {
                // Non-custodial (2026-11-21): the user's MetaMask signs the cancel, the same address that placed the order.
                // (The old API CancelTrade signed with the server-derived key, which doesn't own MetaMask orders.)
                string sScript = MetaMask.Exchange_CancelTrade(BBP_ROUTER, (int)o.Ptr, lblAction.Text == "BUY");
                this.Eval(sScript);
                await Init("load");
            }
            btnCancel.Enabled = true;

        }

        private void dgvSell_Click(object sender, EventArgs e)
        {

        }

        private void Exchange_Load(object sender, EventArgs e)
        {
            if (txtAddress.Text == String.Empty)
            {
                MessageBox.Show("You must connect to the MetaMask wallet before using this feature.");
                this.Close();
                return;
            }
        }
    }
}
