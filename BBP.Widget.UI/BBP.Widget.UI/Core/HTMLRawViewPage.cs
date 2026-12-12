using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using System.Reflection.Emit;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class HTMLRawViewPage : Form
    {
        public HTMLRawViewPage()
        {
            InitializeComponent();
            int nFormWidth = this.Width;
            int nHeight = this.Height;
            this.Width = 1485;
            this.Height = 930;
            htmlPanel1.Width = this.Width-5;
            htmlPanel1.Height = this.Height - 100;

            htmlPanel1.Top = 0;
            htmlPanel1.Left = 0;
            
            this.Top = 0;
            this.Left = 250;
        }

        public void DisplayContent(string HTML, string Title)
        {
            htmlPanel1.Html = HTML;
            this.Text = Title;
            Application.Update(this);
        }

        public void SetMargin(int leftMargin, int topMargin)
        {
            htmlPanel1.Top = topMargin;
            htmlPanel1.Left = leftMargin;
            htmlPanel1.Height = this.Height - (topMargin * 2) - 60;

        }

    }
}
