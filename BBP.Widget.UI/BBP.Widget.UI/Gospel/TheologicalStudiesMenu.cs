
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class TheologicalStudiesMenu : Form
    {

        public TheologicalStudiesMenu()
        {
            InitializeComponent();
            GetStudies();
        }


        private void LinkLabel_Click(object sender, EventArgs e)
        {
            IFrameViewPage hv = new IFrameViewPage();
            LinkLabel ll = (LinkLabel)sender;
            Article a = (Article)ll.Tag;
            HTMLRawViewPage hrp = new HTMLRawViewPage();
            hrp.SetMargin(10, 10);
            string HTML = Utils.GetGospelContentFromFile(a.name);

            hrp.Show();
            hrp.DisplayContent(HTML, a.description);
            this.Close();
            AlertBox.Show(a.name);
        }
        protected void GetStudies()
        {
            string prefix = String.Empty;

            List<Article> lA = BBPAPI.Interface.Repository.GetDatabaseObjects<Article>("article");
            lA = lA.OrderBy(s => s.name).ThenBy(s => s.description).ToList();

            int Y = 30;
            Panel p = new Panel();
            p.Height = this.Height - 100;
            p.Left = 0;
            p.Top = 0;
            p.Width = this.Width - 50;
            this.Controls.Add(p);
            p.ScrollBars = ScrollBars.Vertical;
            p.AutoScroll = true;
            for (int i = 0; i < lA.Count; i++)
            {
                Article a = lA[i];
                string sArticle = a.name;
                bool fHidden = false;
                if (sArticle == "ThreeDays" || sArticle == "NonChristianReligions")
                    fHidden = true;
                if (!fHidden)
                {
                    Wisej.Web.LinkLabel l = new Wisej.Web.LinkLabel();
                    Y += 25;
                    l.Top = Y;
                    l.Left = 100;
                    l.Text = a.description;
                    l.Width = this.Width;
                    l.Name = "LinkLabel" + i.ToString();
                    l.LinkClicked += LinkLabel_Click;
                    l.Tag = a;
                    p.Controls.Add(l);
                }
            }

        }
    }
}
