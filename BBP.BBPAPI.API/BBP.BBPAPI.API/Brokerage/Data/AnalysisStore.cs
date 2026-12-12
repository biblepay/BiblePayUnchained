using BBPAPI;
using BBPModelShared.Quant;
using BMSCommon;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BBP.CORE.API.Brokerage.Data
{
    // The Analyzer's simulated orders, per user and underlying (brokerage.AnalysisOrder / brokerage.AnalysisLeg).
    // Every method takes the caller's user id (from the session token) and only touches that user's rows.
    // Orders with any leg past its expiration are deleted when the list is read.
    public static class AnalysisStore
    {
        public const int MaxOrdersPerUnderlying = 200;
        public const int MaxLegs = 4;

        private static readonly Regex UnderlyingPattern = new Regex(@"^[A-Z][A-Z0-9./]{0,9}$");
        private static readonly Regex SymbolPattern = new Regex(@"^[A-Z0-9 ./]{1,64}$");

        public static (List<QuantAnalysisOrder> Orders, int ExpiredRemoved) GetAll(string sUserId, string sUnderlying)
        {
            sUnderlying = CleanUnderlying(sUnderlying);
            int nExpired = RemoveExpired(sUserId, sUnderlying);

            var cmd = new SqlCommand(
                "SELECT o.Id, o.Source, o.Included, o.SortOrder, l.LegNo, l.Side, l.Quantity, l.Root, l.Expiration, l.SettlementType, " +
                "l.Strike, l.OptionType, l.Symbol, l.StreamerSymbol, l.Multiplier " +
                "FROM brokerage.AnalysisOrder o JOIN brokerage.AnalysisLeg l ON l.OrderId = o.Id " +
                "WHERE o.UserId = @u AND o.Underlying = @s ORDER BY o.SortOrder, o.Added, l.LegNo;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@s", sUnderlying);
            DataTable dt = SQLDatabase0.GetDataTable(cmd);

            var orders = new List<QuantAnalysisOrder>();
            DateTime today = TodayInNewYork();
            foreach (DataRow r in dt.Rows)
            {
                string sId = r["Id"].ToStr().ToLowerInvariant();
                var o = orders.LastOrDefault();
                if (o == null || o.Id != sId)
                {
                    o = new QuantAnalysisOrder
                    {
                        Id = sId,
                        Underlying = sUnderlying,
                        Source = r["Source"].ToStr(),
                        Included = Convert.ToBoolean(r["Included"]),
                        SortOrder = Convert.ToInt32(r["SortOrder"]),
                    };
                    orders.Add(o);
                }
                DateTime exp = Convert.ToDateTime(r["Expiration"]);
                o.Legs.Add(new QuantOrderLeg
                {
                    Side = r["Side"].ToStr(),
                    Quantity = Convert.ToInt32(r["Quantity"]),
                    Underlying = sUnderlying,
                    Root = r["Root"].ToStr(),
                    Expiration = exp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    DaysToExpiration = Math.Max(0, (int)(exp.Date - today).TotalDays),
                    SettlementType = r["SettlementType"].ToStr(),
                    Strike = Convert.ToDecimal(r["Strike"]),
                    OptionType = r["OptionType"].ToStr(),
                    Symbol = r["Symbol"].ToStr(),
                    StreamerSymbol = r["StreamerSymbol"].ToStr(),
                    Multiplier = Convert.ToInt32(r["Multiplier"]),
                });
            }
            return (orders, nExpired);
        }

        // Inserts (empty Id) or replaces an order and all its legs, in one transaction. Returns the order's id.
        public static string Save(string sUserId, QuantAnalysisOrder? order)
        {
            if (order == null) throw new AnalysisException("No order to save.");
            string sUnderlying = CleanUnderlying(order.Underlying);
            var legs = order.Legs ?? new List<QuantOrderLeg>();
            if (legs.Count < 1 || legs.Count > MaxLegs) throw new AnalysisException("An order needs 1 to " + MaxLegs + " legs.");
            DateTime today = TodayInNewYork();
            foreach (var l in legs) ValidateLeg(l, sUnderlying, today);

            Guid id;
            bool fNew = string.IsNullOrEmpty(order.Id);
            if (fNew)
            {
                if (Count(sUserId, sUnderlying) >= MaxOrdersPerUnderlying)
                    throw new AnalysisException("You can analyze up to " + MaxOrdersPerUnderlying + " orders per symbol.");
                id = Guid.NewGuid();
            }
            else
            {
                id = OwnedId(sUserId, order.Id);
            }

            var sql = new StringBuilder("SET XACT_ABORT ON; BEGIN TRAN;\n");
            var cmd = new SqlCommand();
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@s", sUnderlying);
            cmd.Parameters.AddWithValue("@inc", order.Included);
            if (fNew)
            {
                sql.Append("INSERT INTO brokerage.AnalysisOrder (Id, UserId, Underlying, Source, Included, SortOrder) ")
                   .Append("SELECT @id, @u, @s, N'SIM', @inc, ISNULL(MAX(SortOrder), -1) + 1 FROM brokerage.AnalysisOrder WHERE UserId = @u AND Underlying = @s;\n");
            }
            else
            {
                sql.Append("UPDATE brokerage.AnalysisOrder SET Included = @inc, Updated = SYSUTCDATETIME() WHERE Id = @id AND UserId = @u;\n")
                   .Append("DELETE FROM brokerage.AnalysisLeg WHERE OrderId = @id;\n");
            }
            for (int i = 0; i < legs.Count; i++)
            {
                var l = legs[i];
                string p = "@l" + i;
                sql.Append("INSERT INTO brokerage.AnalysisLeg (OrderId, LegNo, Side, Quantity, Root, Expiration, SettlementType, Strike, OptionType, Symbol, StreamerSymbol, Multiplier) VALUES (")
                   .Append("@id, " + i + ", " + p + "side, " + p + "qty, " + p + "root, " + p + "exp, " + p + "set, " + p + "k, " + p + "type, " + p + "sym, " + p + "str, " + p + "mult);\n");
                cmd.Parameters.AddWithValue(p + "side", l.Side);
                cmd.Parameters.AddWithValue(p + "qty", l.Quantity);
                cmd.Parameters.AddWithValue(p + "root", l.Root);
                cmd.Parameters.AddWithValue(p + "exp", ParseExpiration(l.Expiration));
                cmd.Parameters.AddWithValue(p + "set", (l.SettlementType ?? "").Length > 10 ? "" : (l.SettlementType ?? ""));
                cmd.Parameters.AddWithValue(p + "k", l.Strike);
                cmd.Parameters.AddWithValue(p + "type", l.OptionType);
                cmd.Parameters.AddWithValue(p + "sym", l.Symbol);
                cmd.Parameters.AddWithValue(p + "str", l.StreamerSymbol);
                cmd.Parameters.AddWithValue(p + "mult", l.Multiplier);
            }
            sql.Append("COMMIT;");
            cmd.CommandText = sql.ToString();
            Exec(cmd);
            return id.ToString();
        }

        public static void Delete(string sUserId, string sOrderId)
        {
            Guid id = OwnedId(sUserId, sOrderId);
            var cmd = new SqlCommand("DELETE FROM brokerage.AnalysisOrder WHERE Id = @id AND UserId = @u;");   // legs cascade
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            Exec(cmd);
        }

        // ---------------- helpers ----------------

        private static int RemoveExpired(string sUserId, string sUnderlying)
        {
            const string sWhere = "WHERE o.UserId = @u AND o.Underlying = @s AND EXISTS " +
                "(SELECT 1 FROM brokerage.AnalysisLeg l WHERE l.OrderId = o.Id AND l.Expiration < @today)";
            var count = new SqlCommand("SELECT COUNT(*) ct FROM brokerage.AnalysisOrder o " + sWhere + ";");
            AddExpiredParams(count, sUserId, sUnderlying);
            BrokerageDb.EnsureSchema();
            int n = (int)SQLDatabase0.GetScalarDouble(count, "ct");
            if (n == 0) return 0;
            var del = new SqlCommand("DELETE o FROM brokerage.AnalysisOrder o " + sWhere + ";");
            AddExpiredParams(del, sUserId, sUnderlying);
            Exec(del);
            return n;
        }

        private static void AddExpiredParams(SqlCommand cmd, string sUserId, string sUnderlying)
        {
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@s", sUnderlying);
            cmd.Parameters.Add("@today", SqlDbType.Date).Value = TodayInNewYork();
        }

        private static int Count(string sUserId, string sUnderlying)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT COUNT(*) ct FROM brokerage.AnalysisOrder WHERE UserId = @u AND Underlying = @s;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@s", sUnderlying);
            return (int)SQLDatabase0.GetScalarDouble(cmd, "ct");
        }

        private static void ValidateLeg(QuantOrderLeg l, string sUnderlying, DateTime today)
        {
            if (l == null) throw new AnalysisException("Empty leg.");
            if (l.Side != QuantOrderLeg.Buy && l.Side != QuantOrderLeg.Sell) throw new AnalysisException("Each leg must be BUY or SELL.");
            if (l.OptionType != QuantOrderLeg.Call && l.OptionType != QuantOrderLeg.Put) throw new AnalysisException("Each leg must be a CALL or a PUT.");
            if (l.Quantity < 1 || l.Quantity > 9999) throw new AnalysisException("Leg quantities must be 1 to 9999.");
            if (l.Strike <= 0 || l.Strike > 1000000) throw new AnalysisException("Invalid strike.");
            if (l.Multiplier < 1 || l.Multiplier > 10000) throw new AnalysisException("Invalid multiplier.");
            if (!string.Equals(l.Underlying, sUnderlying, StringComparison.Ordinal)) throw new AnalysisException("All legs must be on " + sUnderlying + ".");
            if (!SymbolPattern.IsMatch(l.Root ?? "") || !SymbolPattern.IsMatch(l.Symbol ?? "") || !SymbolPattern.IsMatch(l.StreamerSymbol ?? ""))
                throw new AnalysisException("Invalid option symbol.");
            if (ParseExpiration(l.Expiration) < today) throw new AnalysisException("That option has already expired.");
        }

        private static DateTime ParseExpiration(string? s)
        {
            if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d.Date;
            throw new AnalysisException("Invalid expiration date.");
        }

        private static string CleanUnderlying(string? s)
        {
            s = (s ?? "").Trim().ToUpperInvariant();
            if (!UnderlyingPattern.IsMatch(s)) throw new AnalysisException("Please pick a symbol.");
            return s;
        }

        public static DateTime TodayInNewYork() =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, QuantOptionPricing.Eastern).Date;

        private static Guid OwnedId(string sUserId, string? sOrderId)
        {
            if (!Guid.TryParse(sOrderId, out Guid id)) throw new AnalysisException("Order not found.");
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT COUNT(*) ct FROM brokerage.AnalysisOrder WHERE Id = @id AND UserId = @u;");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            if (SQLDatabase0.GetScalarDouble(cmd, "ct") < 1) throw new AnalysisException("Order not found (it may have expired).");
            return id;
        }

        private static void Exec(SqlCommand cmd)
        {
            BrokerageDb.EnsureSchema();
            SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
        }
    }

    public class AnalysisException : Exception
    {
        public AnalysisException(string sMessage) : base(sMessage) { }
    }
}
