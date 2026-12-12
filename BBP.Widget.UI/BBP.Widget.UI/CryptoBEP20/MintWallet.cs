using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class MintWallet : Form
	{
		public MintWallet()
		{
			InitializeComponent();
			Init();
		}
        // Balances of the user's MetaMask address (1), which is where minting now happens (non-custodial, 2026-11-21).
        private ERC20Balance _erc20balance = new ERC20Balance(1);

        private void Init()
		{
			_erc20balance = new ERC20Balance(1);
            txtBBPBalance.Text = _erc20balance.GetBal("BBP").ToStr();
            txtShibaBalance.Text = _erc20balance.GetBal("SHIBA").ToStr();
            txtBBPAddress.Text = _erc20balance.ERC20Address;
		
            Application.Update(this);
        }

        // Non-custodial mint (2026-11-21): MetaMask approves SHIBA (if needed), deposits it and mints BBP from the user's
        // own address; MetaMask shows each step for confirmation and reports the result. The API's MintCoins (which used
        // the server-derived key) is no longer called.
        private void btnSend_Click(object sender, EventArgs e)
		{
            double nAmount = GetDouble(txtAmount.Text);
            if (nAmount <= 0)
            {
                MessageBox.Show("Please enter an amount greater than zero.", "Mint");
                return;
            }
            string sScript = MetaMask.Mint_WithMetaMask("0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B",   // BBP token V2
                "0x2859e4544C4bB03966803b044A93563Bd2D0DD4D", nAmount);                                  // SHIBA
            this.Eval(sScript);
		}

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

        private void MintWallet_Load(object sender, EventArgs e)
        {
            if (txtBBPAddress.Text == String.Empty)
            {
                MessageBox.Show("You must connect to the MetaMask wallet before using this feature.");
                //this.Hide();
                this.Close();
                return;
            }
        }
    }
}
