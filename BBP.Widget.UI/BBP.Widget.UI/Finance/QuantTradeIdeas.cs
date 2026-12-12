using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPAPI.Interface;
using BBPModelShared;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Reflection.Emit;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using System.Linq;


namespace BBP.WIDGET.UI
{
    public partial class QuantTradeIdeas : Form
    {

        public static async Task<BlackBoxEditModel> GetTradeIdeas(User u, DateTime we)
        {
            BlackBoxEditModel m = new BlackBoxEditModel();
            m.WeekEnding = we;
            DataSearch dt2 = new DataSearch();
            dt2.Action = "get_trade_ideas";
            //dt2.UserID = h.GetCurrentUser().id;
            dt2.StartDate = m.WeekEnding;

            List<TradeIdea> l = await Finance.GetTradeIdeas(dt2);
            string html = "";
            List<Trade> lIdeas = new List<Trade>();

            for (int i = 0; i < l.Count; i++)
            {
                TradeIdea ti = l[i];
                Trade t = Newtonsoft.Json.JsonConvert.DeserializeObject<Trade>(ti.JSON);
                t.StrategyName = ti.StrategyName;
                t.ChartImage = ti.ChartImage;
                t.SymbolList = ti.SymbolList;
                lIdeas.Add(t);
            }



            lIdeas = lIdeas.OrderByDescending(a => a.StressTestExpanded.Rank).ToList();

            List<Trade> lFinal = new List<Trade>();


            for (int i = 0; i < lIdeas.Count; i++)
            {
                Trade t = lIdeas[i];
                string sNameBox = t.StrategyName;
                bool fInclude = t.StressTestExpanded.AvgReward > t.StressTestExpanded.MaxRisk * .5;
                if (fInclude)
                {
                    lFinal.Add(t);
                    // 4-23-2025
                    string sNarr = await Trade.GetTradeDetails(t);

                    try
                    {
                        string sStrategyID = t.StrategyID;
                        string sBackTestAnchor = "<a href='quant/backtestview?symbollist=" + t.SymbolList + "&strategyid=" + t.StrategyID + "'>Back Test</a>";

                        string sIntro = ""
                            + ""
                            + "<div class='d-flex flex-row align-items-center'>";
                        sIntro += "<div class='card-body border-faded border-top-0 border-left-0 border-right-0 rounded-top'>";
                        sIntro += "<table><tr><th colspan=2>" + t.StrategyName + "</th></tr><tr>"
                            + "<td>Analysis Date: " + t.AnalysisDate.ToShortDateString()
                            + "<br>PM Margin Req: " + t.StressTestExpanded.PMRequirements.ToCurrency()
                            + "<br>Max Risk: " + t.StressTestExpanded.MaxRisk.ToCurrency()
                            + "<br>Avg Profit: " + t.StressTestExpanded.AvgProfit.ToCurrency()
                            + "<br>Underlying Price: " + t.TradesOpening[0].UnderlyingPrice.ToCurrency()
                            + "<br>Historical ROI: " + t.HistoricalROI.ToPercentage();

                        sIntro += "<br>Annual ROI: " + t.StressTestExpanded.AROI.ToPercentage()
                            + "<br>ROI: " + t.StressTestExpanded.ROI.ToPercentage()
                            + "<br>Cost: " + t.OpenValue.ToCurrency()
                            + "<br>" + sBackTestAnchor
                            + "<br>" + sNarr + "</td><td><img src='data:image/png;base64," + t.ChartImage.ToStr()
                            + "' width='500' height='350' /></tr></table>";
                        sIntro += "</div></div><br>";
                        html += sIntro;
                    }
                    catch (Exception ex)
                    {
                        BMSCommon.Common.Log("QuantTradeIdeas: " + ex.Message);
                    }
                }
            }

            m.Report = html;
            string sJson = Newtonsoft.Json.JsonConvert.SerializeObject(lFinal);
            string sHex = HexadecimalEncoding.StringToHex(sJson);
            m.SerializedTrades = sHex;
            return m;
        }

        public QuantTradeIdeas()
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
            if (System.Diagnostics.Debugger.IsAttached)
            {
                LoadData();
            }

        }

        public async Task<bool> LoadData()
        {
            DateTime dtStart = Utils.GetLastFriday().AddDays(1);
            BlackBoxEditModel bbem = await GetTradeIdeas(null, dtStart);
            htmlPanel1.Html = bbem.Report;
            return true;
        }


        public void SetMargin(int leftMargin, int topMargin)
        {
            htmlPanel1.Top = topMargin;
            htmlPanel1.Left = leftMargin;
            htmlPanel1.Height = this.Height - (topMargin * 2) - 60;

        }

    }
}
