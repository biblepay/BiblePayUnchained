using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using FFMpegCore.Builders.MetaData;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;

namespace BBP.WIDGET.UI
{


    public partial class UserControlConnectToMetaMask : Wisej.Web.UserControl
    {
        public event EventHandler MetaMaskConnected;

        protected virtual void OnConnected(EventArgs e)
        {
            if (this.MetaMaskConnected != null)
                MetaMaskConnected(this, e);
        }

        public UserControlConnectToMetaMask()
        {
            InitializeComponent();
            Init();
        }

        [Description("Sets the id of the entire analysis position")]
        public string id
        {
            get { return this._id; }
            set
            {
                if (this._id != value)
                {
                    this._id = value;
                }
            }
        }
        private string _id = String.Empty;


        [Description("Sets the id of the user")]
        public string UserID
        {
            get { return this._userid; }
            set
            {
                this._userid = value;
            }
        }
        private string _userid = String.Empty;



                public void Init()
        {
            id = Guid.NewGuid().ToString();
            Refresh2();

        }

        private void btnConnectToMetaMask_Click(object sender, EventArgs e)
        {
            string sScript = MetaMask.GetConnectToMetaMaskJS() + "ConnectToMetaMask();";
            Application.Eval(sScript);
        }

        public void Refresh2()
        {
            if (AppSession.BBP.ERC20Address.Length > 1)
            {
                btnConnectToMetaMask.Text = "Connected";
                btnConnectToMetaMask.Enabled = false;
                btnConnectToMetaMask.BackColor = Color.LightGreen;

            }
            else
            {
                btnConnectToMetaMask.Text = "Connect to Meta Mask";
                btnConnectToMetaMask.Enabled = true;
                btnConnectToMetaMask.BackColor = Color.LightPink;
            }
            Application.Update(this);
        }
        


    }
    


}
