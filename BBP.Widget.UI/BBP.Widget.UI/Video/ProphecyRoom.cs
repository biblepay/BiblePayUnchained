using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using Models;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using static BBP.WIDGET.UI.MoreExtensions;


namespace BBP.WIDGET.UI
{
    public partial class ProphecyRoom : Form
    {
        public ProphecyRoom()
        {
            InitializeComponent();
        }


        private string _videoKey = "";
        private string _room = "";
        public void DisplayVideos(string sRoomTitle, string sRoom, string sVideoKey)
        {
            this.Text = sRoomTitle;
            _videoKey = sVideoKey;
            _room = sRoom;
            Init();
        }
        public async void Init()
        {
            userControlImageGallery1.Width = this.Width - 10;
            userControlImageGallery1.Height = this.Height - 10;

            this.Left = 260;
            this.Top = 0;
            this.Height = 935;

            Searcher s = new Searcher();
            s.id = _room;
            s.id2 = _videoKey;
            List<RumbleVideo> l = await BBPAPI.Interface.Repository.GetRumbleVideos(s);
            List<GalleryItem> lgi = new List<GalleryItem>();
            foreach (RumbleVideo v in l)
            {
                GalleryItem gi = new GalleryItem();
                gi.Title = v.title;
                gi.AnchorURL = v.html;
                gi.embed = v.embed;
                gi.embed_url = v.embed_URL;
                gi.ImageURL = v.thumbnail_url;
                gi.Description = v.publishedAt.ToShortDateString() + " - " + v.title;
                gi.Type = "video";
                gi.footer = v.duration;
                gi.provider = v.provider;
                lgi.Add(gi);
            }
            await userControlImageGallery1.SetGallery(lgi);
            this.Show();
            Application.Update(this);
        }

    }
}
