using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Internal;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using Wisej.Web;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	// Native BBP wallet (2026-11-22): the user's per-account wallet, held by the foundation server for the future BBP
	// storefront and fees. It belongs to the signed-in account (not to MetaMask). The activity grid lists wallet sends
	// and bridge transfers so users can follow their funds.
	public partial class NativeBBPWallet : Form
	{
		public NativeBBPWallet()
		{
			InitializeComponent();
			Init();
		}

		private async void Init()
		{
			Order o = new Order();
			o.Session = AppSession.BBP;
			OrderResult or = await BBPAPI.Interface.Core.QueryNativeBBPBalance(o);
			txtBBPAddress.Text = or.Address ?? String.Empty;
			txtBalance.Text = or.Balance.ToString();
			if (!String.IsNullOrEmpty(or.Error))
			{
				MessageBox.Show(or.Error, "Native BBP Wallet");
			}
			await LoadActivity(o);
			Application.Update(this);
		}

		private async System.Threading.Tasks.Task LoadActivity(Order o)
		{
			List<BBPAPI.Interface.Core.WalletActivityRow> l = await BBPAPI.Interface.Core.GetWalletActivity(o);
			dgvActivity.Columns.Clear();
			dgvActivity.Rows.Clear();
			dgvActivity.Columns.Add("Date", "Date");
			dgvActivity.Columns.Add("Type", "Type");
			dgvActivity.Columns.Add("Amount", "Amount");
			dgvActivity.Columns.Add("Status", "Status");
			dgvActivity.Columns.Add("TXID", "TXID");
			dgvActivity.Columns["Date"].Width = 150;
			dgvActivity.Columns["Type"].Width = 220;
			dgvActivity.Columns["Amount"].Width = 100;
			dgvActivity.Columns["Status"].Width = 80;
			dgvActivity.Columns["TXID"].Width = 400;
			foreach (var r in l)
			{
				dgvActivity.Rows.Add(r.Date.ToString("yyyy-MM-dd HH:mm"), r.Type, r.Amount.ToString("0.########"), r.Status, r.TXID);
			}
		}

		private async void btnSend_Click(object sender, EventArgs e)
		{
			double nAmount = GetDouble(txtAmount.Text);
			string sTo = (txtSendToAddress.Text ?? String.Empty).Trim();
			if (nAmount <= 0 || String.IsNullOrEmpty(sTo))
			{
				MessageBox.Show("Please enter a BBP address and an amount greater than zero.", "Send BBP");
				return;
			}
			btnSend.Enabled = false;
			SendMoneyRequestNative smr = new SendMoneyRequestNative();
			smr.Session = AppSession.BBP;
			smr.nAmount = nAmount;
			smr.sToAddress = sTo;
			smr.sOptPayload = String.Empty;
			smr.TestNet = false;
			BMSCommon.Model.DACResult r0 = await BBPAPI.Interface.WebRPC.SendMoney(smr);
			btnSend.Enabled = true;
			string sResult;
			if (String.IsNullOrEmpty(r0.Error) && !String.IsNullOrEmpty(r0.TXID))
			{
				sResult = "Sent " + nAmount.ToString() + " to " + HtmlSafe.Enc(sTo)
					+ " on TXID <label style='font-size:10px;'>" + HtmlSafe.Enc(r0.TXID) + "</label>.";
			}
			else
			{
				sResult = "Failed.  [" + HtmlSafe.Enc(r0.Error ?? String.Empty) + "]";
			}
			Init();
			MessageBox.Show(sResult, "Send BBP");
		}

		// One-time move from the old MetaMask-signature wallet (keep for about 6 months, until ~2027-05-22).
		private async void btnMoveLegacy_Click(object sender, EventArgs e)
		{
			if (MessageBox.Show("Move all BBP from your old wallet (the one derived from your MetaMask signature) into this wallet?",
				"Move Legacy Wallet Funds", MessageBoxButtons.YesNo) != DialogResult.Yes)
			{
				return;
			}
			btnMoveLegacy.Enabled = false;
			Order o = new Order();
			o.Session = AppSession.BBP;
			OrderResult or = await BBPAPI.Interface.Core.MoveLegacyNativeFunds(o);
			btnMoveLegacy.Enabled = true;
			string sResult = String.IsNullOrEmpty(or.Error)
				? "Moved. TXID <label style='font-size:10px;'>" + HtmlSafe.Enc(or.TXID) + "</label>"
				: HtmlSafe.Enc(or.Error);
			Init();
			MessageBox.Show(sResult, "Move Legacy Wallet Funds");
		}

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

        private void NativeBBPWallet_Load(object sender, EventArgs e)
        {
        }
    }
}
