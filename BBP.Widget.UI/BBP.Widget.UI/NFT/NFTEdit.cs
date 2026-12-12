
using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using BMSCommon.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class NFTEdit : Form
	{
		public NFTEdit()
		{
			InitializeComponent();
			Init();
		}
        private ERC20Balance _erc20balance = new ERC20Balance(1);   // the MetaMask address
        private FreshUpload _freshUpload = null;
		private RetiredNFT _nft = null;
        private void Init()
		{
			_erc20balance = new ERC20Balance(1);

            Application.Update(this);
        }

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

		

		public void OpenForEdit(RetiredNFT n)
		{
			txtName.Text = n.Name;
			txtDescription.Text = n.Description;

			txtBuyItNowAmount.Text = n.BuyItNowAmount.ToStr();
			chkDeleted.Checked = n.Deleted.IntToBoolean();
			chkMarketable.Checked = n.Marketable.IntToBoolean();
			_nft = n;
			this.Show();
		}

        public string _msMode = String.Empty;

        
        // Non-custodial (2026-11-21): the owner's MetaMask sends the changes to the NFT contract (v2 lets the current owner
        // do this; the contract checks ownership). The script then syncs the NFT table from the chain and refreshes the list.
        private void btnSend_Click(object sender, EventArgs e)
        {
			if (String.IsNullOrEmpty(AppSession.BBP.ERC20Address))
			{
				MessageBox.Show("You must log in with metamask first.");
				return;
			}
			double nPrice = txtBuyItNowAmount.Text.ToDouble();
			if (nPrice < 0)
			{
				MessageBox.Show("The Buy It Now amount can't be negative.");
				return;
			}
			string sScript = Resources.MetaMask.NFT_Edit("0x72fd61f96bAa377681AF5bF1557D96E02a3B638c",   // NFT V2
				_nft.TokenID, nPrice, chkMarketable.Checked, chkDeleted.Checked);
			Application.Eval(sScript);   // page-level, so the script keeps running after this form closes
            this.Close();
        }
    }
}
