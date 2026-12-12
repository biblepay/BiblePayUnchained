
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class IllustrationsMenu : Form
    {
        public IllustrationsMenu()
        {
            InitializeComponent();
            GetIllustrations();
        }
        private void LinkLabel_Click(object sender, EventArgs e)
        {
            IFrameViewPage hv = new IFrameViewPage();
            LinkLabel ll = (LinkLabel)sender;
            Illustration il = (Illustration)ll.Tag;
            string sURL = Uri.EscapeDataString(il.URL);
            hv.Show();
            hv.DisplayContent(il.URL, il.Name);
            this.Close();
            AlertBox.Show(il.Name);
        }
        protected void GetIllustrations()
        {
            string prefix = String.Empty;
            List<Illustration> dt = BBPAPI.Interface.Repository.GetChainBusinessObjects<Illustration>(AppSession.User);

            prefix = "<h3>All credit for these Illustrations goes to "
                        + "<a href = 'https://www.freebibleimages.org/illustrations/'> Free Bible Images </ a> !</h3>"
                        + "<small><font>NOTE:  Choose then click \"VIEW SLIDESHOW\" for the presentation.<br/></small>"
                        + "</font></h3><br>&nbsp;<p><p>";
            Label myLabel = new Label();
            myLabel.Text = prefix;
            myLabel.Top = 60;
            myLabel.Left = 100;
            myLabel.AutoSize = true;
            myLabel.AllowHtml = true;
            myLabel.Width = this.Width;
            this.Controls.Add(myLabel);
            int Y = 120;

            for (int i = 0; i < dt.Count; i++)
            {
                Illustration i0 = dt[i];
                bool fDeleted = false;
                if (i0.URL == "https://wiki.biblepay.org/End_Times_Scriptural_Basis")
                    fDeleted = true;
                if (i0.Description == "Parable of the Unforgiving Servant" || i0.Description == "Final Judgement of the World") fDeleted = true;
                if (!fDeleted)
                {
                    Wisej.Web.LinkLabel l = new Wisej.Web.LinkLabel();
                    Y += 25;
                    l.Top = Y;
                    l.Left = 100;
                    l.Text = i0.Description;
                    l.Width = this.Width;
                    l.Name = "LinkLabel" + i.ToString();
                    l.LinkClicked += LinkLabel_Click;
                    l.Tag = i0;
                    this.Controls.Add(l);
                }
            }
        }
    }
}
