using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class VideoView : Form
    {
        public VideoView()
        {
            InitializeComponent();

            this.WindowStateChanged += MainForm_WindowStateChanged;
        }

        private GalleryItem _gi = null;
        private void MainForm_WindowStateChanged(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Maximized)
            {
                // Get the current screen width
                int screenWidth = Application.Browser.Size.Width;
                this.Width = Screen.WorkingArea.Width;
                this.Height = Screen.WorkingArea.Height;
                
                iFramePanel1.Width = this.Width - 10;
                iFramePanel1.Height = this.Height - 10;

                AlertBox.Show($"Form maximized. Screen width: {screenWidth}px",                    MessageBoxIcon.Information);
            }
        }

        public async Task DisplayGalleryItem(GalleryItem gi)
        {
            _gi = gi;
            this.Text = gi.Title;
            iFramePanel1.Top = 20;

            iFramePanel1.Url = gi.embed_url;
            if (gi.provider=="youtube")
            {
                //iFramePanel1.Url = "https://www.youtube.com/embed/" + gi.embed;

            }
            iFramePanel1.Allow = "fullscreen; geolocation; microphone; camera";
            this.Show();
            await RefreshComments();
        }

        public async Task RefreshComments()
        {
            List<ThreadedReply> th = await TicketView.MapHistoryToThreadedReply(_gi.embed);
            Topic t = new Topic();
            t.id = _gi.embed;
            t.Replies = th;
            userControlThreadedReply1.DisplayContent(t, userControlThreadedReply1.Width,
                userControlThreadedReply1.Height);


            //string sRender = Render(chatSettings);
            //htmlPanel1.Html = sRender;
            //Application.Update(this);


            Application.Update(this);
        }
        private void btnComment_Click(object sender, EventArgs e)
        {
            CommentAdd c = new CommentAdd();
            //c.Show();
            c.DisplayCommentAdd(_gi.embed, _gi.Title, this);

        }
    }
}
