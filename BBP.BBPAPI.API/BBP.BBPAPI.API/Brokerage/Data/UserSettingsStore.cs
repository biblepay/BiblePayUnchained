using BBP.CORE.API.Brokerage.TastyTrade;
using BBPAPI;
using BBPModelShared.Quant;
using BMSCommon;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.Data
{
    // Per-user Quant settings (brokerage.UserSetting, one row per setting). Missing rows give the defaults.
    public static class UserSettingsStore
    {
        private const string MaxCap = "OrderMaxCapPercent";
        private const string Step = "OrderStepPercent";
        private const string Interval = "OrderStepIntervalSeconds";
        private const string ShowNetLiq = "ShowNetLiquidation";       // Summary tab: 1 = show, missing / 0 = hidden
        private const string ShowOptionBp = "ShowOptionBuyingPower";
        private const string ProfitDollars = "ProfitAlertDollars";          // Summary tab profit alert (0 = off)
        private const string ProfitPercent = "ProfitAlertPercent";
        private const string JumpDollars = "ProfitJumpDollars";
        private const string JumpMinutes = "ProfitJumpMinutes";

        public static QuantUserSettings Get(string sUserId)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT Name, Value FROM brokerage.UserSetting WHERE UserId = @u;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            var s = new QuantUserSettings();
            foreach (DataRow r in dt.Rows)
            {
                if (!decimal.TryParse(r["Value"].ToStr(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d)) continue;
                string sName = r["Name"].ToStr();
                if (sName == MaxCap) s.OrderMaxCapPercent = d;
                else if (sName == Step) s.OrderStepPercent = d;
                else if (sName == Interval) s.OrderStepIntervalSeconds = (int)d;
                else if (sName == ShowNetLiq) s.ShowNetLiquidation = d == 1;
                else if (sName == ShowOptionBp) s.ShowOptionBuyingPower = d == 1;
                else if (sName == ProfitDollars) s.ProfitAlertDollars = d;
                else if (sName == ProfitPercent) s.ProfitAlertPercent = d;
                else if (sName == JumpDollars) s.ProfitJumpDollars = d;
                else if (sName == JumpMinutes) s.ProfitJumpMinutes = (int)d;
            }
            return s;
        }

        public static QuantUserSettings Save(string sUserId, QuantUserSettings? s)
        {
            if (s == null) throw new OrderException("No settings to save.");
            if (s.OrderMaxCapPercent < 1m || s.OrderMaxCapPercent > 500m) throw new OrderException("The max cap must be 1% to 500%.");
            if (s.OrderStepPercent < 0.1m || s.OrderStepPercent > 10m) throw new OrderException("The price step must be 0.1% to 10%.");
            if (s.OrderStepIntervalSeconds < 10 || s.OrderStepIntervalSeconds > 3600) throw new OrderException("The pause between steps must be 10 to 3600 seconds.");
            Put(sUserId, MaxCap, Math.Round(s.OrderMaxCapPercent, 1));
            Put(sUserId, Step, Math.Round(s.OrderStepPercent, 1));
            Put(sUserId, Interval, s.OrderStepIntervalSeconds);
            if (s.ProfitAlertDollars < 0 || s.ProfitAlertDollars > 100000000m) throw new OrderException("The profit alert must be $0 (off) to $100,000,000.");
            if (s.ProfitAlertPercent < 0 || s.ProfitAlertPercent > 10000m) throw new OrderException("The profit alert % must be 0 (off) to 10,000%.");
            if (s.ProfitJumpDollars < 0 || s.ProfitJumpDollars > 100000000m) throw new OrderException("The profit jump must be $0 (off) to $100,000,000.");
            if (s.ProfitJumpMinutes < 1 || s.ProfitJumpMinutes > 390) throw new OrderException("The profit jump window must be 1 to 390 minutes.");
            Put(sUserId, ProfitDollars, Math.Round(s.ProfitAlertDollars, 2));
            Put(sUserId, ProfitPercent, Math.Round(s.ProfitAlertPercent, 1));
            Put(sUserId, JumpDollars, Math.Round(s.ProfitJumpDollars, 2));
            Put(sUserId, JumpMinutes, s.ProfitJumpMinutes);
            Put(sUserId, ShowNetLiq, s.ShowNetLiquidation ? 1 : 0);
            Put(sUserId, ShowOptionBp, s.ShowOptionBuyingPower ? 1 : 0);
            return Get(sUserId);
        }

        // ---- Scan tab: the list and filters, one row holding JSON ----

        private const string Scan = "ScanSettings";
        private const string CalendarWatch = "CalendarWatchlistEarnings";

        // Calendar tab: also show earnings for the symbols in the user's watchlists (off unless saved on).
        public static bool GetCalendarWatchlists(string sUserId)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT Value FROM brokerage.UserSetting WHERE UserId = @u AND Name = @n;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@n", CalendarWatch);
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            return dt.Rows.Count > 0 && dt.Rows[0]["Value"].ToStr() == "1";
        }

        public static void SaveCalendarWatchlists(string sUserId, bool fOn)
        {
            BrokerageDb.EnsureSchema();
            PutText(sUserId, CalendarWatch, fOn ? "1" : "0");
        }

        public static QuantScanSettings GetScan(string sUserId)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT Value FROM brokerage.UserSetting WHERE UserId = @u AND Name = @n;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@n", Scan);
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            if (dt.Rows.Count == 0) return new QuantScanSettings();
            try
            {
                var s = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantScanSettings>(dt.Rows[0]["Value"].ToStr()) ?? new QuantScanSettings();
                s.Error = "";
                return s;
            }
            catch (Exception)
            {
                return new QuantScanSettings();   // unreadable: the defaults
            }
        }

        public static QuantScanSettings SaveScan(string sUserId, QuantScanSettings? s)
        {
            if (s == null) throw new OrderException("No settings to save.");
            var clean = new QuantScanSettings
            {
                Universe = Cut(s.Universe, 120),
                IvRankMin = Math.Clamp(s.IvRankMin, 0, 100),
                IvPercentileMin = Math.Clamp(s.IvPercentileMin, 0, 100),
                LiquidityMin = Math.Clamp(s.LiquidityMin, 0, 4),
                Term = Math.Clamp(s.Term, 0, 2),
                IvAboveHv = s.IvAboveHv,
                NoEarnings = s.NoEarnings,
                EarningsDays = Math.Clamp(s.EarningsDays, 1, 365),
                Find = Cut(s.Find, 30),
                SortColumn = Cut(s.SortColumn, 30),
                SortDescending = s.SortDescending,
                ScanType = Math.Clamp(s.ScanType, 0, 2),
                CanslimUniverse = Cut(s.CanslimUniverse, 120),
                CanslimEpsQ = Math.Clamp(s.CanslimEpsQ, 0, 10000),
                CanslimSalesQ = Math.Clamp(s.CanslimSalesQ, 0, 10000),
                CanslimEpsY = Math.Clamp(s.CanslimEpsY, 0, 10000),
                CanslimRoe = Math.Clamp(s.CanslimRoe, 0, 1000),
                CanslimUsOnly = s.CanslimUsOnly,
                CanslimAvgVolK = Math.Clamp(s.CanslimAvgVolK, 0, 1000000),
                CanslimNearHigh = Math.Clamp(s.CanslimNearHigh, 0, 100),
                ParityIncludeEasy = s.ParityIncludeEasy,
                ParityGapMin = Math.Clamp(s.ParityGapMin, 0, 1000),
                ParityExecutableOnly = s.ParityExecutableOnly,
                ParityPriceMin = Math.Clamp(s.ParityPriceMin, 0, 10000),
                ParityMaxRange = Math.Clamp(s.ParityMaxRange, 0, 10000),
            };
            PutText(sUserId, Scan, Newtonsoft.Json.JsonConvert.SerializeObject(clean));
            return GetScan(sUserId);
        }

        private static string Cut(string? s, int n)
        {
            s = (s ?? "").Trim();
            return s.Length > n ? s.Substring(0, n) : s;
        }

        private static void Put(string sUserId, string sName, decimal d) =>
            PutText(sUserId, sName, d.ToString(CultureInfo.InvariantCulture));

        private static void PutText(string sUserId, string sName, string sValue)
        {
            var cmd = new SqlCommand(
                "MERGE brokerage.UserSetting AS t USING (SELECT @u AS UserId, @n AS Name) AS s ON t.UserId = s.UserId AND t.Name = s.Name " +
                "WHEN MATCHED THEN UPDATE SET Value = @v, Updated = SYSUTCDATETIME() " +
                "WHEN NOT MATCHED THEN INSERT (UserId, Name, Value) VALUES (@u, @n, @v);");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@n", sName);
            cmd.Parameters.AddWithValue("@v", sValue);
            BrokerageDb.EnsureSchema();
            SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
        }
    }
}
