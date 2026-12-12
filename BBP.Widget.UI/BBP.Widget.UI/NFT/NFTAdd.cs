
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
	public partial class NFTAdd : Form
	{
		public NFTAdd()
		{
			InitializeComponent();
			Init();
		}
        private ERC20Balance _erc20balance = new ERC20Balance(1);   // the MetaMask address (new NFTs are minted there)
        private FreshUpload _freshUpload = null;

        private void Init()
		{
			_erc20balance = new ERC20Balance(1);
            cmbCategory.Items.Add("General");
            cmbCategory.Items.Add("Orphan");
            cmbCategory.SelectedIndex = 0;
            if (_erc20balance.ERC20Address == String.Empty)
            {
                MessageBox.Show("You must connect to metamask first.");
                this.Enabled = false;
                this.Close();
                return;
            }
            Application.Update(this);
        }

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}

        private void MintWallet_Load(object sender, EventArgs e)
        {

        }

        private async Task<int> GetMaxPrimaryKey()
        {
            Searcher s = new Searcher();
            List<RetiredNFT> l = await BBPAPI.Interface.NFTLogic.GetAllNFTs(s);
            // The list only holds NFT v2 tokens (1001 and up); never hand out 1000 or below, which the list would hide.
            if (l.Count==0)
            {
                return 1001;
            }
            int nHiToken = l.Max(p => p.TokenID.ToInt32());
            nHiToken++;
            return Math.Max(nHiToken, 1001);
        }

        public string _msMode = String.Empty;
        private async void btnSend_Click(object sender, EventArgs e)
        {

            RetiredNFT r = new RetiredNFT();

            r.Action = "create";
            r.updated = DateTime.Now;
            r.AssetURL = _freshUpload.StorjDestinationFull;

            r.Description = txtDescription.Text;
            r.Name = txtName.Text;
            r.BuyItNowAmount = txtBuyItNowAmount.Text.ToDouble();
            r.OwnerERC20Address = AppSession.BBP.ERC20Address;
            r.Category = cmbCategory.Text;
            // Non-custodial (2026-11-21): the NFT is minted to this MetaMask address. The login signature proves to the
            // API that this session owns the address (anti-spam balance check); the API never stores it.
            r.ERC20Signature = AppSession.BBP.ERC20Signature;
            if (String.IsNullOrEmpty(r.OwnerERC20Address))
            {
                MessageBox.Show("Sorry, you must connect to metamask first.", "Error");
                this.Close();
                return;
            }
            MessagePage mp = new MessagePage();

            // create the primary key here.
            r.TokenID = (await GetMaxPrimaryKey()).ToString();

            string sError = string.Empty;

            if (String.IsNullOrEmpty(r.Category))
                sError += "NFT Type must be chosen. ";

            
            if (_msMode == "edit" && r.OwnerERC20Address != AppSession.BBP.ERC20Address)
                sError += "Sorry, you must own the NFT in order to edit it.";

            
                //	DateTime ED = DateTime.Now.AddDays(n.AssetMonths * 30);
                /*
                n.Description += "\r\nView this <a href='" + n.AssetBIO + "'>orphan biography here.</a>";
                n.Description += "\r\nSponsor this child for " + n.AssetMonths.ToString() + " month(s), and help change this childs life.";
                n.Description += "\r\nIf you have any questions about this child or our accountability records, please e-mail rob@biblepay.org.";
                n.Description += "\r\nSponsorship End Date: " + ED.ToShortDateString();
                n.Description += "_______________________________________________________________________________________________________\r\n";
                n.Description += "Tags: Orphan Sponsorship";
                */
            

            if (r.Category.ToLower() != "general" && r.Category.ToLower() != "christian" && r.Category.ToLower() != "orphan")
                sError += "Invalid NFT type.";

            if (r.Name.Length < 3)
                sError += "NFT Name must be populated. ";

            if (r.Description.Length < 3)
                sError += "NFT Description must be populated. ";

            if (r.AssetURL.Length < 10)
                sError += "You must enter an asset URL. ";

            /*
            if (n.ReserveAmount > 0 && n.BuyItNowAmount > 0)
            {
                if (n.BuyItNowAmount < n.ReserveAmount)
                    sError += "The Buy It Now Amount must be greater than the reserve amount when both are used.";
            }
            */

            if (r.Name.Length > 128)
                sError += "NFT Name must be < 128 chars.";

            if (r.Description.Length > 2048)
                sError += "NFT Description must be < 2048 chars.";
            if (r.AssetURL.Length > 512)
                sError += "URL Length must be < 512.";

            // Anti-spam: the wallet must hold more than 10 BBP (BEP-20). Nothing is charged. The API checks this too
            // (NFTController.MinBBPToMintNFT); this early check just gives a clear message before the request.
            const double nMinBBP = 10;
            await _erc20balance.Init(1);   // fresh balance, in case they topped up after opening the form
            double dBBPBalance = _erc20balance.GetBal("BBP");
            if (dBBPBalance <= nMinBBP)
                sError += "Sorry, you need more than " + nMinBBP + " BBP in your MetaMask wallet to create an NFT (you have "
                    + Math.Round(dBBPBalance, 2) + "). ";

            if (sError.Length  > 1)
            {
                mp.DisplayMessagePage("Error Adding New NFT", sError);
                return;
            }

            OrderResult or = await BBPAPI.Interface.NFTLogic.MintNFT(r);

            
            mp.Show();
            if (or.Error.Length > 1)
            {
                mp.DisplayMessagePage("Error Adding New NFT", or.Error);
            }
            else
            {
                mp.DisplayMessagePage("Success - Adding New NFT", or.TXID);
            }

            this.Close();
        }

        

        private async void upload1_Uploaded(object sender, UploadedEventArgs e)
        {

            for (int i = 0; i < e.Files.Count; i++)
            {
                var file = e.Files[i];
                // Get the uploaded file's stream
                FreshUpload fresh = new FreshUpload(file);
                await fresh.Upload2();
                pictureBox1.ImageSource = "UploadedFiles/" + fresh.Info.Name;
                _freshUpload = fresh;
            }

            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Update();
            Application.Update(this);
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
