
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class CoreBeliefsMenu : Form
    {
        public class CoreBelief
        {
            public string Title { get; set; } = String.Empty;
            public string URL { get; set;  }  = String.Empty;
        }

        private CoreBelief GetBelief(string Title, string URL)
        {
            CoreBelief c = new CoreBelief();
            c.Title = Title;
            c.URL = URL;
            return c;
        }
        private List<CoreBelief> GetBeliefs()
        {
            List<CoreBelief> l = new List<CoreBelief>();
            l.Add(GetBelief("The Sinners Prayer", "TheSinnersPrayer"));
            l.Add(GetBelief("The Lords Prayer", "TheLordsPrayer"));
            l.Add(GetBelief("The Apostles Creed", "ApostlesCreed"));
            l.Add(GetBelief("The Nicene Creed", "NiceneCreed"));
            l.Add(GetBelief("The Ten Commandments", "TenCommandments"));
            l.Add(GetBelief("Jesus Concise Commandments", "JesusConciseCommandments"));
            l.Add(GetBelief("How do I get Saved?", "sinner1"));
            return l;
        }


        public CoreBeliefsMenu()
        {
            InitializeComponent();
            GetCoreBeliefs();
        }
        private void LinkLabel_Click(object sender, EventArgs e)
        {
            IFrameViewPage hv = new IFrameViewPage();
            LinkLabel ll = (LinkLabel)sender;
            CoreBelief cb = (CoreBelief)ll.Tag;
            HTMLRawViewPage hrp = new HTMLRawViewPage();
            hrp.SetMargin(10, 10);
            string HTML = Utils.GetGospelContentFromFile(cb.URL);

            hrp.Show();
            hrp.DisplayContent(HTML, cb.Title);
            this.Close();
            AlertBox.Show(cb.Title);
        }
        protected void GetCoreBeliefs()
        {
            string prefix = String.Empty;
            
            prefix = "<h3>Core Beliefs</h3><br>&nbsp;<p><p>";
            Label myLabel = new Label();
            myLabel.Text = prefix;
            myLabel.Top = 60;
            myLabel.Left = 100;
            myLabel.AutoSize = true;
            myLabel.AllowHtml = true;
            myLabel.Width = this.Width;
            this.Controls.Add(myLabel);
            int Y = 120;
            List<CoreBelief> l0 = GetBeliefs();

            for (int i = 0; i < l0.Count; i++)
            {
                CoreBelief cb = l0[i];
                Wisej.Web.LinkLabel l = new Wisej.Web.LinkLabel();
                Y += 25;
                l.Top = Y;
                l.Left = 100;
                l.Text = cb.Title;
                l.Width = this.Width;
                l.Name = "LinkLabel" + i.ToString();
                l.LinkClicked += LinkLabel_Click;
                l.Tag = cb;
                this.Controls.Add(l);
            }
        }
    }
}
