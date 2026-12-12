using BBP.CORE.API.Utilities;
using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Weekly end-of-day option quotes for the Symbol2025 set, from TastyTrade, into dboptions.dbo.OptionsData (the
    // table the backtester reads). It keeps rough backtests running into the future between purchases of real history,
    // without filling the database with every symbol. Replaces BBP Options API's SyncOptions (Schwab).
    //
    // When: once a week, Friday after the close, 4:30 - 8 PM New York (at 8 PM TastyTrade starts the next trading day).
    // The QuorumUtils loop calls RunIfDue; an NVRAM latch holds the last Friday loaded, so it's once per Friday even
    // across restarts. A market-holiday Friday (no SPY daily bar today) loads nothing.
    //
    // Rows look like purchased ones: real bid and ask (the backtester takes the mid from them), volume, open interest,
    // IV (fraction) and per-share Greeks, ULPrice = the underlying's last trade. Flags "*", or "W" for SPXW (see
    // OptionMemory's settlement series). AKA = 'TT' marks them as broker rows: a reload replaces only those, and a later
    // purchase can find and replace them. Every expiration and strike of the standard root (and SPXW); adjusted roots
    // (shares per contract other than 100) are skipped.
    public static class WeeklyOptionsService
    {
        public const string Aka = "TT";
        private const string LatchKey = "WeeklyOptionsLoaded";   // NVRAM: the last Friday loaded (yyyy-MM-dd)
        private const string Table = "dboptions.dbo.OptionsData";
        private const int ChunkOptions = 500;                    // options per DXLink snapshot (x4 event types)
        private static readonly TimeSpan WindowStart = new(16, 30, 0), WindowEnd = new(20, 0, 0);
        private static readonly TimeSpan CheckEvery = TimeSpan.FromMinutes(5);
        private static readonly string[] OptionEvents = { "Quote", "Greeks", "Summary", "Trade" };

        private static int _running;
        private static DateTime _lastCheckUtc = DateTime.MinValue;
        private static volatile string _status = "Idle.";
        public static string Status => _status;

        private class Opt
        {
            public string Root = "", Type = "", Flags = "";
            public DateTime Exp;
            public double Strike;
            public double? Bid, Ask, Volume, OpenInterest, IV, Delta, Gamma, Theta, Vega;
        }

        // QuorumUtils loop (every ~15 s): starts the load when it's due. Looks at most every 5 minutes.
        public static void RunIfDue()
        {
            try
            {
                if (!QuantSettings.WeeklyOptionsEnabled || _running != 0) return;
                if (DateTime.UtcNow - _lastCheckUtc < CheckEvery) return;
                _lastCheckUtc = DateTime.UtcNow;
                DateTime et = NowEt();
                if (!InWindow(et)) return;
                if (NVRAM.GetNVRamValue(LatchKey) == Day(et)) return;
                Start(false, "");
            }
            catch (Exception ex)
            {
                Log("Weekly options check: " + ex.Message);
            }
        }

        // Starts a load in the background (one at a time) and says what it did. Not a Friday after the close: does
        // nothing, unless fForce (testing: loads now, stamped with today's date). sSymbol: just that one symbol.
        public static string Start(bool fForce, string sSymbol)
        {
            DateTime et = NowEt();
            if (!fForce && !InWindow(et))
                return "Not loading: it runs on Fridays from 4:30 to 8 PM New York time (it's " + et.ToString("ddd h:mm tt", CultureInfo.InvariantCulture) + " there).";
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0) return "Already running. " + _status;
            sSymbol = (sSymbol ?? "").Trim().ToUpperInvariant();
            _status = "Starting...";
            _ = Task.Run(async () =>
            {
                try { await Load(et.Date, fForce, sSymbol); }
                catch (Exception ex) { _status = "Failed: " + ex.Message; Log("Weekly options: " + _status); }
                finally { Interlocked.Exchange(ref _running, 0); }
            });
            return "Started loading " + (sSymbol == "" ? "Symbol2025" : sSymbol) + " for " + Day(et) + ". Status: api/quant/test/weeklyoptions/status";
        }

        private static async Task Load(DateTime dtDate, bool fForce, string sOnly)
        {
            if (!fForce && !await TradedToday(dtDate))
            {
                _status = Day(dtDate) + " is a market holiday: nothing loaded.";
                Log("Weekly options: " + _status);
                NVRAM.SetNVRamValue(LatchKey, Day(dtDate));
                return;
            }
            List<string> syms = sOnly != "" ? new List<string> { sOnly } : Symbols();
            HashSet<string> done = fForce ? new HashSet<string>() : LoadedAlready(dtDate);   // resume after a restart
            int nRows = 0, nOk = 0, nFailed = 0, i = 0;
            DateTime start = DateTime.UtcNow;
            foreach (string s in syms)
            {
                i++;
                if (done.Contains(s)) { nOk++; continue; }
                _status = "Loading " + s + " (" + i + " of " + syms.Count + "), " + nRows.ToString("N0", CultureInfo.InvariantCulture) + " rows so far.";
                try
                {
                    int n = await LoadSymbol(s, dtDate);
                    nRows += n;
                    nOk++;
                    Log("Weekly options " + s + " " + Day(dtDate) + ": " + n + " rows");
                }
                catch (Exception ex)
                {
                    nFailed++;
                    Log("Weekly options " + s + ": " + ex.Message);
                }
            }
            _status = "Done " + Day(dtDate) + ": " + nRows.ToString("N0", CultureInfo.InvariantCulture) + " rows, " + nOk + " of " + syms.Count
                + " symbols" + (nFailed > 0 ? ", " + nFailed + " failed (see the log)" : "") + ", in " + (int)(DateTime.UtcNow - start).TotalMinutes + " min.";
            Log("Weekly options: " + _status);
            if (sOnly == "") NVRAM.SetNVRamValue(LatchKey, Day(dtDate));
        }

        // One symbol: its chain, a DXLink snapshot of every option (in chunks), then replace its TT rows for the day.
        private static async Task<int> LoadSymbol(string sSymbol, DateTime dtDate)
        {
            var opts = new Dictionary<string, Opt>(StringComparer.Ordinal);
            foreach (var e in await OptionChainService.Load(false, sSymbol))
            {
                if (e.SharesPerContract != 100) continue;
                string sFlags = Flags(sSymbol, e.Root);
                if (sFlags == "") continue;
                if (!DateTime.TryParseExact(e.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dExp) || dExp < dtDate) continue;
                foreach (var k in e.Strikes)
                {
                    if (k.CallStreamerSymbol != "") opts[k.CallStreamerSymbol] = new Opt { Root = e.Root, Exp = dExp, Strike = (double)k.Strike, Type = "C", Flags = sFlags };
                    if (k.PutStreamerSymbol != "") opts[k.PutStreamerSymbol] = new Opt { Root = e.Root, Exp = dExp, Strike = (double)k.Strike, Type = "P", Flags = sFlags };
                }
            }
            if (opts.Count == 0) throw new Exception("no options in its TastyTrade chain");

            double? ulTrade = null, ulBid = null, ulAsk = null;
            var keys = opts.Keys.ToList();
            string sProgress = _status;
            for (int c = 0; c < keys.Count; c += ChunkOptions)
            {
                _status = sProgress + " Batch " + (c / ChunkOptions + 1) + " of " + ((keys.Count + ChunkOptions - 1) / ChunkOptions)
                    + " (" + keys.Count.ToString("N0", CultureInfo.InvariantCulture) + " options).";
                var subs = new List<DxLinkClient.Subscription>();
                foreach (string s in keys.Skip(c).Take(ChunkOptions))
                    foreach (string t in OptionEvents) subs.Add(new DxLinkClient.Subscription { Type = t, Symbol = s });
                // The underlying rides in every batch until its price arrives (a batch can finish before the
                // underlying's own event comes in, so subscribing it in the first batch alone sometimes missed it).
                // Only the first batch waits for it: some indexes (RUT) are not on the feed at all, and those get
                // the REST quote below instead.
                bool fNeedUl = ulTrade == null && !(ulBid > 0 && ulAsk > 0);
                if (fNeedUl)
                {
                    subs.Add(new DxLinkClient.Subscription { Type = "Trade", Symbol = sSymbol });
                    subs.Add(new DxLinkClient.Subscription { Type = "Quote", Symbol = sSymbol });
                }
                var snap = await DxLinkClient.Snapshot(false, subs, nIdleMs: 3000, nMaxMs: 90000,
                    fComplete: Complete(keys.Skip(c).Take(ChunkOptions), fNeedUl && c == 0 ? sSymbol : null));
                if (snap.Errors.Count > 0)
                    Log("Weekly options " + sSymbol + " batch " + (c / ChunkOptions + 1) + ": " + snap.Events.Count + " events; "
                        + string.Join(" | ", snap.Errors.Take(3)) + " (protocol: " + string.Join(",", snap.Protocol.Distinct().Take(10)) + ")");
                foreach (var ev in snap.Events)
                {
                    string sSym = ev.GetValueOrDefault("eventSymbol") as string ?? "";
                    string sType = ev.GetValueOrDefault("eventType") as string ?? "";
                    if (sSym == sSymbol)
                    {
                        if (sType == "Trade") ulTrade = N(ev, "price") ?? ulTrade;
                        else if (sType == "Quote") { ulBid = N(ev, "bidPrice") ?? ulBid; ulAsk = N(ev, "askPrice") ?? ulAsk; }
                        continue;
                    }
                    if (!opts.TryGetValue(sSym, out var o)) continue;
                    switch (sType)
                    {
                        case "Quote": o.Bid = N(ev, "bidPrice") ?? o.Bid; o.Ask = N(ev, "askPrice") ?? o.Ask; break;
                        case "Greeks":
                            o.IV = N(ev, "volatility") ?? o.IV; o.Delta = N(ev, "delta") ?? o.Delta; o.Gamma = N(ev, "gamma") ?? o.Gamma;
                            o.Theta = N(ev, "theta") ?? o.Theta; o.Vega = N(ev, "vega") ?? o.Vega;
                            break;
                        case "Summary": o.OpenInterest = N(ev, "openInterest") ?? o.OpenInterest; break;
                        case "Trade": o.Volume = N(ev, "dayVolume") ?? o.Volume; break;
                    }
                }
            }
            double? ul = ulTrade ?? (ulBid > 0 && ulAsk > 0 ? (ulBid + ulAsk) / 2 : null) ?? await RestPrice(sSymbol);

            var dt = NewTable();
            foreach (var o in opts.Values)
            {
                if (!(o.Bid > 0) && !(o.Ask > 0)) continue;   // never quoted
                dt.Rows.Add(dtDate, sSymbol, (object?)ul ?? DBNull.Value, o.Flags, o.Type, o.Exp, o.Strike, o.Bid ?? 0, o.Ask ?? 0,
                    o.Volume ?? 0, o.OpenInterest ?? 0, Db(o.IV), Db(o.Delta), Db(o.Gamma), Db(o.Theta), Db(o.Vega), Aka);
            }
            if (dt.Rows.Count == 0) throw new Exception("no quotes came back for its " + opts.Count + " options");

            using var conn = new SqlConnection(BBPAPI.SQLDatabase0.ConnectionString());
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();
            using (var del = new SqlCommand("delete from " + Table + " where DataDate=@d and Symbol=@s and AKA=@a", conn, tx))
            {
                del.CommandTimeout = 300;
                del.Parameters.Add("@d", SqlDbType.Date).Value = dtDate;
                del.Parameters.Add("@s", SqlDbType.VarChar, 10).Value = sSymbol;
                del.Parameters.Add("@a", SqlDbType.VarChar, 32).Value = Aka;
                await del.ExecuteNonQueryAsync();
            }
            using (var bc = new SqlBulkCopy(conn, SqlBulkCopyOptions.Default, tx) { DestinationTableName = Table, BatchSize = 5000, BulkCopyTimeout = 600 })
            {
                foreach (DataColumn col in dt.Columns) bc.ColumnMappings.Add(col.ColumnName, col.ColumnName);
                await bc.WriteToServerAsync(dt);
            }
            tx.Commit();
            return dt.Rows.Count;
        }

        // A batch is complete once every option has sent its Quote and Greeks (Summary and Trade come with them), or
        // once 4 seconds pass with no option sending anything new (some far-out strikes never send Greeks, or never
        // quote). After hours the Greeks keep updating with the underlying, so the feed itself never goes quiet and
        // the idle timeout alone would wait the full 90 s.
        // The underlying's last (or mark) from the REST quote, as an equity and then as an index. For underlyings the
        // dxFeed stream does not carry (RUT). Null when neither has a price.
        private static async Task<double?> RestPrice(string sSymbol)
        {
            foreach (bool fIndex in new[] { false, true })
            {
                try
                {
                    var one = new[] { sSymbol };
                    JToken j = fIndex ? await TastyClient.GetQuotes(false, Array.Empty<string>(), null, one) : await TastyClient.GetQuotes(false, one);
                    foreach (var item in j.SelectToken("data.items") ?? new JArray())
                    {
                        var q = TastyMappers.ToQuote(item);
                        double? d = q.Last > 0 ? q.Last : q.Mark > 0 ? q.Mark : null;
                        if (d.HasValue) return d.Value;
                    }
                }
                catch (Exception ex) { Log("Weekly options " + sSymbol + ": REST quote failed: " + ex.Message); }
            }
            return null;
        }

        // sUnderlying (when not null): the batch also waits for the underlying's Trade or Quote.
        private static Func<List<Dictionary<string, object?>>, bool> Complete(IEnumerable<string> batch, string? sUnderlying)
        {
            var needQuote = new HashSet<string>(batch, StringComparer.Ordinal);
            var needGreeks = new HashSet<string>(needQuote, StringComparer.Ordinal);
            bool fNeedUl = sUnderlying != null;
            int nSeen = 0, nLeftBefore = int.MaxValue;
            DateTime lastNew = DateTime.UtcNow;
            return evs =>
            {
                for (; nSeen < evs.Count; nSeen++)
                {
                    string sSym = evs[nSeen].GetValueOrDefault("eventSymbol") as string ?? "";
                    string sType = evs[nSeen].GetValueOrDefault("eventType") as string ?? "";
                    if (fNeedUl && sSym == sUnderlying && (sType == "Trade" || sType == "Quote")) fNeedUl = false;
                    else if (sType == "Quote") needQuote.Remove(sSym);
                    else if (sType == "Greeks") needGreeks.Remove(sSym);
                }
                int nLeft = needQuote.Count + needGreeks.Count + (fNeedUl ? 1 : 0);
                if (nLeft < nLeftBefore) { nLeftBefore = nLeft; lastNew = DateTime.UtcNow; }
                return nLeft == 0 || (DateTime.UtcNow - lastNew).TotalSeconds > 4;
            };
        }

        // "*" for the standard root; "W" for an index's PM / weekly root (SPXW, RUTW, VIXW, NDXP), as OptionMemory's
        // settlement series expect; "" (skip) for anything else, e.g. adjusted roots after a split (AAPL1).
        private static string Flags(string sSymbol, string sRoot)
        {
            if (sRoot == sSymbol) return "*";
            if (sRoot.Length == sSymbol.Length + 1 && sRoot.StartsWith(sSymbol, StringComparison.Ordinal)
                && (sRoot.EndsWith("W", StringComparison.Ordinal) || sRoot.EndsWith("P", StringComparison.Ordinal))) return "W";
            return "";
        }

        private static DataTable NewTable()
        {
            var dt = new DataTable();
            dt.Columns.Add("DataDate", typeof(DateTime));
            dt.Columns.Add("Symbol", typeof(string));
            dt.Columns.Add("ULPrice", typeof(double));
            dt.Columns.Add("Flags", typeof(string));
            dt.Columns.Add("OPType", typeof(string));
            dt.Columns.Add("Expiration", typeof(DateTime));
            dt.Columns.Add("Strike", typeof(double));
            dt.Columns.Add("Bid", typeof(double));
            dt.Columns.Add("Ask", typeof(double));
            dt.Columns.Add("Volume", typeof(double));
            dt.Columns.Add("OpenInterest", typeof(double));
            dt.Columns.Add("IV", typeof(double));
            dt.Columns.Add("Delta", typeof(double));
            dt.Columns.Add("Gamma", typeof(double));
            dt.Columns.Add("Theta", typeof(double));
            dt.Columns.Add("Vega", typeof(double));
            dt.Columns.Add("AKA", typeof(string));
            return dt;
        }

        private static List<string> Symbols()
        {
            DataTable dt = BBPAPI.SQLDatabase0.GetDataTable(new SqlCommand("select distinct upper(ltrim(rtrim(symbol))) symbol from dboptions.dbo.Symbol2025 where isnull(symbol,'')<>'' order by 1"));
            return dt.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["symbol"]) ?? "").Where(s => s != "").ToList();
        }

        private static HashSet<string> LoadedAlready(DateTime dtDate)
        {
            var cmd = new SqlCommand("select distinct Symbol from " + Table + " where DataDate=@d and AKA=@a");
            cmd.Parameters.Add("@d", SqlDbType.Date).Value = dtDate;
            cmd.Parameters.Add("@a", SqlDbType.VarChar, 32).Value = Aka;
            DataTable dt = BBPAPI.SQLDatabase0.GetDataTable(cmd);
            return new HashSet<string>(dt.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["Symbol"]) ?? ""), StringComparer.OrdinalIgnoreCase);
        }

        // The market was open today if SPY has a daily bar dated today.
        private static async Task<bool> TradedToday(DateTime dtDate)
        {
            long nFrom = DateTimeOffset.UtcNow.AddDays(-7).ToUnixTimeMilliseconds();
            var snap = await DxLinkClient.Snapshot(false, new List<DxLinkClient.Subscription>
            {
                new() { Type = "Candle", Symbol = DxLinkClient.CandleSymbol("SPY", "1d"), FromTime = nFrom }
            }, nIdleMs: 2000, nMaxMs: 20000);
            long nLast = snap.Events.Where(e => e.GetValueOrDefault("time") != null).Select(e => Convert.ToInt64(e["time"])).DefaultIfEmpty(0).Max();
            if (nLast == 0) return true;   // can't tell: load anyway
            return DateTimeOffset.FromUnixTimeMilliseconds(nLast).UtcDateTime.AddHours(12).Date == dtDate.Date;
        }

        private static bool InWindow(DateTime et) =>
            et.DayOfWeek == DayOfWeek.Friday && et.TimeOfDay >= WindowStart && et.TimeOfDay < WindowEnd;

        private static DateTime NowEt() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, QuantOptionPricing.Eastern);

        private static string Day(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static object Db(double? d) => d.HasValue ? d.Value : DBNull.Value;

        private static double? N(Dictionary<string, object?> e, string sKey)
        {
            object? v = e.GetValueOrDefault(sKey);
            if (v == null) return null;
            try
            {
                double d = Convert.ToDouble(v, CultureInfo.InvariantCulture);
                return double.IsNaN(d) || double.IsInfinity(d) ? null : d;
            }
            catch { return null; }
        }

        private static void Log(string s) => BMSCommon.Common.Log(s);
    }
}
