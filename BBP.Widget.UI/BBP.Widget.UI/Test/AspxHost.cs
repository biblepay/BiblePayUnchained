using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class AspxHost : Form
    {
        public AspxHost()
        {
            InitializeComponent();
        }

        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.txtMessage.Text = sBody;
            this.Show();
            Application.Update(this);

        }

        private void aspNetPanel1_Click(object sender, EventArgs e)
        {

        }
    }
}
