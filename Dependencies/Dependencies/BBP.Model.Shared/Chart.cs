using System;
using System.Collections.Generic;

namespace BBPModelShared
{

        public class BBPResult
        {
            public bool Success { get; set; }
            public string Error { get; set; }
            public BBPResult()
            {
                Success = false;
                Error = String.Empty;
            }
        }

        public class ChartPoint
        {
            public DateTime EventDate { get; set; }
            public double XValue  { get; set; }
            public double YValue { get; set; }

            public ChartPoint()
            {
            }
        }

        public class ChartData
        {
            public List<ChartPoint> ChartPoints { get; set; }
            public string SeriesColor { get; set; }
            public int BorderWidth { get; set; }
            public DateTime StartDate { get; set; }

            public string SeriesName { get; set; }
         
            public ChartData()
            {
                ChartPoints = new List<ChartPoint>();
                SeriesName = String.Empty;
            }
        }

    

    public class BBPChart
    {
        public string Base64Image { get; set; }

        public string ChartName { get; set; }
        public List<ChartData> ChartData { get; set; }
        public double UnderlyingPrice { get; set; } = 0;
        public BBPChart()
        {
                ChartData = new List<ChartData>();
                ChartName = String.Empty;
                Base64Image = String.Empty;
        }

    }
    public class DataSearch
    {
        public string Action { get; set; } = String.Empty;
        public string Where { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;
        public string ProductID { get; set; } = String.Empty;
        public string SymbolList { get; set; } = String.Empty;
        public string StrategyID { get; set; } = String.Empty;
        public double Amount { get; set; } = 0;
        public string PrivateKey { get; set; } = String.Empty;
        public string BBPAddress { get; set; } = String.Empty;
        public string PublicKey { get; set; } = String.Empty;
        public DateTime StartDate { get; set; }

        public DataSearch()
        {

        }
    }
}
