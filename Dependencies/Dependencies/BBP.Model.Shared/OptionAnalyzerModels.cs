using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Text;
using System.Threading.Tasks;

namespace BBPModelShared.Analysis
{
    public class Helper
    {
        public static string GetOpraCode(string sSymbol, DateTime dtExp, string sType, double nStrike)
        {
            //"AAPL  221118C00155000",
            string sExp = dtExp.ToString("yyMMdd");
            string sMySymbol = sSymbol.PadRight(6, ' ');
            int nPreStrike = (int)(Math.Round(nStrike * 1000, 0));
            string sStrike = "00000000" + nPreStrike.ToString();
            string sOpra = sMySymbol + sExp + sType + sStrike.Substring(sStrike.Length - 8, 8);
            return sOpra;
        }
        public static string GetSymbolFromOpra(string sOpra)
        {
            string sSymbol = sOpra.Substring(0, 6).Trim();
            return sSymbol;
        }
        public static DateTime GetExpirationFromOpra(string sOpra)
        {
            string sPiece = sOpra.Substring(6, 6);
            string sNewDate = sPiece.Substring(2, 2) + "/" + sPiece.Substring(4, 2) + "/" + sPiece.Substring(0, 2);
            DateTime dtExp = Convert.ToDateTime(sNewDate);
            return dtExp;
        }
        public static string GetTypeFromOpra(string sOpra)
        {
            string sType = sOpra.Substring(12, 1).Trim();
            return sType;
        }
        public static double GetStrikeFromOpra(string sOpra)
        {
            if (sOpra.Length < 13)
            {
                return 0;
            }
            string sStrike = sOpra.Substring(13, 8);
            double nStrike = Convert.ToDouble(sStrike) / 1000;
            return nStrike;
        }
    }
    public class AnalysisPosition
    {
        public List<PriceB> Legs { get; set; }  = new List<PriceB>();
        public string Symbol { get; set; } = String.Empty;
        public string id { get; set; } = String.Empty;
        public string Strategy { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;
        public int Enabled { get; set; } = 0;
        public Double ulPrice { get; set; } = 0;
        public double submitPrice { get; set; } = 0;
        public double markPrice { get; set; } = 0;
    }
    public class PriceB
    {
        public double Quantity { get; set; } = 0;
        public double MidPrice { get; set; } = 0;
        public string Symbol { get; set; } = String.Empty;
        public string Type { get; set; } = String.Empty;
        public double Strike { get; set; } = 0;
        public DateTime Expiration { get; set; } = DateTime.MinValue;
        public DateTime DataDate { get; set; } = DateTime.MinValue;
        public double UnderlyingPrice { get; set; } = 0;
        public double RiskFreeRate { get; set; } = 0;
        public double Volatility { get; set; } = 0;
        public double DividendYield { get; set; } = 0;
        public bool European { get; set; } = false;
        public double Delta { get; set; } = 0;
        public double Theta { get; set; } = 0;
        public double Gamma { get; set; } = 0;
        public double Vega { get; set; } = 0;
        public double DaysLeft { get; set; } = 0;
        public double MidPriceClose { get; set; } = 0;
        public int Enabled { get; set; } = 0;
        public string GetOpra()
        {
            string sOpra = Helper.GetOpraCode(this.Symbol, this.Expiration, this.Type, this.Strike);
            return sOpra;
        }
        public double GetExtrinsic()
        {
            double nExtrinsic = 0;

            if (this.Type == "C")
            {
                nExtrinsic = MidPrice - (UnderlyingPrice - Strike);
                if (Strike > UnderlyingPrice)
                {
                    nExtrinsic = MidPrice;
                }
            }
            else
            {
                nExtrinsic = MidPrice - (Strike - UnderlyingPrice);
                if (Strike < UnderlyingPrice)
                {
                    nExtrinsic = MidPrice;
                }
            }
            return nExtrinsic;
        }

        public double GetIntrinsic()
        {
            double nIntrinsic = 0;

            if (Type == "C")
            {
                nIntrinsic = UnderlyingPrice - Strike;

                if (Strike > UnderlyingPrice)
                {
                    nIntrinsic = 0;
                }
            }
            else
            {
                nIntrinsic = Strike - UnderlyingPrice;
                if (Strike < UnderlyingPrice)
                {
                    nIntrinsic = 0;
                }
            }
            return nIntrinsic;
        }
    }
}
