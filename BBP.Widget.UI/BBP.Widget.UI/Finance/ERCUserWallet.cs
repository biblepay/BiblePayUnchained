using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Models;
using BMSCommon.Model;
using System;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class ERCUserWallet : Form
	{
		public ERCUserWallet()
		{
			InitializeComponent();
			Init();
		}
		public string GetSymbolFromDropDown(string sValue)
		{
			if (sValue.Contains("Shiba Inu"))
			{
				return "SHIBA";
			}
			else if (sValue.Contains("BiblePay"))
			{
				return "BBP";
			}
			else if (sValue.Contains("Binance"))
			{
				return "BSC";
			}
			return "";
		}

		// The user's MetaMask address (2026-11-22): balances and sends are from MetaMask, not the server-derived wallet.
		private ERC20Balance _erc20balance = null;
		private void Init()
		{
			_erc20balance = new ERC20Balance(1);

			if (cmbAsset.Items.Count == 0)
			{
				cmbAsset.Items.Add("(BSC) Shiba Inu");
				cmbAsset.Items.Add("(BSC) BiblePay");
				cmbAsset.Items.Add("(BSC) Binance BSC");
				cmbAsset.SelectedIndex = 0;
			}
			
			txtBBPAddress.Text = _erc20balance.ERC20Address;
            BearerToken b0 = new BearerToken();
			b0.SessionID = AppSession.BBP.SessionID;
            txtBalance.Text = _erc20balance.GetBal(GetSymbolFromDropDown(cmbAsset.Text)).ToString();
			
            Application.Update(this);
		}

		// Non-custodial (2026-11-22): MetaMask signs the send; the server key is not used.
		private void btnSend_Click(object sender, EventArgs e)
		{
			double nAmount = GetDouble(txtAmount.Text);
			string sTo = (txtSendToAddress.Text ?? String.Empty).Trim();
			string sSymbol = GetSymbolFromDropDown(cmbAsset.Text);
			if (nAmount <= 0)
			{
				MessageBox.Show("Please enter an amount greater than zero.", "Send Asset");
				return;
			}
			if (!System.Text.RegularExpressions.Regex.IsMatch(sTo, "^0x[0-9a-fA-F]{40}$"))
			{
				MessageBox.Show("Please enter a valid BEP-20 address (0x followed by 40 hex characters).", "Send Asset");
				return;
			}
			string sContract = sSymbol == "SHIBA" ? "0x2859e4544C4bB03966803b044A93563Bd2D0DD4D"     // SHIBA (BSC)
				: sSymbol == "BBP" ? "0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B"                      // BBP token V2
				: String.Empty;                                                                         // BNB
			this.Eval(Resources.MetaMask.Wallet_SendBEP20(sSymbol, sContract, sTo, nAmount));
		}

		// One-time move of everything in the old server-derived BSC wallet to this MetaMask address. The API only sends to
		// the address that signed the MetaMask login, so this cannot be pointed anywhere else.
		private async void btnMoveFunds_Click(object sender, EventArgs e)
		{
			if (MessageBox.Show("Move all SHIBA, BBP and BNB from your old BiblePay-managed wallet to your MetaMask address "
				+ _erc20balance?.ERC20Address + "?", "Move Old Wallet Funds", MessageBoxButtons.YesNo) != DialogResult.Yes)
			{
				return;
			}
			btnMoveFunds.Enabled = false;
			Order o = new Order();
			o.Session = AppSession.BBP;
			OrderResult or = await BBPAPI.Interface.Core.MoveDerivedFundsToMetaMask(o);
			btnMoveFunds.Enabled = true;
			string sResult;
			if (!String.IsNullOrEmpty(or.TXID))
			{
				sResult = "Moved from " + or.Address + ": <label style='font-size:10px;'>" + HtmlSafe.Enc(or.TXID) + "</label>";
				if (!String.IsNullOrEmpty(or.Error))
				{
					sResult += "<br>Not moved: " + HtmlSafe.Enc(or.Error);
				}
			}
			else
			{
				sResult = "Nothing was moved. " + HtmlSafe.Enc(or.Error ?? String.Empty);
			}
			Init();
			MessageBox.Show(sResult, "Move Old Wallet Funds");
		}

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

		private void txtAmount_TextChanged(object sender, EventArgs e)
		{
			// (Used to reload all balances on every keystroke.)
		}

        private void button2_Click(object sender, EventArgs e)
        {
			Exchange a = new Exchange();
            a.Show();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void txtSendToAddress_TextChanged(object sender, EventArgs e)
        {

        }

        private void cmbAsset_SelectedIndexChanged(object sender, EventArgs e)
        {
			Init();
        }

        private void ERCUserWallet_Load(object sender, EventArgs e)
        {
            if (txtBBPAddress.Text == String.Empty)
            {
                MessageBox.Show("You must connect to MetaMask first.");
                this.Close();
                return;
            }
        }
    }
}
