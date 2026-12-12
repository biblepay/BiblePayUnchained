
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using BMSCommon.Model;
using FFMpegCore.Builders.MetaData;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;

namespace BBP.WIDGET.UI
{


    public partial class UserControlImageGallery : Wisej.Web.UserControl
    {
        

        public UserControlImageGallery()
        {
            InitializeComponent();
        }

        [Description("Sets the id of the entire analysis position")]
        public string id
        {
            get { return this._id; }
            set
            {
                if (this._id != value)
                {
                    this._id = value;
                }
            }
        }
        private string _id = String.Empty;

        private List<GalleryItem> _galleryItems = new List<GalleryItem>();
        public async Task SetGallery(List<GalleryItem> l)
        {
            _galleryItems = l;
            await RefreshData();
        }

        private void PictureBox_Click(object sender, EventArgs e)
        {
            PictureBox myPB = (PictureBox)sender;
            GalleryItem myGI = (GalleryItem)myPB.Tag;

            if ( myGI.Tag.GetType().FullName.Contains("RetiredNFT"))
            {
                NFTView nv = new NFTView();
                nv.DisplayNFT(myGI);

            }
            else if (myGI.Type == "video")
            {
                VideoView vv = new VideoView();
                vv.DisplayGalleryItem(myGI);

            }
            else
            {
                WellView wv = new WellView();
                wv.DisplayGalleryItem(myGI);
            }

        }

        private int PageNumber = 0;
        private async void Button_Next(object sender, EventArgs e)
        {
            PageNumber++;
            int iStart = PageNumber * 9;
            if (iStart > _galleryItems.Count)
            {
                PageNumber--;
            }


            await    RefreshData();

        }

        private async void Button_Prev(object sender, EventArgs e)
        {
            PageNumber--;
            if (PageNumber < 0) PageNumber = 0;
            await RefreshData();
        }

                public async Task RefreshData()
        {
            this.Controls.Clear();
            int X_WIDTH = 205;
            int Y_HEIGHT = 225;
            int X_COUNT = 3;
            int Y_COUNT = 3;
            id = Guid.NewGuid().ToString();
            int X = 0;
            int Y = 0;
            int XPAD = 0;
            int YPAD = 0;
            int iTotalItems = X_COUNT * Y_COUNT;
            int iStart = PageNumber * iTotalItems;
            if (iStart > _galleryItems.Count)
            {
                iStart = _galleryItems.Count;
            }
            int iTotalUsed = 0;
            for (int i = iStart; i < _galleryItems.Count; i++)
            {
                GalleryItem gi = _galleryItems[i];
                GroupBox gb = new GroupBox();
                gb.Text = gi.Title;
                gb.Width = X_WIDTH;
                gb.Height = Y_HEIGHT;
                gb.Left = (X * X_WIDTH) + 100 + XPAD;
                gb.Top = (Y * Y_HEIGHT) + 25 + YPAD;
                PictureBox pb1 = new PictureBox();
                pb1.Left = 5;
                pb1.Top = 20;
                pb1.Width = gb.Width - 10;
                pb1.Height = gb.Height - 100;
                pb1.ImageSource = gi.ImageURLFromAPI();
                
                pb1.SizeMode = PictureBoxSizeMode.StretchImage;
                pb1.BackColor = Color.Transparent;
                
                pb1.Cursor = Cursors.Hand;
                pb1.Click += PictureBox_Click;
                pb1.Tag = gi;
                
                Label tb = new Label();
                tb.AutoSize = false;
                tb.BackColor = Color.LightGray;
                tb.BorderStyle = BorderStyle.Dotted;
                tb.Dock = DockStyle.Bottom;
                tb.Width = gb.Width - 10;
                tb.Left = gb.Left + 10;
                tb.Top = pb1.Height + 10;
                tb.Text = gi.Description;
                tb.Height = gb.Height - pb1.Height - 15;

                Label tbPrice = new Label();
                tbPrice.AutoSize = false;
                tbPrice.BackColor = Color.DarkGray;
                tbPrice.Dock = DockStyle.Bottom;
                tbPrice.Width = gb.Width / 3;
                tbPrice.Left = (int)(gb.Left * .66);
                tbPrice.Top = gb.Height - 15;
                if (gi.Tag.GetType().FullName.Contains("NFT"))
                {
                    tbPrice.Text = gi.BuyItNowAmount.ToStr() + " BBP";
                }
                if (gi.Type=="video")
                {
                    tbPrice.Text = gi.footer;
                }


                gb.Controls.Add(tb);
                gb.Controls.Add(tbPrice);
                gb.Controls.Add(pb1);
                this.Controls.Add(gb);
                X++;
                iTotalUsed++;
                if (iTotalUsed >= iTotalItems)
                {
                    break;
                }
                XPAD += 15;
                if (X >= X_COUNT)
                {
                    X = 0;
                    XPAD = 0;
                    Y++;
                    YPAD += 15;
                }
            }
            Button btnPrev = new Button();
            btnPrev.Left = this.Width - 260;
            btnPrev.Top = this.Height - 40;
            btnPrev.Text = "Previous";
            btnPrev.Click += Button_Prev;

            this.Controls.Add(btnPrev);

            Button btnNext = new Button();
            btnNext.Left = this.Width - 150;
            btnNext.Top = this.Height - 40;
            btnNext.Text = "Next";
            btnNext.Click += Button_Next;
            this.Controls.Add(btnNext);

            Application.Update(this);

        }


    }
    

}
