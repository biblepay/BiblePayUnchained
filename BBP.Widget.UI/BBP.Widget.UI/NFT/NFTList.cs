
using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using BMSCommon.Model;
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
	public partial class NFTList : Form
	{
		public NFTList()
		{
			InitializeComponent();
		}
        private ERC20Balance _erc20balance = new ERC20Balance(1);   // the MetaMask address (NFTs are owned there now)

        private List<GalleryItem> MapNFTToGI(List<RetiredNFT> l)
        {
            List<GalleryItem> gis = new List<GalleryItem>();
            for (int i = 0; i < l.Count; i++)
            {
                RetiredNFT n = l[i];
                GalleryItem gi = new GalleryItem();
                gi.Title = n.Name;
                gi.Description = n.Description;
                gi.ImageURL = n.AssetURL;
                gi.BuyItNowAmount = n.BuyItNowAmount;
                gi.AnchorURL = "?";
                gi.Tag = n;
                gis.Add(gi);
            }
            return gis;
        }


        private string _type = string.Empty;
        public async Task Init(string sType)
        {
            if (sType == "REFRESH")
            {
                sType = _type;
            }
            _type = sType;
            _erc20balance = new ERC20Balance(1);
            Searcher s = new Searcher();
            List<RetiredNFT> l = await BBPAPI.Interface.NFTLogic.GetAllNFTs(s);
            if (sType == "MY")
            {
                // My NFTs: everything I own, for sale or not.
                string sMe = _erc20balance.ERC20Address ?? String.Empty;
                l = l.Where(a => sMe.Length > 0 && String.Equals(a.OwnerERC20Address, sMe, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            else
            {
                // The marketplace gallery (2026-11-21): only NFTs that are for sale (Marketable) with a price > 0.
                l = l.Where(a => a.Marketable == 1 && a.BuyItNowAmount > 0 && a.Deleted == 0).ToList();
            }
            List<GalleryItem> gis = MapNFTToGI(l);
            await this.userControlImageGallery1.SetGallery(gis);
            MyGlobals.activeNFTList = this;
            Application.Update(this);
        }


		private async void btnRefresh_Click(object sender, EventArgs e)
		{
			await Init(_type);
		}


        private void btnSend_Click(object sender, EventArgs e)
        {
			MessageBox.Show("123");

        }


    }
}
