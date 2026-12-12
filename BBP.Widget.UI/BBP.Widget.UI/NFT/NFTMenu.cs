using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class NFTMenu : Form
    {
        public NFTMenu()
        {
            InitializeComponent();
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.None;

            MyGlobals.activeMetaMask = this.ucMetaMask;

        }


        private void btnBEP20Wallet2_Click(object sender, EventArgs e)
        {
            ERCUserWallet e1 = new ERCUserWallet();
            Functions.LogIt("2001.02");

            e1.Show();
        }

        private void btnNativeBBPWallet2_Click(object sender, EventArgs e)
        {
            NativeBBPWallet u1 = new NativeBBPWallet();
            u1.Show();
        }

        private void btnExchange2_Click(object sender, EventArgs e)
        {
            Exchange e0 = new Exchange();
            e0.Show();
        }

        private void btnMintCoins2_Click(object sender, EventArgs e)
        {
            MintWallet mw = new MintWallet();
            mw.Show();
        }

        private void btnBEP20NativeBridge2_Click(object sender, EventArgs e)
        {
            BBPBridge b = new BBPBridge();
            b.Show();
        }

        private void btnPortfolioBuilder2_Click(object sender, EventArgs e)
        {
            PortfolioBuilder pb = new PortfolioBuilder();
            pb.Show();
        }

        private void btnAddNFT_Click(object sender, EventArgs e)
        {
            NFTAdd n = new NFTAdd();
            try
            {
                n.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("You must connect to metamask first.");
            }
        }

        private async void btnListNFTs_Click(object sender, EventArgs e)
        {
            NFTList l = new NFTList();
            l.Show();
            await l.Init("ALL");

        }

        private async void btnMyNFTs_Click(object sender, EventArgs e)
        {
            NFTList l = new NFTList();
            l.Show();
            await l.Init("MY");
        }
    }
}
