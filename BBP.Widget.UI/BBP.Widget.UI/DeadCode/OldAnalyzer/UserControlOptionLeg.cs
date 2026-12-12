using BBP.WIDGET.UI.Models;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{


    public partial class UserControlOptionLeg : Wisej.Web.UserControl
    {
        public event EventHandler TradeDeleted;

        protected virtual void OnTradeDeleted(EventArgs e)
        {
            if (this.TradeDeleted != null)
                TradeDeleted(this, e);
        }

        public UserControlOptionLeg()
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




        [DefaultValue("SPY")]
        [Description("Sets the Stock SYMBOL")]
        public string Symbol
        {
            get { return this._Symbol; }
            set
            {
                if (this._Symbol != value)
                {
                    this._Symbol = value;
                    // Update the internal things.
                    grpLeg.Text = _Symbol + " Butterfly - LONG";

                }
            }
        }
        private string _Symbol = "SPY";



        public void InitializeAnalysisPosition(AnalysisPosition ap, string UserID)
        {
            this.Symbol = ap.Symbol;
            this.id = ap.id;
            this.UserID = ap.UserID;
            _opPos.Legs.Clear();
            _opPos.Symbol = ap.Symbol;
            
            for (int i = 0; i < ap.Legs.Count; i++)
            {
                OptionLeg ol = new OptionLeg();
                PriceB p = ap.Legs[i];
                ol.PutCallFlag = p.Type;
                ol.Strike = p.Strike;
                ol.Expiration = p.Expiration;
                ol.Quantity = (int)p.Quantity;
                _opPos.Legs.Add(ol);
            }
            PlotPosition();
        }


        private void TransmitValuesFromWidgetRowIntoAnalysisLeg(OptionLeg ol)
        {
            // in case the user changed something on the widget row, this transfers the value from the row back to the leg.
            ol.Strike = ol.myWidgetRow.txtStrike.Text.ToDouble();
            ol.Expiration = ol.myWidgetRow.cmbExpiration.Text.ToDateTime();
            ol.PutCallFlag = ol.myWidgetRow.cmbPutCallFlag.Text.Substring(0, 1);
            int nBuySellModifier = ol.myWidgetRow.cmbBuySell.Text == "BUY" ? 1 : -1;
            ol.Quantity = ol.myWidgetRow.numQuantity.Value.ToInt32() * nBuySellModifier;
        }

        public AnalysisPosition GetAnalysisPosition()
        {
            // converts the internal legs to an analysis position.
            AnalysisPosition a = new AnalysisPosition();
            a.id = this.id; 
            a.Symbol = this.Symbol; 
            for (int i = 0; i < _opPos.Legs.Count; i++)
            {
                OptionLeg l = _opPos.Legs[i];
                TransmitValuesFromWidgetRowIntoAnalysisLeg(l);
                PriceB p = new PriceB();
                p.Strike = l.Strike;
                p.Symbol = a.Symbol;
                p.Expiration = l.Expiration;
                p.Type = l.PutCallFlag;
                p.Quantity = l.Quantity;
                a.Legs.Add(p);
            }
            //todo - put the user on the row before the save.
            return a;
        }

        public async Task<bool> SaveAnalysisPosition()
        {
            if (_userid.IsNullOrEmpty())
            {
                throw new Exception("userid may not be empty");
            }

            AnalysisPosition a = GetAnalysisPosition();
            a.UserID = _userid;
                BBPResult br0 = await BBPAPI.Interface.Finance.SaveAnalysisSpread(a);
            return br0.Success;
        }

        public async Task<bool> SaveOrderPosition()
        {
            if (_userid.IsNullOrEmpty())
            {
                throw new Exception("userid may not be empty");
            }

            AnalysisPosition a = GetAnalysisPosition();
            a.UserID = _userid;
            BBPResult br0 = await BBPAPI.Interface.Finance.SaveOrderSpread(a);
            return br0.Success;
        }



        private void SetFont(Control c)
        {
            c.BackColor = System.Drawing.Color.Green;
            c.ForeColor = System.Drawing.Color.White;
            c.Font = new Font("Arial", 10f, FontStyle.Regular);
        }

        private void SetControlColor(Control c)
        {
            c.BackColor = Color.Green;
            c.ForeColor = Color.White;
        }
        private TextBox _txtPrice = new TextBox();
        private void PlotPosition()
        {
            int Y = 20;
            this.grpLeg.Controls.Clear();

            foreach (OptionLeg myLeg in _opPos.Legs)
            {
                string sNarr = myLeg.Quantity > 0 ? "BUY" : "SELL";

                WidgetRow r = new WidgetRow();
                r.cmbBuySell.Left = 10;
                r.cmbBuySell.Top = Y;
                r.cmbBuySell.Text = sNarr;
                SetFont(r.cmbBuySell);

                if (myLeg.Quantity > 100)
                {
                    myLeg.Quantity = 100;
                }
                if (myLeg.Quantity < -100)
                {
                    myLeg.Quantity = -100;
                }
                r.numQuantity.Value = Math.Abs(myLeg.Quantity);
                r.numQuantity.Left = 200;
                r.numQuantity.Top = Y;
                SetFont(r.numQuantity);

                r.cmbExpiration.Left = 400;
                r.cmbExpiration.Top = Y;
                r.SetExpiration(myLeg.Expiration);
                //r.cmbExpiration.Text = myLeg.Expiration.ToString();
                SetFont(r.cmbExpiration);

                r.txtStrike.Left = 600;
                r.txtStrike.Top = Y;
                r.txtStrike.Text = myLeg.Strike.ToString();
                SetFont(r.txtStrike);

                r.cmbPutCallFlag.Left = 900;
                r.cmbPutCallFlag.Top = Y;
                r.cmbPutCallFlag.Text = myLeg.PutCallFlag=="C" ? "CALL" : "PUT";
                SetFont(r.cmbPutCallFlag);

                this.grpLeg.Controls.Add(r.cmbBuySell);
                this.grpLeg.Controls.Add(r.numQuantity);
                this.grpLeg.Controls.Add(r.cmbExpiration);
                this.grpLeg.Controls.Add(r.txtStrike);
                this.grpLeg.Controls.Add(r.cmbPutCallFlag);

                myLeg.myWidgetRow = r;
                Y += 30;
            }
            // global action
            Button bAddLeg = new Button();
            bAddLeg.Text = "Add Leg";
            bAddLeg.Left = grpLeg.Width - 300;
            bAddLeg.Top = 40;
            bAddLeg.Click += AddLeg_Click;
            SetControlColor(bAddLeg);

            this.grpLeg.Controls.Add(bAddLeg);

            Button bDelLeg = new Button();
            bDelLeg.Text = "Del Leg";
            bDelLeg.Left = grpLeg.Width - 200;
            bDelLeg.Top = 40;
            SetControlColor(bDelLeg);

            this.grpLeg.Controls.Add(bDelLeg);
            bDelLeg.Click += DelLeg_Click;

            Button bDelTrade = new Button();
            bDelTrade.Text = "X";
            bDelTrade.Left = grpLeg.Width - 100;
            bDelTrade.Top = 40;
            SetControlColor(bDelTrade);

            this.grpLeg.Controls.Add(bDelTrade);
            bDelTrade.Click += DelTrade_Click;

            _txtPrice.Label.Text = "Price:";
            _txtPrice.Label.Position = LabelPosition.Top;

            _txtPrice.Left = grpLeg.Width - 425;
            _txtPrice.Top = 20;
            SetControlColor(_txtPrice);


            this.grpLeg.Controls.Add(_txtPrice);
        }

        public void SetPrice(double nPrice, string sErr)
        {
            _txtPrice.Text = Math.Round(nPrice,2).ToString();
            if (sErr != String.Empty)
            {
                grpLeg.Text = grpLeg.Text = _Symbol + " ERROR **** " + sErr;
            }

        }

        public OptionPosition _opPos = new OptionPosition();
        public void Init()
        {
            id = Guid.NewGuid().ToString();
            _opPos.Symbol = _Symbol;

            OptionLeg ol = new OptionLeg();
            ol.Strike = 400;
            ol.BuySellFlag = "BUY";
            ol.Quantity = 5;
            ol.Expiration = Convert.ToDateTime("12-26-2026");
            ol.PutCallFlag = "CALL";
            _opPos.Price = 100;
            _opPos.Legs.Add(ol);
            PlotPosition();

        }

        private void AddLeg_Click(object sender, EventArgs e)
        {
            if (_opPos.Legs.Count >= 4)
            {
                return;
            }
            OptionLeg ol = new OptionLeg();
            ol.Strike = 300;
            ol.BuySellFlag = "SELL";
            ol.Quantity = 6;
            ol.Expiration = Convert.ToDateTime("12-26-2026");
            ol.PutCallFlag = "CALL";
            _opPos.Price = 100;
            _opPos.Legs.Add(ol);
            PlotPosition();
        }

        private void DelLeg_Click(object sender, EventArgs e)
        {
            if (_opPos.Legs.Count <= 0)
            {
                return;
            }
            _opPos.Legs.RemoveAt(_opPos.Legs.Count - 1);
            PlotPosition();
        }

        private void DelTrade_Click(object sender, EventArgs e)
        {
            OnTradeDeleted(e);
        }
    }


    public class WidgetRow
    {
        public ComboBox cmbBuySell { get; set; } = new ComboBox();
        public NumericUpDown numQuantity { get; set; } = new NumericUpDown();
        public ComboBox cmbExpiration { get; set; } = new ComboBox();
        public ComboBox cmbPutCallFlag { get; set; } = new ComboBox();
        public TextBox txtStrike { get; set; } = new TextBox();
        public WidgetRow()
        {
            cmbBuySell.Items.Add("BUY");
            cmbBuySell.Items.Add("SELL");
            PopulateExpirations(cmbExpiration);
            cmbPutCallFlag.Items.Add("CALL");
            cmbPutCallFlag.Items.Add("PUT");
        }

        private string GetExpNarr(DateTime dt)
        {
            DateTime exp = Functions.ThirdFriday(dt);
            string sDisp = exp.Day.ToString() + " " + exp.ToString("MMM") + " " + exp.Year.ToString();
            return sDisp;
        }
        private void PopulateExpirations(ComboBox c)
        {
            c.Items.Clear();
            int iMonth = DateTime.Now.Month;
            for (int i = iMonth; i <= 12; i++)
            {
                DateTime dt = new DateTime(DateTime.Now.Year, i, 1);
                string sNarr = GetExpNarr(dt);
                c.Items.Add(sNarr);
            }
            // Next year
            DateTime dtJan = new DateTime(DateTime.Now.Year + 1, 1, 1);
            c.Items.Add(GetExpNarr(dtJan));
            DateTime dtJan2 = new DateTime(DateTime.Now.Year + 2, 1, 1);
            c.Items.Add(GetExpNarr(dtJan2));

        }

        public void SetExpiration(DateTime dtExp)
        {
            string sNarr = GetExpNarr(dtExp);
            for (int i = 0; i < cmbExpiration.Items.Count; i++)
            {
                var o = cmbExpiration.Items[i];
                if (o.ToString() == sNarr)
                {
                    cmbExpiration.SelectedIndex = i; break; 
                }
            }
        }

    }
}
