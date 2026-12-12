using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class BBPPDFViewer : Form
    {
        public BBPPDFViewer()
        {
            InitializeComponent();
        }

        public void DisplayPDF(string sTitle, string sURL)
        {
            this.Height += 50;
            this.Left = 250;
            this.Width += 60;

            string sFullPath = Application.MapPath("wwwroot"+sURL);

            string sPath = System.IO.Path.Combine(Wisej.Web.Application.MapPath("wwwroot"), sURL);

            pdfViewer1.PdfSource = sPath;

            this.Text = sTitle;
            this.Show();
            Application.Update(this);
        }


    }
}
