using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using System.Reflection.Emit;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class IFrameViewPage : Form
    {
        public IFrameViewPage()
        {
            InitializeComponent();
            //Screen.WorkingArea.Width?
            //int iWidth = Screen.Bounds.Width;

            this.Width = Screen.Bounds.Width - 100;
            this.Height = Screen.Bounds.Height - 50;
            this.Top = 0;
            this.Left = 255;

            int nFormWidth = this.Width;
            int nHeight = this.Height;
            iFramePanel1.Width = this.Width-5;
            iFramePanel1.Height = this.Height - 55;
            iFramePanel1.Top = 5;
            iFramePanel1.Left = 2;
            iFramePanel1.ScrollBars = true;
            //iFramePanel1.Dock = DockStyle.Right; 
        }

        public void DisplayContent(string URL, string Title)
        {
            iFramePanel1.Url = URL;
            iFramePanel1.Allow = "geolocation; microphone; camera; encrypted-media; fullscreen;";
            this.Text = Title;
           
            this.iFramePanel1.Eval(@"    var iframe = document.getElementsByName('iFramePanel1')[0];
    if (iframe) {
        iframe.style.transform = 'scale(0.75)';
        iframe.style.transformOrigin = 'top left';
        iframe.style.width = '133.33%';   // Compensate width (100 / 0.75)
        iframe.style.height = '133.33%';  // Compensate height (100 / 0.75)
    }
");
            this.Show();

            Application.Update(this);
        }

    }
}
