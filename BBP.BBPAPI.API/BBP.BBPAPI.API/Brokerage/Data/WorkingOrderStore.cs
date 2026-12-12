using BBPAPI;
using BBPModelShared.Quant;
using BMSCommon;
using System.Data;
using System.Data.SqlClient;

namespace BBP.CORE.API.Brokerage.Data
{
    // Real orders per user (brokerage.WorkingOrder) and everything done to them (brokerage.WorkingOrderEvent).
    // One row per trade: its Id (a GUID) never changes, BrokerOrderId follows the replacements.
    public static class WorkingOrderStore
    {
        private const string Columns =
            "Id, UserId, Account, BrokerOrderId, Underlying, SpreadName, Quantity, LimitPrice, PriceEffect, TimeInForce, " +
            "Status, Working, FilledQuantity, ReplaceCount, Source, Message, LegsJson, Placed, Updated";
        private const string ReadColumns = Columns + ", Algo, AlgoParams";

        public static bool Exists(Guid id)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT COUNT(*) ct FROM brokerage.WorkingOrder WHERE Id = @id;");
            cmd.Parameters.AddWithValue("@id", id);
            return SQLDatabase0.GetScalarDouble(cmd, "ct") > 0;
        }

        public static void Insert(string sUserId, QuantWorkingOrder w, string sAction)
        {
            var cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN;\n" +
                "INSERT INTO brokerage.WorkingOrder (" + Columns + ") VALUES (@id, @u, @acct, @bid, @und, @spread, @qty, @px, @eff, @tif, " +
                "@status, @working, @filled, @repl, @src, @msg, @legs, @placed, SYSUTCDATETIME());\n" +
                "INSERT INTO brokerage.WorkingOrderEvent (OrderId, Action, BrokerOrderId, Price, Status, Message) VALUES (@id, @action, @bid, @px, @status, @msg);\n" +
                "COMMIT;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@acct", w.Account);
            cmd.Parameters.AddWithValue("@und", w.Underlying);
            cmd.Parameters.AddWithValue("@spread", Cap(w.SpreadName, 40));
            cmd.Parameters.AddWithValue("@qty", w.Quantity);
            cmd.Parameters.AddWithValue("@eff", w.PriceEffect);
            cmd.Parameters.AddWithValue("@tif", Cap(w.TimeInForce, 10));
            cmd.Parameters.AddWithValue("@src", w.Source);
            cmd.Parameters.AddWithValue("@legs", Newtonsoft.Json.JsonConvert.SerializeObject(w.Legs));
            cmd.Parameters.AddWithValue("@placed", w.Placed == DateTime.MinValue ? DateTime.UtcNow : w.Placed);
            AddCommon(cmd, w, sAction);
            Exec(cmd);
        }

        // Saves the mutable fields (broker id, price, status, fills, message) and logs the action.
        public static void Update(QuantWorkingOrder w, string sAction)
        {
            var cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN;\n" +
                "UPDATE brokerage.WorkingOrder SET BrokerOrderId = @bid, LimitPrice = @px, Status = @status, Working = @working, " +
                "FilledQuantity = @filled, ReplaceCount = @repl, Message = @msg, Updated = SYSUTCDATETIME() WHERE Id = @id;\n" +
                "INSERT INTO brokerage.WorkingOrderEvent (OrderId, Action, BrokerOrderId, Price, Status, Message) VALUES (@id, @action, @bid, @px, @status, @msg);\n" +
                "COMMIT;");
            AddCommon(cmd, w, sAction);
            Exec(cmd);
        }

        // Saves the auto-work state: Algo = its name while active (NULL when off), AlgoParams = the settings and
        // progress as JSON (kept after it stops, for the stop reason). sAction / sNote go to the history.
        public static void SaveAutoWork(QuantWorkingOrder w, string sAction, string sNote)
        {
            var a = w.AutoWork;
            var cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN;\n" +
                "UPDATE brokerage.WorkingOrder SET Algo = @algo, AlgoParams = @params, Updated = SYSUTCDATETIME() WHERE Id = @id;\n" +
                (sAction != "" ? "INSERT INTO brokerage.WorkingOrderEvent (OrderId, Action, BrokerOrderId, Price, Status, Message) VALUES (@id, @action, @bid, @px, @status, @msg);\n" : "") +
                "COMMIT;");
            cmd.Parameters.AddWithValue("@id", Guid.Parse(w.Id));
            cmd.Parameters.AddWithValue("@algo", a != null && a.Active ? (object)a.Algo : DBNull.Value);
            cmd.Parameters.AddWithValue("@params", a != null ? (object)Newtonsoft.Json.JsonConvert.SerializeObject(a) : DBNull.Value);
            cmd.Parameters.AddWithValue("@action", sAction);
            cmd.Parameters.AddWithValue("@bid", w.BrokerOrderId ?? "");
            cmd.Parameters.AddWithValue("@px", w.LimitPrice);
            cmd.Parameters.AddWithValue("@status", Cap(w.Status, 30));
            cmd.Parameters.AddWithValue("@msg", Cap(sNote, 500));
            Exec(cmd);
        }

        // Every user's trades with auto-work on that are still working.
        public static List<(QuantWorkingOrder Order, string UserId)> AutoWorking()
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT UserId, " + ReadColumns + " FROM brokerage.WorkingOrder WHERE Algo IS NOT NULL AND Working = 1;");
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            return dt.Rows.Cast<DataRow>().Select(r => (ToOrder(r), r["UserId"].ToStr())).ToList();
        }

        // An attempt that failed at the broker: logged, the order itself unchanged.
        public static void LogError(Guid id, string sBrokerOrderId, decimal? price, string sMessage)
        {
            var cmd = new SqlCommand("INSERT INTO brokerage.WorkingOrderEvent (OrderId, Action, BrokerOrderId, Price, Message) VALUES (@id, N'ERROR', @bid, @px, @msg);");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@bid", sBrokerOrderId ?? "");
            cmd.Parameters.AddWithValue("@px", (object?)price ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@msg", Cap(sMessage, 500));
            Exec(cmd);
        }

        // The user's trade, or null.
        public static QuantWorkingOrder? Get(string sUserId, string? sId)
        {
            if (!Guid.TryParse(sId, out Guid id)) return null;
            var cmd = new SqlCommand("SELECT " + ReadColumns + " FROM brokerage.WorkingOrder WHERE Id = @id AND UserId = @u;");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            return Read(cmd).FirstOrDefault();
        }

        // Which trade (any user) holds this broker order, or null.
        public static (QuantWorkingOrder Order, string UserId)? FindByBroker(string sAccount, string sBrokerOrderId)
        {
            var cmd = new SqlCommand("SELECT " + ReadColumns + " FROM brokerage.WorkingOrder WHERE Account = @a AND BrokerOrderId = @b;");
            cmd.Parameters.AddWithValue("@a", sAccount);
            cmd.Parameters.AddWithValue("@b", sBrokerOrderId);
            BrokerageDb.EnsureSchema();
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            if (dt.Rows.Count == 0) return null;
            return (ToOrder(dt.Rows[0]), dt.Rows[0]["UserId"].ToStr());
        }

        // Still working, or changed since dtSince (UTC): newest first.
        public static List<QuantWorkingOrder> Recent(string sUserId, DateTime dtSince)
        {
            var cmd = new SqlCommand("SELECT " + ReadColumns + " FROM brokerage.WorkingOrder WHERE UserId = @u AND (Working = 1 OR Updated >= @since) ORDER BY Placed DESC;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.Add("@since", SqlDbType.DateTime2).Value = dtSince;
            return Read(cmd);
        }

        // ---------------- helpers ----------------

        private static void AddCommon(SqlCommand cmd, QuantWorkingOrder w, string sAction)
        {
            cmd.Parameters.AddWithValue("@id", Guid.Parse(w.Id));
            cmd.Parameters.AddWithValue("@bid", w.BrokerOrderId ?? "");
            cmd.Parameters.AddWithValue("@px", w.LimitPrice);
            cmd.Parameters.AddWithValue("@status", Cap(w.Status, 30));
            cmd.Parameters.AddWithValue("@working", w.Working);
            cmd.Parameters.AddWithValue("@filled", w.FilledQuantity);
            cmd.Parameters.AddWithValue("@repl", w.ReplaceCount);
            cmd.Parameters.AddWithValue("@msg", Cap(w.Message, 500));
            cmd.Parameters.AddWithValue("@action", sAction);
        }

        private static List<QuantWorkingOrder> Read(SqlCommand cmd)
        {
            BrokerageDb.EnsureSchema();
            DataTable dt = SQLDatabase0.GetDataTable(cmd);
            return dt.Rows.Cast<DataRow>().Select(ToOrder).ToList();
        }

        private static QuantWorkingOrder ToOrder(DataRow r)
        {
            return new QuantWorkingOrder
            {
                Id = r["Id"].ToStr().ToLowerInvariant(),
                Account = r["Account"].ToStr(),
                BrokerOrderId = r["BrokerOrderId"].ToStr(),
                Underlying = r["Underlying"].ToStr(),
                SpreadName = r["SpreadName"].ToStr(),
                Quantity = Convert.ToInt32(r["Quantity"]),
                LimitPrice = Convert.ToDecimal(r["LimitPrice"]),
                PriceEffect = r["PriceEffect"].ToStr(),
                TimeInForce = r["TimeInForce"].ToStr(),
                Status = r["Status"].ToStr(),
                Working = Convert.ToBoolean(r["Working"]),
                FilledQuantity = Convert.ToInt32(r["FilledQuantity"]),
                ReplaceCount = Convert.ToInt32(r["ReplaceCount"]),
                Source = r["Source"].ToStr(),
                Message = r["Message"].ToStr(),
                Legs = Newtonsoft.Json.JsonConvert.DeserializeObject<List<QuantOrderLeg>>(r["LegsJson"].ToStr()) ?? new List<QuantOrderLeg>(),
                Placed = DateTime.SpecifyKind(Convert.ToDateTime(r["Placed"]), DateTimeKind.Utc),
                Updated = DateTime.SpecifyKind(Convert.ToDateTime(r["Updated"]), DateTimeKind.Utc),
                AutoWork = r["AlgoParams"] == DBNull.Value ? null
                    : Newtonsoft.Json.JsonConvert.DeserializeObject<QuantAutoWork>(r["AlgoParams"].ToStr()),
            };
        }

        private static string Cap(string? s, int n)
        {
            s ??= "";
            return s.Length > n ? s.Substring(0, n) : s;
        }

        private static void Exec(SqlCommand cmd)
        {
            BrokerageDb.EnsureSchema();
            SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
        }
    }
}
