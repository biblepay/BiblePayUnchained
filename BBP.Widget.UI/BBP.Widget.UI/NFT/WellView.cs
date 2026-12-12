using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class WellView : Form
    {
        public WellView()
        {

            InitializeComponent();
        }

        private GalleryItem _gi = null;

        
        public async Task DisplayGalleryItem(GalleryItem gi)
        {
            _gi = gi;
            gbNFT.Text = gi.Title;
            lblPrice.Text = "";
            lblDescription.Text = gi.Description;
            lblPrice.Visible = false;
            pbNFT.ImageSource = gi.ImageURLFromAPI();

            pbNFT.SizeMode = PictureBoxSizeMode.Zoom;
            pbNFT.BackColor = Color.DarkSlateGray;
            pbNFT.Width = gbNFT.Width - 10;

            // There are two more picture boxes.
            Well n = (Well)_gi.Tag;
            List<Pin> lPins = await BBPAPI.Interface.Repository.GetWellsPinsReport();
            List<Pin> lLocation = lPins.Where(a => a.URL.ToUpper().Contains("WELL" + n.id + "_LOCATION")).ToList();
            List<Pin> lPlaque = lPins.Where(a => a.URL.ToUpper().Contains("WELL" + n.id + "_PLAQUE")).ToList();
            if (lLocation.Count > 0)
            {
                pb2.SizeMode = PictureBoxSizeMode.Zoom;
                pb2.BackColor = Color.DarkSlateGray;
                pb2.ImageSource = FreshUpload.GetImageEncodedURL(lLocation[0].URL);
            }
            if (lPlaque.Count > 0)
            {
                pb3.SizeMode = PictureBoxSizeMode.Zoom;
                pb3.BackColor = Color.DarkSlateGray;
                pb3.ImageSource = FreshUpload.GetImageEncodedURL(lPlaque[0].URL);
            }


            panel1.Width = gbNFT.Width - 5;
            panel1.BackColor = System.Drawing.Color.LightGray;

            lblDescription.Dock = DockStyle.Top;
            lblDescription.Width = gbNFT.Width;
            lblDescription.Left = 0;
            lblDescription.BorderStyle = BorderStyle.Dotted;
            System.Drawing.Size sz = new System.Drawing.Size(lblDescription.Width, lblDescription.Height);
            lblDescription.AutoSize = false;
            lblPrice.Dock = DockStyle.Bottom;

            lblPrice.BackColor = System.Drawing.Color.DarkGray;
            lblDescription.BackColor = System.Drawing.Color.LightGray;
            this.Show();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            NFTEdit ed = new NFTEdit();
            RetiredNFT n = (RetiredNFT)_gi.Tag;
            ed.OpenForEdit(n);
            this.Close();
        }

    }
}
