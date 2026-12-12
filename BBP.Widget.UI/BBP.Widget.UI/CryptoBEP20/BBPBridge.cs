using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Models;
using BMSCommon.Model;
using System;
using Wisej.Web;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class BBPBridge : Form
	{
		public BBPBridge()
		{
			InitializeComponent();
			Init();
		}


		// The user's MetaMask address (2026-11-21): BEP-20 deposits come from it, and native->BEP-20 payouts go to it.
		private ERC20Balance _erc20balance = null;
		private async void Init()
		{
            // NATIVE STEP (2026-11-22): the user's own bridge deposit address (no server-held user wallet). This call also
            // settles any locked deposit right now, so it runs BEFORE the balance is read and Refresh shows the payout.
            Order o = new Order();
            o.Session = AppSession.BBP;
            OrderResult or = await BBPAPI.Interface.Core.GetBridgeDepositStatus(o);
            txtNativeBBPAddress.Text = or.Address ?? String.Empty;

            // BEP-20 STEP
            _erc20balance = new ERC20Balance(1);
			txtBEP20BBPAddress.Text = _erc20balance.ERC20Address;
            lblBEP20BBPBalance.Text = _erc20balance.GetBal("BBP").ToString();

            if (txtBEP20BBPAddress.Text == String.Empty)
            {
                MessageBox.Show("You must connect to MetaMask first.");
                this.Close();
                return;
            }
            Application.Update(this);
		}

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

        private void ERCUserWallet_Load(object sender, EventArgs e)
        {
        }


        // Non-custodial (2026-11-21): MetaMask deposits the BEP-20 BBP to the bridge and signs the claim; the API verifies the
        // deposit on-chain and pays native BBP (MainMenu.BridgeClaimBEP20 shows the result). No server-derived key is used.
        // (2026-11-22) The payout goes to a native address the user enters (their own wallet or an exchange deposit address).
        private async void btnSendBEP20_Click(object sender, EventArgs e)
        {
            double nAmount = GetDouble(txtAmount.Text);
            string sPayout = (txtPayoutAddress.Text ?? String.Empty).Trim();
            if (nAmount <= 0)
            {
                MessageBox.Show("Please enter an amount greater than zero.", "Bridge");
                return;
            }
            if (String.IsNullOrEmpty(sPayout))
            {
                MessageBox.Show("Please enter the native BBP address to pay out to.", "Bridge");
                return;
            }
            BBPNetAddress ba = new BBPNetAddress();
            ba.TestNet = false;
            ba.Address = sPayout;
            bool fValid = await BBPAPI.Interface.WebRPC.ValidateBBPAddress(ba);
            if (!fValid)
            {
                MessageBox.Show("That is not a valid native BBP address.", "Bridge");
                return;
            }
            string sScript = Resources.MetaMask.Bridge_BEP20ToNative("0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B",   // BBP token V2
                "0xaFe8C2709541E72F245e0DA0035f52DE5bdF3ee5",                                                         // foundation BEP-20 (bridge)
                sPayout, nAmount);
            this.Eval(sScript);
        }

        // Native -> BEP-20 (2026-11-22): the user sends native BBP to their deposit address from any wallet; the API's
        // background job pays BEP-20 BBP to their MetaMask once the deposit is locked. This button just checks right now.
        private async void btnSendNative_Click(object sender, EventArgs e)
        {
            btnSendNative.Enabled = false;
            Order o = new Order();
            o.Session = AppSession.BBP;
            OrderResult or = await BBPAPI.Interface.Core.GetBridgeDepositStatus(o);
            btnSendNative.Enabled = true;
            string sResult;
            if (!String.IsNullOrEmpty(or.Error))
            {
                sResult = HtmlSafe.Enc(or.Error);
            }
            else if (String.IsNullOrEmpty(or.TXID))
            {
                sResult = "No deposits waiting. Send native BBP to your deposit address<br><label style='font-size:11px;'>"
                    + HtmlSafe.Enc(or.Address) + "</label><br>and it will arrive in your MetaMask as BEP-20 BBP.";
            }
            else
            {
                sResult = "<label style='font-size:11px;'>" + HtmlSafe.Enc(or.TXID).Replace("\n", "<br>") + "</label>";
            }
            Init();
            MessageBox.Show(sResult, "Bridge Deposits");
        }
    }
}
