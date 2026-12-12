using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class ExternalMainMenu : Page
    {
        public ExternalMainMenu()
        {
            InitializeComponent();
        }

        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.Show();
            Application.Update(this);

        }


    }
}
