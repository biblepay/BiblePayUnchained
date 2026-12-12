
using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.Ajax.Utilities;
//using ScottPlot;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Wisej.Web;
using Wisej.Web.Ext.ChartJS;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class Analyzer : Page
	{
		public Analyzer()
		{
			InitializeComponent();
			Init();
		}
        public class StressIt
        {
            public double Start { get; set; } = 0;
            public double Mid { get; set; } = 0;
            public double End { get; set; } = 0;
        }

        private User _user = null;
		private void Init()
		{
			BearerToken b0 = new BearerToken();
			b0.SessionID = AppSession.BBP.SessionID;
            _user = BBPAPI.Interface.Repository.GetUserBySession(b0);
        }

        private DateTime GetEarliestExpiration(AnalysisPosition ap)
        {
            DateTime dtExp = DateTime.Now.AddDays(3650);
            for (int i = 0; i < ap.Legs.Count; i++)
            {
                PriceB p = ap.Legs[i];
                if (p.Expiration < dtExp)
                {
                    dtExp = p.Expiration;
                }
            }
            return dtExp;
        }
        private StressIt GetPositionValue(AnalysisPosition ap, double nULPrice)
        {
            StressIt si = new StressIt();
            DateTime dtEarliestExp = GetEarliestExpiration(ap);
            TimeSpan tsExp = dtEarliestExp - DateTime.Now;
            double nDaysOut = tsExp.TotalDays / 2;
            DateTime dtMid = dtEarliestExp.AddDays(-1 * nDaysOut);
            double nCurTotalValue = 0;
            for (int i = 0; i < ap.Legs.Count; i++)
            {
                PriceB p = ap.Legs[i];
                double nVal = p.MidPrice * p.Quantity * 100;
                nCurTotalValue += nVal;
            }
            if (nULPrice > 370 && ap.Symbol=="TSLA" && nULPrice < 420)
            {
                //bool f19000 = false;
            }
            si.Start = 0;
            double nHighestVol = 0;
            for (int i = 0; i < ap.Legs.Count; i++)
            {
                PriceB p = ap.Legs[i];
                if (p.Volatility > nHighestVol)
                {
                    nHighestVol = p.Volatility;
                }
            }
            for (int i = 0; i < ap.Legs.Count; i++)
            {
                PriceB p = ap.Legs[i];
                p.European = QFramework.BBPOptionsPricingModels.IsEuropean(p.Symbol);
                TimeSpan tsLeft = p.Expiration - DateTime.Now;
                p.DaysLeft = tsLeft.TotalDays;
                DateTime dtMidExpiration = p.Expiration.AddDays(-1 * nDaysOut);
                TimeSpan tsMidLeft = dtMidExpiration - DateTime.Now;
                TimeSpan tsEndLeft = p.Expiration - dtEarliestExp;
                p.RiskFreeRate = .0475;
                p.DividendYield = 0;
                if (p.Volatility == 0)
                {
                    p.Volatility = .26;
                }
                if (p.Symbol=="AGQ" && p.DaysLeft > 500)
                {
                    p.Volatility = 1.55;
                }
                if (p.Symbol=="TSLA" && p.DaysLeft > 85 && p.DaysLeft < 90)
                {
                    //p.Volatility = .60;
                }
                // Stress at Start of period (today)
                double nAmtStart = QFramework.BBPOptionsPricingModels.GetOptionPriceUsingDays(p.Type, nULPrice, p.Strike, 
                    p.DaysLeft,  p.RiskFreeRate, p.Volatility, p.DividendYield, p.European);
                double nAmountStart = nAmtStart * p.Quantity * 100;
                // Stress at Mid of period
                double nAmtMid = QFramework.BBPOptionsPricingModels.GetOptionPriceUsingDays(p.Type, nULPrice, p.Strike,
                    tsMidLeft.TotalDays, p.RiskFreeRate, p.Volatility, p.DividendYield, p.European);
                double nAmountMid = nAmtMid * p.Quantity * 100;
                // Stress at End of Period
                double nAmtEnd = QFramework.BBPOptionsPricingModels.GetOptionPriceUsingDays(p.Type, nULPrice, p.Strike,
                    tsEndLeft.TotalDays , p.RiskFreeRate, nHighestVol, p.DividendYield, p.European);
                double nAmountEnd = nAmtEnd * p.Quantity * 100;
                double nCurValue = p.MidPrice * p.Quantity * 100;

                si.Start += nAmountStart;
                si.Mid +=  nAmountMid;
                si.End +=  nAmountEnd;

            }
            si.Start = Math.Round( (-1 * nCurTotalValue) + si.Start, 2);
            si.End = Math.Round(-1 * nCurTotalValue + (si.End), 2);
            si.Mid = Math.Round(-1 * nCurTotalValue + (si.Mid), 2);
            return si;
        }
        private void CreateChartData(AnalysisPosition ap)
        {
            if (ap.Legs.Count < 1)
            {
                return;
            }
            double nULPrice = ap.Legs[0].UnderlyingPrice;
            if (nULPrice == 0)
            {
                return;
            }
            // ZOOM MULTIPLIER...
            double mult = trackBar1.Value;

            double nStart = nULPrice * .25;
            double nEnd = nULPrice * mult;
            double nDiff = nEnd - nStart;
            double nStep = nDiff / 50;
            var StressStartData = new object[51];
            var StressMidData = new object[51];
            var StressEndData = new object[51];

            var ULData = new string[51];
            int iPos = 0;
            double nPctLeft = 0;
            for (double X = nStart; X <= nEnd; X+= nStep)
            {
                StressIt si = GetPositionValue(ap, X);
                StressStartData[iPos] = si.Start;
                StressMidData[iPos] = si.Mid;
                StressEndData[iPos] = si.End;
                ULData[iPos] = Math.Round(X,2).ToString();
                iPos++;
                if (X < nULPrice)
                {
                    nPctLeft += 2;
                }
            }

            chartJS1.DataSets.Clear();

            // Stress Start data
            var lineStart = new LineDataSet();
            lineStart.Label = "Start";
            lineStart.BackgroundColor = Color.FromArgb(72, 79, 191, 63);
            lineStart.BorderColor = System.Drawing.Color.Purple;
            lineStart.BorderWidth = 5;
            chartJS1.Labels = ULData;
            lineStart.Data = StressStartData;
            chartJS1.DataSets.Add(lineStart);
            // Mid
            var lineMid = new LineDataSet();
            lineMid.Label = "Mid";
            lineMid.BackgroundColor = Color.FromArgb(72, 79, 191, 63);
            lineMid.BorderColor = System.Drawing.Color.Lime;
            lineMid.BorderWidth = 5;
            lineMid.Data = StressMidData;
            chartJS1.DataSets.Add(lineMid);
            // End
            var lineEnd = new LineDataSet();
            lineEnd.Label = "End";
            lineEnd.BackgroundColor = Color.FromArgb(72, 79, 191, 63);
            lineEnd.BorderColor = System.Drawing.Color.LightBlue;
            lineEnd.BorderWidth = 5;
            lineEnd.Data = StressEndData;
            chartJS1.DataSets.Add(lineEnd);
            chartJS1.UpdateData(100);
            this.Refresh();

            // vertical line
            foreach(Control c in grpSimulation.Controls)
            {
                if (c is Line)
                {
                    grpSimulation.Controls.Remove(c);
                }
            }
            Line ln = new Line();
            ln.Top = 10;
            ln.Left = (int)((grpSimulation.Width - 155) * (nPctLeft * .01)) + 70;
            ln.Height = grpSimulation.Height + 00;
            ln.LineStyle = LineStyle.Dashed;
            ln.LineColor = Color.YellowGreen;
            ln.Orientation = Orientation.Vertical;
            ln.Width = 5;
            grpSimulation.Controls.Add(ln);
            txtULPrice.Text = nULPrice.ToString();
            txtULPrice.Label.Text = "UL Price:";
            txtULPrice.Label.Position = LabelPosition.Left;
            txtULPrice.Width = 125;
            SetControlColor(txtULPrice);
            SetControlColor(txtSymbol);


            chartJS1.TouchStart += Chart_TouchStart;
            chartJS1.TouchMove += Chart_TouchMove;
            chartJS1.TouchEnd += Chart_TouchEnd;

        }

        private double _initialDistance = 0;
       
        private void Chart_TouchStart(object sender, Wisej.Web.TouchEventArgs e)
        {
            if (e.Locations.Length == 2)
            {
                _initialDistance = GetDistance(e.Locations[0], e.Locations[1]);
            }
        }

        private void Chart_TouchMove(object sender, Wisej.Web.TouchEventArgs e)
        {
            if (e.Locations.Length == 2 && _initialDistance > 0 || e.IsMultiTouch)
            {
                double currentDistance = GetDistance(e.Locations[0], e.Locations[1]);
                if (currentDistance > _initialDistance + 5)
                {
                    AlertBox.Show("Pinch Out (Zoom In) " + currentDistance.ToString());
                }
                else if (currentDistance < _initialDistance - 5)
                {
                    AlertBox.Show("Pinch In (Zoom Out) "  + currentDistance.ToString());
                }
            }
        }

        private void Chart_TouchEnd(object sender, Wisej.Web.TouchEventArgs e)
        {
            _initialDistance = 0;
        }

        private double GetDistance(Point p1, Point p2)
        {
            double dx = p2.X - p1.X;
            double dy = p2.Y - p1.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }


        private void SetControlColor(Control c)
        {
            c.BackColor = Color.Green;
            c.ForeColor = Color.White;
        }


        private async Task<bool> SaveAllAnalysisSpreads()
        {
            foreach (Control c in panelOrders.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    // save this
                    UserControlOptionLeg uc0 = (UserControlOptionLeg)c;
                    await uc0.SaveAnalysisPosition();
                }
            }
            return true;
        }
        

        private async void button1_Click(object sender, EventArgs e)
        {
            await SaveAllAnalysisSpreads();
        }

        private void ClearAnalysisSpreads()
        {
            for (int i = 0; i < panelOrders.Controls.Count;i++)
            {
                Control c = panelOrders.Controls[i];
                if (c is UserControlOptionLeg)
                {
                    panelOrders.Controls.RemoveAt(i);
                    i--;
                }
            }
            iOrderTop = 10;

        }



        private async Task<bool> RetrieveAllAnalysisSpreads()
        {
            OptionRequest or = new OptionRequest();
            or.Symbol = this.txtSymbol.Text;
            or.UserID = _user.id;
            // clear spreads
            ClearAnalysisSpreads();
            List<AnalysisPosition> l = await BBPAPI.Interface.Finance.RetrieveAnalysisPosition(or);
            if (l==null)
            {
                return false;
            }

            for (int i = 0; i < l.Count; i++)
            {
                AnalysisPosition ap = l[i];
                UserControlOptionLeg uc0 = new UserControlOptionLeg();
                //3-8-2026
                uc0.InitializeAnalysisPosition(ap, _user.id);
                panelOrders.Controls.Add(uc0);
                uc0.Top = iOrderTop;
                iOrderTop += uc0.Height - 10;
                uc0.TradeDeleted += TradeDeleted;
            }
            return true;
        }

        private int iOrderTop = 10;
        private void button2_Click(object sender, EventArgs e)
        {
            UserControlOptionLeg optionLeg = new UserControlOptionLeg();
            optionLeg.Symbol = this.txtSymbol.Text;
            optionLeg.UserID = _user.id;
            panelOrders.Controls.Add(optionLeg);
            optionLeg.Left = 0;
            optionLeg.Top = iOrderTop;
            iOrderTop += optionLeg.Height - 10;
            optionLeg.TradeDeleted += TradeDeleted;
        }
        private void TradeDeleted(object sender, EventArgs e)
        {
            // Remove this Trade from list of trades.
            foreach (Control c in panelOrders.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    UserControlOptionLeg myLeg = (UserControlOptionLeg)c;
                    UserControlOptionLeg theirLeg = (UserControlOptionLeg)sender;
                    if (myLeg.id == theirLeg.id)
                    {
                        // delete this one.
                        panelOrders.Controls.Remove(myLeg);
                    }
                }
            }
            // Reset the Y positions for each leg.
            iOrderTop = 10;
            foreach (Control c in panelOrders.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    UserControlOptionLeg myLeg = (UserControlOptionLeg)c;
                    myLeg.Top = iOrderTop;
                    iOrderTop += myLeg.Height - 10;
                }
            }
        }
        private void panel1_PanelCollapsed(object sender, EventArgs e)
        {

        }

        public static double GetQty(TastyPositionItem tpi)
        {
            int nMultiplier = tpi.quantitydirection == "Short" ? -1 : 1;
            double nOut = tpi.quantity * nMultiplier;
            return nOut;
        }


        public static async Task<TastyPositionData> GetTastyPositionData()
        {
            TastyPositionData tpd = await BBPAPI.Interface.Finance.GetTastyPositions();
            List<OptionRequest> l = new List<OptionRequest>();
            for (int i = 0; i < tpd.items.Count; i++)
            {
                    OptionRequest or0 = new OptionRequest();
                    or0.Symbol = tpd.items[i].symbol;
                    l.Add(or0);
                    OptionRequest orDummy = l.Where(a=> a.Symbol == tpd.items[i].underlyingsymbol).FirstOrDefault(); 
                    if (orDummy == null)
                    {
                        OptionRequest or = new OptionRequest();
                        or.Symbol = tpd.items[i].underlyingsymbol;
                        l.Add(or);
                    }
            }
            var o = await BBPAPI.Interface.Finance.GetMarketData(l);
            for (int i = 0; i < tpd.items.Count; i++)
            {
                TastyPositionItem tpi = tpd.items[i];
                PriceB p = tpd.items[i].GetPriceB();
                TastyMarketDataItem mdiUL = o.items.FirstOrDefault(a => a.symbol == tpi.underlyingsymbol);
                TastyMarketDataItem tmdi = o.items.FirstOrDefault(a => a.symbol == tpi.symbol);
                if (tmdi != null)
                {
                        p.MidPrice = tmdi.mid.ToDouble();
                        p.Volatility = tmdi.volatility.ToDouble();
                        p.Delta = tmdi.delta.ToDouble();
                        p.Theta = tmdi.theta.ToDouble();
                        p.Vega = tmdi.vega.ToDouble();
                        p.Gamma = tmdi.gamma.ToDouble();
                        p.UnderlyingPrice = mdiUL.mid.ToDouble();
                    
                }
                p.Quantity = GetQty(tpi);
                TimeSpan ts = p.Expiration - DateTime.Now;
                p.DaysLeft = Math.Round(ts.TotalDays, 2);
                if (p.DaysLeft < 0)
                {
                    p.DaysLeft = 9999;
                }

                tpd.items[i].priceb = p;
            }

            return tpd;
        }

        private async void btnGo_Click(object sender, EventArgs e)
        {
            // Get all position Data
            txtSymbol.Text = txtSymbol.Text.Trim().ToUpper();

            // Convert to AnalysisPosition.
            AnalysisPosition ap = new AnalysisPosition();
            TastyPositionData tpd = await GetTastyPositionData();
            
            for (int i = 0; i < tpd.items.Count; i++)
            {
                TastyPositionItem tpi = tpd.items[i];
                PriceB p = tpd.items[i].priceb;
                if (tpi.underlyingsymbol == txtSymbol.Text)
                {
                    ap.Legs.Add(p);
                }
            }

            // Determine, do we chart the existing positions, or the simulations?

            // 3-7-2026
            // Now we need to apply the chain prices.
            // Now plot the homogenized position.

            await RetrieveAllAnalysisSpreads();
            AnalysisPosition apSimulated = await TastyFunctions.ApplyQuotesToAnalysisSpreads(txtSymbol.Text, panelOrders);
            txtULPrice.Text = apSimulated.ulPrice.ToString();


            if (chkSimulations.Checked)
            {
                CreateChartData(apSimulated);

            }
            else if (chkShowPositions.Checked)
            {
                CreateChartData(ap);

            }

            Application.Update(this);


        }

        private void trackBar1_ValueChanged(object sender, EventArgs e)
        {
            btnGo_Click(sender, e);


        }

        private void tabPage3_PanelCollapsed(object sender, EventArgs e)
        {

        }

        private async void PopulatePositionDetailsTab()
        {
            dgvPositions.Columns.Clear();
            dgvPositions.Rows.Clear();

            // Manually create columns
            dgvPositions.Columns.Add("Symbol", "Symbol");
            dgvPositions.Columns.Add("Qty", "Qty");
            dgvPositions.Columns.Add("Strike", "Strike");
            dgvPositions.Columns.Add("Type", "Type");

            dgvPositions.Columns.Add("Days", "Days");
            dgvPositions.Columns.Add("Delta", "Delta");
            dgvPositions.Columns.Add("Theta", "Theta");
            dgvPositions.Columns.Add("Vega", "Vega");
            dgvPositions.Columns.Add("PL YTD", "PL YTD");
            dgvPositions.Columns.Add("PL Open", "PL Open");
            dgvPositions.Columns.Add("PL Day", "PL Day");
            dgvPositions.Columns.Add("Price", "Price");

            // Optional: Set column types
            dgvPositions.Columns["Delta"].ValueType = typeof(double);
            dgvPositions.Columns["Theta"].ValueType = typeof(double);
            dgvPositions.Columns["Strike"].ValueType = typeof(double);

            dgvPositions.Columns["Vega"].ValueType = typeof(double);
            dgvPositions.Columns["PL YTD"].ValueType = typeof(double);
            dgvPositions.Columns["PL Open"].ValueType = typeof(double);
            dgvPositions.Columns["PL Day"].ValueType = typeof(double);
            dgvPositions.Columns["Days"].ValueType = typeof(double);
            dgvPositions.Columns["Qty"].ValueType = typeof(double);
            dgvPositions.Columns["Price"].ValueType = typeof(double);

            // 3-30-2026

            // Add rows manually
            TastyPositionData tpd = await Analyzer.GetTastyPositionData();
            List<TastyPositionItem> l = tpd.items.OrderBy(a => a.priceb.Symbol).ToList();

            foreach(TastyPositionItem tpi in l)
            {
                dgvPositions.Rows.Add(tpi.symbol, tpi.priceb.Quantity, tpi.priceb.Strike, tpi.priceb.Type, tpi.priceb.DaysLeft, 
                    Math.Round(tpi.priceb.Delta*tpi.priceb.Quantity,2), 
                    Math.Round(tpi.priceb.Theta*tpi.priceb.Quantity,2), 
                    Math.Round(tpi.priceb.Vega*tpi.priceb.Quantity,2), 0, 0, 0, tpi.priceb.MidPrice);
            }


        }



        private async void PopulatePositionsSummaryTab()
        {
            dgvSumm.Columns.Clear();
            dgvSumm.Rows.Clear();

            // Manually create columns
            dgvSumm.Columns.Add("Symbol", "Symbol");
            dgvSumm.Columns.Add("Qty", "Qty");

            dgvSumm.Columns.Add("Days", "Days");
            dgvSumm.Columns.Add("Delta", "Delta");
            dgvSumm.Columns.Add("Theta", "Theta");
            dgvSumm.Columns.Add("Vega", "Vega");
            dgvSumm.Columns.Add("PL YTD", "PL YTD");
            dgvSumm.Columns.Add("PL Open", "PL Open");
            dgvSumm.Columns.Add("PL Day", "PL Day");
            dgvSumm.Columns.Add("Price", "Price");

            // Optional: Set column types
            dgvSumm.Columns["Delta"].ValueType = typeof(double);
            dgvSumm.Columns["Theta"].ValueType = typeof(double);
            
            dgvSumm.Columns["Vega"].ValueType = typeof(double);
            dgvSumm.Columns["PL YTD"].ValueType = typeof(double);
            dgvSumm.Columns["PL Open"].ValueType = typeof(double);
            dgvSumm.Columns["PL Day"].ValueType = typeof(double);
            dgvSumm.Columns["Days"].ValueType = typeof(double);
            dgvSumm.Columns["Qty"].ValueType = typeof(double);
            dgvSumm.Columns["Price"].ValueType = typeof(double);

            // 3-30-2026

            // Add rows manually
            TastyPositionData tpd = await Analyzer.GetTastyPositionData();
            List<TastyPositionItem> l = tpd.items.OrderBy(a => a.priceb.Symbol).ToList();

            Dictionary<string, PriceB> dictPos = new Dictionary<string, PriceB>();
            foreach (TastyPositionItem tpi in l)
            {
                PriceB curPrice = null;
                dictPos.TryGetValue(tpi.underlyingsymbol, out curPrice);
                if (curPrice == null)
                {
                    dictPos[tpi.underlyingsymbol] = new PriceB();
                    curPrice = dictPos[tpi.underlyingsymbol];
                }
                curPrice.Delta += tpi.priceb.Delta * tpi.priceb.Quantity * 100;
                curPrice.Theta += tpi.priceb.Theta * tpi.priceb.Quantity * 100;
                curPrice.Vega += tpi.priceb.Vega * tpi.priceb.Quantity * 100;
                if (curPrice.DaysLeft == 0 || tpi.priceb.DaysLeft < curPrice.DaysLeft)
                {
                    curPrice.DaysLeft = tpi.priceb.DaysLeft;
                }
                curPrice.Symbol = tpi.symbol;
                curPrice.Quantity += tpi.priceb.Quantity;
                curPrice.MidPrice += tpi.priceb.MidPrice * tpi.priceb.Quantity;
                dictPos[tpi.underlyingsymbol] = curPrice;
            }
            foreach (var kvp in dictPos)
            {
                //Console.WriteLine($"{kvp.Key} appeared {kvp.Value} time(s)");
            
                dgvSumm.Rows.Add(kvp.Key, kvp.Value.Quantity, kvp.Value.DaysLeft,
                    Math.Round( kvp.Value.Delta),
                    Math.Round( kvp.Value.Theta),
                    Math.Round( kvp.Value.Vega), 0, 0, 0, Math.Round(kvp.Value.MidPrice,2));
            }


        }



        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControl1.SelectedIndex == 2)
            {
                PopulatePositionDetailsTab();
            }
            else if (tabControl1.SelectedIndex == 3)
            {
                PopulatePositionsSummaryTab();
            }
        }

        private void btnNewTrade_Click(object sender, EventArgs e)
        {
            NewOrder no = new NewOrder();
            no.Show();
        }
    }
}
