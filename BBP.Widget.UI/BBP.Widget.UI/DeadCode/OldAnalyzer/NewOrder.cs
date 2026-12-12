using BBP.WIDGET.UI.BL;
using BBPModelShared.Analysis;
using BMSCommon.Model;
using System;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    public partial class NewOrder : Form
    {
        public NewOrder()
        {
            InitializeComponent();
            Init();
        }


        private User _user = null;
        private void Init()
        {
            BearerToken b0 = new BearerToken();
            b0.SessionID = AppSession.BBP.SessionID;
            _user = BBPAPI.Interface.Repository.GetUserBySession(b0);
        }


        private int iOrderTop = 0;
        private void btnAddLeg_Click(object sender, EventArgs e)
        {
            UserControlOptionLeg optionLeg = new UserControlOptionLeg();
            optionLeg.Symbol = this.txtSymbol.Text;
            optionLeg.UserID = _user.id;
            panelOrder.Controls.Add(optionLeg);
            optionLeg.Left = 0;
            optionLeg.Top = iOrderTop;
            iOrderTop += optionLeg.Height - 10;
            optionLeg.TradeDeleted += TradeDeleted;
        }

        private void TradeDeleted(object sender, EventArgs e)
        {
            // Remove this Trade from list of trades.
            foreach (Control c in panelOrder.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    UserControlOptionLeg myLeg = (UserControlOptionLeg)c;
                    UserControlOptionLeg theirLeg = (UserControlOptionLeg)sender;
                    if (myLeg.id == theirLeg.id)
                    {
                        // delete this one.
                        panelOrder.Controls.Remove(myLeg);
                    }
                }
            }
        }


        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private async void button1_Click(object sender, EventArgs e)
        {
            foreach (Control c in panelOrder.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    // save this
                    UserControlOptionLeg uc0 = (UserControlOptionLeg)c;
                    await uc0.SaveOrderPosition();
                }
            }
        }

        private async void button2_Click(object sender, EventArgs e)
        {


            AnalysisPosition apSimulated = await TastyFunctions.ApplyQuotesToAnalysisSpreads(txtSymbol.Text, panelOrder);
            txtULPrice.Text = apSimulated.ulPrice.ToString();


        }
    }

}
