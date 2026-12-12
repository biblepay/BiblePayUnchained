using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class MessagePage : Form
    {
        public MessagePage()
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


    }
}
