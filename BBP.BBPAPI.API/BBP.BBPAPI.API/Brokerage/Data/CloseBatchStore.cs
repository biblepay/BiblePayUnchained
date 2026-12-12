using BBP.CORE.API.Brokerage.TastyTrade;
using BBPAPI;
using BMSCommon;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.Data
{
    // brokerage.CloseBatch: the trades each Get Me Out run sent (see QuantCloseBatchRequest).
    public static class CloseBatchStore
    {
        public class Row
        {
            public Guid BatchId;
            public Guid OrderId;
            public string Underlying = "";
            public int Seq;
            public decimal MidAtSend;
            public decimal? NaturalAtSend;
            public int Multiplier;
            public decimal? FillPrice;
            public DateTime Created;
        }

        public static void Insert(string sUserId, Guid batchId, string sUnderlying, int nSeq, Guid orderId, decimal dMid, decimal? dNatural, int nMultiplier)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand(
                "IF NOT EXISTS (SELECT 1 FROM brokerage.CloseBatch WHERE BatchId = @b AND OrderId = @o) " +
                "INSERT INTO brokerage.CloseBatch (BatchId, OrderId, UserId, Underlying, Seq, MidAtSend, NaturalAtSend, Multiplier) " +
                "VALUES (@b, @o, @u, @s, @n, @m, @nat, @mult);");
            cmd.Parameters.AddWithValue("@b", batchId);
            cmd.Parameters.AddWithValue("@o", orderId);
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@s", sUnderlying);
            cmd.Parameters.AddWithValue("@n", nSeq);
            cmd.Parameters.AddWithValue("@m", dMid);
            cmd.Parameters.AddWithValue("@nat", (object?)dNatural ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@mult", nMultiplier);
            SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
        }

        public static void SetFillPrice(Guid batchId, Guid orderId, decimal dFill)
        {
            var cmd = new SqlCommand("UPDATE brokerage.CloseBatch SET FillPrice = @f WHERE BatchId = @b AND OrderId = @o;");
            cmd.Parameters.AddWithValue("@f", dFill);
            cmd.Parameters.AddWithValue("@b", batchId);
            cmd.Parameters.AddWithValue("@o", orderId);
            SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
        }

        // One run's trades (only the user's own), in the order they were sent.
        public static List<Row> Get(string sUserId, Guid batchId)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT * FROM brokerage.CloseBatch WHERE UserId = @u AND BatchId = @b ORDER BY Seq;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@b", batchId);
            return SQLDatabase0.GetDataTable(cmd).Rows.Cast<DataRow>().Select(ToRow).ToList();
        }

        // The user's latest runs, newest first: (batch, underlying, created, orders).
        public static List<(Guid BatchId, string Underlying, DateTime Created, int Orders)> Recent(string sUserId, int nMax)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand(
                "SELECT TOP (@n) BatchId, MAX(Underlying) AS Underlying, MIN(Created) AS Created, COUNT(*) AS Orders " +
                "FROM brokerage.CloseBatch WHERE UserId = @u GROUP BY BatchId ORDER BY MIN(Created) DESC;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@n", nMax);
            return SQLDatabase0.GetDataTable(cmd).Rows.Cast<DataRow>()
                .Select(r => ((Guid)r["BatchId"], r["Underlying"].ToStr(), DateTime.SpecifyKind((DateTime)r["Created"], DateTimeKind.Utc), Convert.ToInt32(r["Orders"])))
                .ToList();
        }

        private static Row ToRow(DataRow r) => new Row
        {
            BatchId = (Guid)r["BatchId"],
            OrderId = (Guid)r["OrderId"],
            Underlying = r["Underlying"].ToStr(),
            Seq = Convert.ToInt32(r["Seq"]),
            MidAtSend = Convert.ToDecimal(r["MidAtSend"], CultureInfo.InvariantCulture),
            NaturalAtSend = r["NaturalAtSend"] == DBNull.Value ? null : Convert.ToDecimal(r["NaturalAtSend"], CultureInfo.InvariantCulture),
            Multiplier = Convert.ToInt32(r["Multiplier"]),
            FillPrice = r["FillPrice"] == DBNull.Value ? null : Convert.ToDecimal(r["FillPrice"], CultureInfo.InvariantCulture),
            Created = DateTime.SpecifyKind((DateTime)r["Created"], DateTimeKind.Utc),
        };
    }
}
