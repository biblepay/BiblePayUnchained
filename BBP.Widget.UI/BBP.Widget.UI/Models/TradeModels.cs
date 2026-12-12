using BBPModelShared;
using BMSCommon;
using System;
using System.Collections.Generic;
using System.Security.Policy;
using System.Threading.Tasks;
using static BBP.WIDGET.UI.Models.ProfitLoss;

namespace BBP.WIDGET.UI.Models
{

    public class ExpirationSetShortTerm
    {
        public DateTime ExpiryBack { get; set; }
        public DateTime ExpiryFront { get; set; }
        public List<double> Strikes { get; set; }
        public ExpirationSetShortTerm(Trade t)
        {
        }
    }


    public class BlackBoxEditModel
    {
        public string Code { get; set; }
        public string Report { get; set; }
        public string SerializedTrades { get; set; }

        public DateTime WeekEnding { get; set; }

        public string GetWeekEnding()
        {
            string sWE = WeekEnding.ToIsoDate().ToStr();
            sWE = WeekEnding.ToString("yyyy-MM-dd");

            return sWE;
        }
        public BlackBoxEditModel()
        {
            Code = String.Empty;
            Report = String.Empty;
        }
    }


    public class ExpirationSet
    {
        public static DateTime GetNextDayOfWeek(DateTime dt, DayOfWeek dow)
        {
            DateTime dtOut = dt;
            for (int i = 0; i <= 7; i++)
            {
                dtOut = dt.AddDays(i);
                if (dtOut.DayOfWeek == dow)
                {
                    return dtOut;
                }
            }
            return dt;
        }

        public DateTime ExpiryBack { get; set; }
        public DateTime ExpiryFront { get; set; }
        public DateTime ExpiryT7 { get; set; }

        public DateTime ExpiryT14 { get; set; }

        public DateTime ExpiryT21 { get; set; }
        public DateTime ExpiryT28 { get; set; }
        public DateTime ExpiryT24 { get; set; }

        public DateTime ExpiryT35 { get; set; }
        public DateTime ExpiryT42 { get; set; }
        public DateTime ExpiryT60 { get; set; }
        public DateTime ExpiryT90 { get; set; }

        public DateTime ExpiryFrontPlus210 { get; set; }
        public DateTime ExpiryPlus180 { get; set; }
        public DateTime ExpiryFrontPlus60 { get; set; }
        public DateTime ExpiryFrontPlus90 { get; set; }
        public DateTime ExpiryBackMinus60 { get; set; }
        public DateTime ExpiryFrontPlus30 { get; set; }

        public List<double> Strikes { get; set; }
        public ExpirationSet(Trade t, int nMaxDaysOut = 1500)
        {

        }
    }


    public class StressTestExpanded
    {
        public List<double> PL { get; set; } = new List<double>();
        public List<double> Steps { get; set; } = new List<double>();
        public double ROI { get; set; } = 0;
        public double AROI { get; set; } = 0;

        public double WorstReward { get; set; }
        public double Rank { get; set; } = 0;
        public string symbol { get; set; } = String.Empty;
        public double AvgReward { get; set; } = 0;
        public double MaxRisk { get; set; } = 0;
        public double DurationInDays { get; set; } = 0;
        public List<ChartData> chartData { get; set; } = new List<ChartData>();
        public double PMRequirements { get; set; } = 0;
        public double AvgProfit { get; set; } = 0;
    }

    public class StressTest
    {
        public double OpenValue = 0;
        public double ClosedValue = 0;
        public double PendingClosedValue = 0;
        public double OpenStressDown20 = 0;
        public double OpenStressUp20 = 0;
        public double MarginRequirements = 0;
        public DateTime DtAsOf = DateTime.MinValue;
        public int OpenQuantity = 0;
        public int ClosedQuantity = 0;
        public int AbsoluteQuantity { get; set; }
        public double MinimumPMRequirement { get; set; }
        public double MaxRisk { get; set; }
        public double AvgProfit { get; set; }
        public double Rank { get; set; }
    }



    public class Price
    {
        public Price()
        {
        }
        public string GetNarrative(string sChart)
        {
            string sAction = this.IsClosing ? "TC" : "TO";
            string sPreAction = this.Quantity > 0 ? "B" : "S";
            string sRow = "<tr><td>" + Symbol + "<td>" + BlackBoxName + "<td>" + sPreAction + sAction + "<td>" + this.Quantity.ToString()
                + "<td>Strk " + this.Strike.ToString()
                + "<td>" + this.Type.ToString() + "<td>" + this.Expiration.ToShortDateString()
                + "<td>" + this.MidPrice.ToCurrency();


            sRow += "</tr>";

            return sRow;
        }

        public string Symbol { get; set; }
        public string Type { get; set; }
        public string BlackBoxName { get; set; } = String.Empty;
        public int nDays { get; set; }
        public string Flags { get; set; }
        public int OpenInterest { get; set; }
        public string AKA { get; set; }
        public double UnderlyingPrice { get; set; }
        public double UnderlyingPriceClose { get; set; }

        public string OPRASymbol { get; set; }
        public string PositionType { get; set; }
        public float Requirement { get; set; }
        public float StrikeDiff { get; set; }
        public DateTime Expiration { get; set; }
        public DateTime DataDate { get; set; }
        public double Quantity { get; set; }
        public bool IsClosing { get; set; }
        public float Strike { get; set; }
        public float MidPrice { get; set; }
        public float MidPriceClose { get; set; }

        public float Bid { get; set; }
        public float Ask { get; set; }
        public float RiskFreeRate { get; set; }
        public float DividendYield { get; set; }
        public bool European { get; set; }


        public float Volume { get; set; }
        public float Volatility { get; set; }
        public float Delta { get; set; }
        public float Gamma { get; set; }
        public float Theta { get; set; }
        public float Vega { get; set; }
        public string Key1 { get; set; }



    }


    public static class ProfitLoss
    {


        public struct PL
        {
            public double nCost;
            public double nSale;
            public double nCostPrimary;
            public double nCostAlt;
            public double nSalePrimary;
            public double nSaleAlt;
            public double nPL;
            public double nPLAlt;
            public double nPLPrimary;
            public double UnderlyingOpen;
            public double UnderlyingClose;
            public double nMargin;
            public double nAnnualizedROI;
            public DateTime CloseDate { get; set; }


        };

        public enum STRATEGY
        {
            UNKNOWN,
            SINGLE,
            CALENDAR,
            STRADDLE,
            BOX,
            VERTICAL,
            BUTTERFLY,
            COVEREDCALL
        };

        public enum TONE
        {
            UNKNOWN,
            BULL,
            BEAR,
            NEUTRAL,
            ULTRABULL,
            ULTRABEAR
        }
        public enum LONGSHORT
        {
            UNKNOWN,
            LONG,
            SHORT
        }

    }


    public class Trade
    {
        public List<Price> TradesOpening = new List<Price>();
        public List<Price> TradesClosing = new List<Price>();
        public void Add(Price p)
        {
            TradesOpening.Add(p);
        }
        public string StrategyName { get; set; }

        public int Instances { get; set; }
        public double RefStrikeLo { get; set; }
        public double HistoricalROI { get; set; } = 0;
        public bool Included { get; set; }
        public double RefStrikeLoMinus5 { get; set; }
        public double RefStrikeLoPlus5 { get; set; }
        public int Sequence { get; set; }
        public double RefStrikeMid { get; set; }
        public double RefStrikeMidMinus5 { get; set; }
        public double RefStrikeMidPlus5 { get; set; }

        public string SymbolList { get; set; } = String.Empty;
        public string ChartImage { get; set; } = String.Empty;
        public double RefStrikeHi { get; set; }
        public double RefStrikeHiMinus5 { get; set; }
        public double RefStrikeHiPlus5 { get; set; }
        public StressTest StressTest { get; set; }
        public StressTestExpanded StressTestExpanded { get; set; }


        public ExpirationSet RefExpirationSet { get; set; }

        public DateTime OpenDate { get; set; }
        public DateTime CloseDate { get; set; }
        public DateTime AnalysisDate { get; set; }
        //public PL? CachedPNL { get; set; }

        public string TradeReport { get; set; }
        public string TradeDetails { get; set; }
        public double BankBalance { get; set; }
        public double SpanMargin { get; set; }
        public string StrategyID { get; set; }

        public double ThisYearROI { get; set; }

        public string id { get; set; }
        public double BuyPrice { get; set; }
        public double SellPrice { get; set; }
        public double PL { get; set; }
        public string Symbol { get; set; }
        public int TradeVersion { get; set; }
        //public string Narrative { get; set; }
        public string Type { get; set; }
        public bool Completed { get; set; }
        public double ULPriceOpen { get; set; }
        public double ULPriceClose { get; set; }
        public double MinExtrinsic { get; set; }
        public int Quantity { get; set; }
        public STRATEGY Strategy { get; set; }
        public LONGSHORT LongShort { get; set; }
        public TONE Tone { get; set; }
        public bool Analyzed { get; set; }
        public bool ReplayFlag { get; set; }
        public bool Breached { get; set; }
        public double CurrentDelta { get; set; }
        public List<DateTime> Expirations { get; set; }


        public double OpenValue { get; set; }
        public double ClosedValue { get; set; }
        public double PendingClosedValue { get; set; }
        public double OpenStressDown20 { get; set; }
        public double OpenStressUp20 { get; set; }
        public double MarginRequirements { get; set; }

        public double WinPctg { get; set; }

        public Trade()
        {



        }

        public static async Task<string> GetTradeDetails(Trade tt)
        {
            string sTradeReport = "<table border=1 style='font-family:arial;font-size:14px;'><tr><th>Symbol<th>Black Box<th>Action<th>Quantity<th>Strike<th>Type<th>"
                + "Expiration<th>Price</tr>";

            sTradeReport += GetSubNarr(tt.TradesOpening, "");
            sTradeReport += GetSubNarr(tt.TradesClosing, "");
            sTradeReport += "</table>";
            return sTradeReport;
        }
        private static string GetSubNarr(List<Price> l, string sChart)
        {
            string sTradeReport = "\r\n\r\n";
            for (int i = 0; i < l.Count; i++)
            {
                Price p = l[i];
                string sRow = "";
                if (i == 0)
                {
                    sRow = p.GetNarrative(sChart);
                }
                else
                {
                    sRow = p.GetNarrative("");
                }
                sTradeReport += sRow + "\r\n";
                if (i == 0)
                    sTradeReport += "\r\n";
            }
            sTradeReport += "\r\n\r\n";

            return sTradeReport;
        }
    }
}