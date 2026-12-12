using BBPAPI;
using BBPModelShared.Quant;
using BMSCommon;
using System.Data;
using System.Data.SqlClient;

namespace BBP.CORE.API.Brokerage.Data
{
    // Per-user watchlists in brokerage.Watchlist / brokerage.WatchlistSymbol.
    // Every method takes the caller's user id (from the session token) and only touches that user's rows.
    // Failures a user should see (bad name, duplicate, limits) are thrown as WatchlistException.
    public static class WatchlistStore
    {
        public const int MaxLists = 20;
        public const int MaxSymbolsPerList = 100;
        public const int MaxNameLength = 60;
        public static readonly string[] DefaultSymbols = { "SPY", "QQQ", "IWM", "AAPL", "MSFT", "NVDA", "AMZN", "META", "GOOGL", "TSLA" };

        public static List<QuantWatchlist> GetAll(string sUserId)
        {
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand(
                "SELECT w.Id, w.Name, w.SortOrder, s.Symbol FROM brokerage.Watchlist w " +
                "LEFT JOIN brokerage.WatchlistSymbol s ON s.WatchlistId = w.Id " +
                "WHERE w.UserId = @u ORDER BY w.SortOrder, w.Name, s.SortOrder, s.Symbol;");
            cmd.Parameters.AddWithValue("@u", sUserId);
            DataTable dt = SQLDatabase0.GetDataTable(cmd);

            var lists = new List<QuantWatchlist>();
            foreach (DataRow r in dt.Rows)
            {
                string sId = r["Id"].ToStr().ToLowerInvariant();
                var w = lists.LastOrDefault();
                if (w == null || w.Id != sId)
                {
                    w = new QuantWatchlist { Id = sId, Name = r["Name"].ToStr(), SortOrder = (int)r["SortOrder"] };
                    lists.Add(w);
                }
                string sSym = r["Symbol"].ToStr();
                if (sSym != "") w.Symbols.Add(sSym);
            }
            return lists;
        }

        // A new user starts with one list, so the page is never empty.
        public static List<QuantWatchlist> GetAllOrCreateDefault(string sUserId)
        {
            var lists = GetAll(sUserId);
            if (lists.Count > 0) return lists;
            string sId = Create(sUserId, "Default");
            int n = 0;
            foreach (string s in DefaultSymbols) InsertSymbol(sId, s, n++);
            return GetAll(sUserId);
        }

        public static string Create(string sUserId, string sName)
        {
            sName = CleanName(sName);
            var lists = GetAll(sUserId);
            if (lists.Count >= MaxLists) throw new WatchlistException("You can have up to " + MaxLists + " watchlists.");
            if (lists.Any(l => string.Equals(l.Name, sName, StringComparison.OrdinalIgnoreCase)))
                throw new WatchlistException("You already have a watchlist named '" + sName + "'.");

            Guid id = Guid.NewGuid();
            var cmd = new SqlCommand("INSERT INTO brokerage.Watchlist (Id, UserId, Name, SortOrder) VALUES (@id, @u, @n, @o);");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            cmd.Parameters.AddWithValue("@n", sName);
            cmd.Parameters.AddWithValue("@o", lists.Count == 0 ? 0 : lists.Max(l => l.SortOrder) + 1);
            Exec(cmd);
            return id.ToString();
        }

        public static void Rename(string sUserId, string sWatchlistId, string sName)
        {
            sName = CleanName(sName);
            Guid id = OwnedId(sUserId, sWatchlistId);
            if (GetAll(sUserId).Any(l => l.Id != id.ToString() && string.Equals(l.Name, sName, StringComparison.OrdinalIgnoreCase)))
                throw new WatchlistException("You already have a watchlist named '" + sName + "'.");
            var cmd = new SqlCommand("UPDATE brokerage.Watchlist SET Name = @n, Updated = SYSUTCDATETIME() WHERE Id = @id AND UserId = @u;");
            cmd.Parameters.AddWithValue("@n", sName);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            Exec(cmd);
        }

        public static void Delete(string sUserId, string sWatchlistId)
        {
            Guid id = OwnedId(sUserId, sWatchlistId);
            var cmd = new SqlCommand("DELETE FROM brokerage.Watchlist WHERE Id = @id AND UserId = @u;");   // symbols cascade
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            Exec(cmd);
        }

        public static void AddSymbol(string sUserId, string sWatchlistId, string sSymbol)
        {
            Guid id = OwnedId(sUserId, sWatchlistId);
            var list = GetAll(sUserId).First(l => l.Id == id.ToString());
            if (list.Symbols.Contains(sSymbol)) throw new WatchlistException(sSymbol + " is already in this watchlist.");
            if (list.Symbols.Count >= MaxSymbolsPerList) throw new WatchlistException("A watchlist can hold up to " + MaxSymbolsPerList + " symbols.");
            InsertSymbol(id.ToString(), sSymbol, list.Symbols.Count);
            Touch(id);
        }

        public static void RemoveSymbol(string sUserId, string sWatchlistId, string sSymbol)
        {
            Guid id = OwnedId(sUserId, sWatchlistId);
            var cmd = new SqlCommand("DELETE FROM brokerage.WatchlistSymbol WHERE WatchlistId = @id AND Symbol = @s;");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@s", sSymbol);
            Exec(cmd);
            Touch(id);
        }

        // ---------------- helpers ----------------

        private static void InsertSymbol(string sWatchlistId, string sSymbol, int nOrder)
        {
            var cmd = new SqlCommand("INSERT INTO brokerage.WatchlistSymbol (WatchlistId, Symbol, SortOrder) VALUES (@id, @s, @o);");
            cmd.Parameters.AddWithValue("@id", Guid.Parse(sWatchlistId));
            cmd.Parameters.AddWithValue("@s", sSymbol);
            cmd.Parameters.AddWithValue("@o", nOrder);
            Exec(cmd);
        }

        private static void Touch(Guid id)
        {
            var cmd = new SqlCommand("UPDATE brokerage.Watchlist SET Updated = SYSUTCDATETIME() WHERE Id = @id;");
            cmd.Parameters.AddWithValue("@id", id);
            Exec(cmd);
        }

        // The list's id, if it exists and belongs to this user; otherwise a WatchlistException (same message either way).
        private static Guid OwnedId(string sUserId, string sWatchlistId)
        {
            if (!Guid.TryParse(sWatchlistId, out Guid id)) throw new WatchlistException("Watchlist not found.");
            BrokerageDb.EnsureSchema();
            var cmd = new SqlCommand("SELECT COUNT(*) ct FROM brokerage.Watchlist WHERE Id = @id AND UserId = @u;");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@u", sUserId);
            if (SQLDatabase0.GetScalarDouble(cmd, "ct") < 1) throw new WatchlistException("Watchlist not found.");
            return id;
        }

        private static string CleanName(string? sName)
        {
            sName = (sName ?? "").Trim();
            if (sName.Length == 0) throw new WatchlistException("Please enter a watchlist name.");
            if (sName.Length > MaxNameLength) throw new WatchlistException("Watchlist names can be up to " + MaxNameLength + " characters.");
            return sName;
        }

        private static void Exec(SqlCommand cmd)
        {
            BrokerageDb.EnsureSchema();
            try
            {
                SQLDatabase0.ExecuteNonQueryThrowError(cmd, "");
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new WatchlistException("That entry already exists.");   // a race between two tabs; the UI just reloads
            }
        }
    }

    public class WatchlistException : Exception
    {
        public WatchlistException(string sMessage) : base(sMessage) { }
    }
}
