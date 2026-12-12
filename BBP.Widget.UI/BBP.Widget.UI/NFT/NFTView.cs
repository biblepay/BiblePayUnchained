using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Drawing;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class NFTView : Form
    {
        public NFTView()
        {
            _erc20balance = new ERC20Balance(1);   // the MetaMask address (NFTs are owned there now)

            InitializeComponent();
            // if they Own the nft, make the edit button visible.
            btnEdit.Visible = false;
            btnEdit.Enabled = false;
        }

        private GalleryItem _gi = null;



        private ERC20Balance _erc20balance = new ERC20Balance(1);
        
        
        public void DisplayNFT(GalleryItem gi)
        {
            _gi = gi;
            gbNFT.Text = gi.Title;

            lblPrice.Text = gi.BuyItNowAmount.ToString() + " BBP";
            lblDescription.Text = gi.Description;
            pbNFT.ImageSource = gi.ImageURLFromAPI();

            pbNFT.SizeMode = PictureBoxSizeMode.Zoom;
            pbNFT.BackColor = Color.DarkSlateGray;

            pbNFT.Width = gbNFT.Width - 10;

            panel1.Width = gbNFT.Width - 5;
            panel1.BackColor = System.Drawing.Color.LightGray;

            lblDescription.Dock = DockStyle.Top;
            lblDescription.Width = gbNFT.Width;
            lblDescription.Left = 0;
            lblDescription.BorderStyle = BorderStyle.Dotted;
            System.Drawing.Size sz = new System.Drawing.Size(lblDescription.Width, lblDescription.Height);
            lblDescription.AutoSize = false;
            btnBuyItNow.Left = 10;
            lblPrice.Dock = DockStyle.Bottom;

            lblPrice.BackColor = System.Drawing.Color.DarkGray;
            lblDescription.BackColor = System.Drawing.Color.LightGray;
            RetiredNFT n = (RetiredNFT)_gi.Tag;
            // Owned by the connected MetaMask address (addresses compared case-insensitively).
            string sMe = AppSession.BBP.ERC20Address ?? String.Empty;
            bool fOwned = sMe.Length > 0 && String.Equals(n.OwnerERC20Address, sMe, StringComparison.OrdinalIgnoreCase);

            btnEdit.Visible = fOwned;
            btnEdit.Enabled = fOwned;
            this.Show();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            NFTEdit ed = new NFTEdit();
            RetiredNFT n = (RetiredNFT)_gi.Tag;
            ed.OpenForEdit(n);
            this.Close();
        }

        // Non-custodial (2026-11-21): MetaMask pays the on-chain Buy It Now price from the user's own wallet and the NFT
        // moves to their MetaMask address. The script then asks the API to sync the NFT table from the chain.
        private void btnBuyItNow_Click(object sender, EventArgs e)
        {
            if (String.IsNullOrEmpty(AppSession.BBP.ERC20Address))
            {
                MessageBox.Show("You must log in with metamask first.");
                return;
            }
            if (_gi.Tag==null)
            {
                MessageBox.Show("No NFT.");
                return;
            }
            RetiredNFT n = (RetiredNFT)_gi.Tag;
            string sScript = MetaMask.NFT_BuyItNow("0x72fd61f96bAa377681AF5bF1557D96E02a3B638c",   // NFT V2
                "0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B", n.TokenID);                         // BBP token V2
            this.Eval(sScript);
        }
    }
}
