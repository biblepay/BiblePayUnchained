
using BBP.ModelNew.Shared;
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
	public partial class ProposalAdd : Form
	{
		public ProposalAdd()
		{
			InitializeComponent();
			Init();
		}
        private FreshUpload _freshUpload = null;

        private void Init()
		{
            cmbCategory.Items.Clear();
            cmbCategory.Items.Add("Charity");
            cmbCategory.Items.Add("IT");
            cmbCategory.Items.Add("P2P");
            cmbCategory.Items.Add("PR");
            cmbCategory.Items.Add("XSPORK");

            txtAmount.Filter = "[0-9.-]";
            txtAmount.Watermark = "Proposal Amount";

            Application.Update(this);
        }

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

        private void MintWallet_Load(object sender, EventArgs e)
        {

        }


        private async void btnSend_Click(object sender, EventArgs e)
        {
            Proposal p = new Proposal();
            p.id = Guid.NewGuid().ToString();
            string sError = String.Empty;
            p.Name = txtName.Text;
            p.BBPAddress = txtAddress.Text;
            p.Amount = GetDouble(txtAmount.Text);
            p.Added = DateTime.Now;
            //User u0 =session. AppContext. h.GetCurrentUser();
            p.User = AppSession.User;

            p.NickName = p.User.NickName;
            p.ERC20Address = p.User.ERC20Address;

            p.ExpenseType = cmbCategory.Text;

            p.URL = txtURL.Text;
            p.Chain = 1==0 ? "test" : "main";

            if (p.ExpenseType == String.Empty)
            {
                sError = "Expense type must be chosen.";
            }

            if (p.Name.Length < 5)
                sError = "Proposal name too short.";
            if (p.NickName.IsNullOrEmpty())
                sError = "Please log in first so that your nickname can be populated on the proposal.";
            if (p.BBPAddress.Length < 24)
                sError = "Address must be valid.";
            if (p.Amount <= 0 || p.Amount > 13000000)
                sError = "Amount must be populated.";

            
            BBPNetAddress ba = new BBPNetAddress();
            ba.TestNet = false;
            ba.Address = p.BBPAddress;

            bool fValid = await BBPAPI.Interface.WebRPC.ValidateBBPAddress(ba);

            if (!fValid)
            {
                sError = "Address is not valid for this chain.";
            }

            if (GetDouble(p.Amount) > 17000000 || GetDouble(p.Amount) < 1)
            {
                sError = "Amount is too high (over superblock limit) or too low.";
            }

            //double nMyBal = GetDouble(GetAvatarBalance(h, false));
            //if (nMyBal < 2501)
             //   sError = "Balance too low.";

            if (sError != String.Empty)
            {
                MessageBox.Show(sError, "Error");
                return;
            }
            // Submit
            //p.TestNet = IsTestNet(h);
            DACResult dr = await  BBPAPI.Interface.Repository.GobjectSerialize(p);

            if (dr.Error != String.Empty)
            {
                MessageBox.Show(dr.Error);
                return;
            }
            string sNarr = "Thank you.  Your proposal will be submitted in six blocks.";
            MessageBox.Show(sNarr, "Success");
        }
        
    }
}
