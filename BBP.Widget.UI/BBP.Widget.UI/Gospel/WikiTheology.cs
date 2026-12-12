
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
    public partial class WikiTheology : Form
    {

        public WikiTheology()
        {
            InitializeComponent();
            GetStudies();
        }


        private void LinkLabel_Click(object sender, EventArgs e)
        {
            IFrameViewPage hv = new IFrameViewPage();
            LinkLabel ll = (LinkLabel)sender;
            Wiki w = (Wiki)ll.Tag;
            //hrp.SetMargin(10, 10);
            hv.DisplayContent(w.Name, w.Description);
            this.Close();
            AlertBox.Show(w.Name);
        }
        protected void GetStudies()
        {
            string prefix = String.Empty;

            List<Wiki> dt = BBPAPI.Interface.Repository.GetChainBusinessObjects<Wiki>(AppSession.User);
            dt = dt.OrderBy(a => a.Description).ToList();

            int Y = 30;
            Panel p = new Panel();
            p.Height = this.Height - 100;
            p.Left = 0;
            p.Top = 0;
            p.Width = this.Width - 50;
            this.Controls.Add(p);
            p.ScrollBars = ScrollBars.Vertical;
            p.AutoScroll = true;
            for (int i = 0; i < dt.Count; i++)
            {
                Wiki w = dt[i];
                string sURL = dt[i].Name;
                string sDesc = dt[i].Description;

                string sArticle = w.Name;
                bool fHidden = false;

                if (sURL == "https://wiki.biblepay.org/End_Times_Scriptural_Basis" || sDesc == "Grace and Mercy")
                    fHidden = true;

                if (!fHidden)
                {
                    Wisej.Web.LinkLabel l = new Wisej.Web.LinkLabel();
                    Y += 25;
                    l.Top = Y;
                    l.Left = 100;
                    l.Text = sDesc;
                    l.Width = this.Width;
                    l.Name = "LinkLabel" + i.ToString();
                    l.LinkClicked += LinkLabel_Click;
                    l.Tag = w;
                    p.Controls.Add(l);
                }
            }

        }
    }
}
