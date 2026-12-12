using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Net;

namespace BBP.CORE.API.Brokerage.Fundamentals
{
    // Company fundamentals for every SEC filer, from EDGAR's XBRL "frames" API: one request returns one figure (say
    // diluted EPS) for every company for one calendar period (CY2026Q3, CY2025, CY2026Q3I for a balance on a date).
    // About 110 requests give the whole market. The result is saved to disk (sec_fundamentals.json in the BMS home
    // folder), so it survives restarts, and refreshed once it is a week old: fundamentals change quarterly, but new
    // quarterly reports arrive all through each earnings season. SEC asks automated clients to name a contact in the
    // User-Agent and to stay under 10 requests a second.
    //
    // A company's fiscal Q4 has no 3-month figure (it is only in the 10-K's annual one), so after loading, each
    // missing fourth quarter is derived: the year's figure minus its other three quarters.
    public static class SecFundamentals
    {
        private const string UserAgent = "BiblePay contact@biblepay.org";
        private const int Version = 2;                // bump when the snapshot's shape changes: an older disk cache is reloaded
        private const int QuarterCount = 11;          // the last completed calendar quarter and the 10 before it (two TTMs + derivation)
        private const int YearCount = 5;              // this calendar year (early fiscal years) and the 4 before it
        private static readonly TimeSpan CacheFor = TimeSpan.FromDays(7);
        private const string CacheFile = "sec_fundamentals.json";
        private static readonly TimeSpan RequestGap = TimeSpan.FromMilliseconds(150);

        public class Company
        {
            public int Cik;
            public string Name = "";
            public string Location = "";                                      // e.g. US-CA, or a country code
            public Dictionary<string, double> EpsDiluted = new();    // by period key: 2026Q3, 2025 (annual)
            public Dictionary<string, double> EpsBasic = new();
            public Dictionary<string, double> RevenueAsc606 = new(); // RevenueFromContractWithCustomer...
            public Dictionary<string, double> Revenues = new();
            public Dictionary<string, double> NetIncome = new();
            public Dictionary<string, double> Equity = new();        // instant, at a quarter's end: 2026Q3
            public Dictionary<string, DateTime> PeriodEnd = new();   // the actual period end, per period key (quarters and years)
            public List<string> Derived = new();                     // "EPS 2025Q4" etc.: quarters derived from the year
        }

        public class Snapshot
        {
            public int Version;
            public DateTime AtUtc;
            public List<string> Quarters = new();     // newest first: 2026Q3, 2026Q2, ...
            public List<string> Years = new();        // newest first: 2026, 2025, ...
            public Dictionary<int, Company> ByCik = new();
            public Dictionary<string, int> CikByTicker = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<int, string> MainTicker = new();   // the first ticker SEC lists for a company (its common stock)
            public int Failed;
        }

        private static Snapshot? _snap;
        private static readonly SemaphoreSlim _lock = new(1, 1);
        private static readonly HttpClient _http = MakeClient();

        private static HttpClient MakeClient()
        {
            var h = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate })
            {
                Timeout = TimeSpan.FromSeconds(60),
            };
            // Not UserAgent.ParseAdd: it rejects the '@' of the contact address (SEC wants the address as written).
            h.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
            return h;
        }

        // Ticker as SEC writes it: BRK-B (TastyTrade writes BRK/B).
        public static string SecTicker(string s) => (s ?? "").Trim().ToUpperInvariant().Replace('/', '-').Replace('.', '-');

        public static async Task<Snapshot> Get()
        {
            var s = _snap;
            if (s != null && DateTime.UtcNow - s.AtUtc < CacheFor) return s;
            await _lock.WaitAsync();
            try
            {
                s = _snap ?? ReadFile();
                _snap = s;
                if (s != null && DateTime.UtcNow - s.AtUtc < CacheFor) return s;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var fresh = await Load();
                // A bad load (SEC down) keeps the old snapshot if there is one, and tries again in a day.
                if (fresh.ByCik.Count < 1000 && s != null) { s.AtUtc = DateTime.UtcNow - CacheFor + TimeSpan.FromDays(1); return s; }
                _snap = fresh;
                WriteFile(fresh);
                BMSCommon.Common.Log("SEC fundamentals: " + fresh.ByCik.Count + " companies, " + fresh.CikByTicker.Count + " tickers, "
                    + fresh.Failed + " requests failed, " + sw.ElapsedMilliseconds + " ms");
                return fresh;
            }
            finally { _lock.Release(); }
        }

        private static string FilePath() => Path.Combine(BMSCommon.Common.GetHomePath(), CacheFile);

        private static Snapshot? ReadFile()
        {
            try
            {
                string sPath = FilePath();
                if (!File.Exists(sPath)) return null;
                var s = Newtonsoft.Json.JsonConvert.DeserializeObject<Snapshot>(File.ReadAllText(sPath));
                return s != null && s.Version == Version && s.ByCik.Count > 0 ? s : null;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("SEC fundamentals cache read: " + ex.Message);
                return null;
            }
        }

        // Written to a temp file first, so a crash mid-write never leaves a broken cache.
        private static void WriteFile(Snapshot s)
        {
            try
            {
                string sPath = FilePath(), sTmp = sPath + ".tmp";
                File.WriteAllText(sTmp, Newtonsoft.Json.JsonConvert.SerializeObject(s));
                File.Move(sTmp, sPath, true);
            }
            catch (Exception ex) { BMSCommon.Common.Log("SEC fundamentals cache write: " + ex.Message); }
        }

        private static async Task<Snapshot> Load()
        {
            var snap = new Snapshot { Version = Version, AtUtc = DateTime.UtcNow };
            DateTime today = DateTime.UtcNow.Date;
            int y = today.Year, q = (today.Month - 1) / 3;   // q = completed quarters this year
            if (q == 0) { y--; q = 4; }
            for (int i = 0; i < QuarterCount; i++)
            {
                snap.Quarters.Add(y + "Q" + q);
                if (--q == 0) { y--; q = 4; }
            }
            for (int i = 0; i < YearCount; i++) snap.Years.Add((today.Year - i).ToString(CultureInfo.InvariantCulture));

            await Tickers(snap);
            // Quarters and years alike (a year's frame is CY2025, a quarter's CY2025Q3); fallback tags only fill gaps.
            foreach (string p in snap.Quarters.Concat(snap.Years))
            {
                await Frame(snap, "EarningsPerShareDiluted", "USD-per-shares", "CY" + p, p, c => c.EpsDiluted);
                await Frame(snap, "EarningsPerShareBasic", "USD-per-shares", "CY" + p, p, c => c.EpsBasic);
                await Frame(snap, "RevenueFromContractWithCustomerExcludingAssessedTax", "USD", "CY" + p, p, c => c.RevenueAsc606);
                await Frame(snap, "Revenues", "USD", "CY" + p, p, c => c.Revenues);
                await Frame(snap, "NetIncomeLoss", "USD", "CY" + p, p, c => c.NetIncome);
                await Frame(snap, "ProfitLoss", "USD", "CY" + p, p, c => c.NetIncome, fFillOnly: true);
            }
            foreach (string p in snap.Quarters.Take(4))
            {
                await Frame(snap, "StockholdersEquity", "USD", "CY" + p + "I", p, c => c.Equity);
                await Frame(snap, "StockholdersEquityIncludingPortionAttributableToNoncontrollingInterest", "USD", "CY" + p + "I", p, c => c.Equity, fFillOnly: true);
            }
            foreach (var c in snap.ByCik.Values) Derive(c, snap);
            return snap;
        }

        // Calendar quarter key of a date: 2026-09-27 -> 2026Q3.
        public static string QuarterKey(DateTime d) => d.Year + "Q" + ((d.Month - 1) / 3 + 1);

        // The quarter key n quarters before k (2026Q1, 1 -> 2025Q4).
        public static string PrevQuarter(string k, int n)
        {
            int y = int.Parse(k.Substring(0, 4), CultureInfo.InvariantCulture), q = k[5] - '0';
            int idx = y * 4 + (q - 1) - n;
            return (idx / 4) + "Q" + (idx % 4 + 1);
        }

        // Fills each missing fiscal fourth quarter: the year's figure minus its other three quarters. The year's last
        // quarter is the calendar quarter of its end date less 45 days (a year ending 2026-01-25 ends with 2025Q4,
        // one ending 2025-11-02 with 2025Q3). A result far from the other three quarters (mismatched facts) is dropped.
        private static void Derive(Company c, Snapshot snap)
        {
            foreach (string yk in snap.Years)
            {
                if (!c.PeriodEnd.TryGetValue(yk, out DateTime dEnd)) continue;
                string qk = QuarterKey(dEnd.AddDays(-45));
                if (!snap.Quarters.Contains(qk)) continue;
                var prev = new[] { PrevQuarter(qk, 1), PrevQuarter(qk, 2), PrevQuarter(qk, 3) };
                Fill(c, "EPS", c.EpsDiluted, yk, qk, prev, 0.05);
                Fill(c, "EPS basic", c.EpsBasic, yk, qk, prev, 0.05);
                Fill(c, "Revenue", c.RevenueAsc606, yk, qk, prev, 1e6);
                Fill(c, "Revenues", c.Revenues, yk, qk, prev, 1e6);
                Fill(c, "Net income", c.NetIncome, yk, qk, prev, 1e6);
            }
        }

        private static void Fill(Company c, string sName, Dictionary<string, double> d, string yk, string qk, string[] prev, double dSmall)
        {
            if (d.ContainsKey(qk) || !d.TryGetValue(yk, out double year) || !prev.All(d.ContainsKey)) return;
            double sum = prev.Sum(k => d[k]), avg = sum / 3, v = year - sum;
            if (Math.Abs(v - avg) > 3 * Math.Max(Math.Abs(avg), dSmall)) return;
            d[qk] = v;
            c.Derived.Add(sName + " " + qk);
        }

        private static async Task<JToken?> GetJson(string sUrl)
        {
            await Task.Delay(RequestGap);
            using var resp = await _http.GetAsync(sUrl);
            if (resp.StatusCode == HttpStatusCode.NotFound) return null;   // no such frame (e.g. too early in the filing season)
            resp.EnsureSuccessStatusCode();
            return JToken.Parse(await resp.Content.ReadAsStringAsync());
        }

        private static async Task Tickers(Snapshot snap)
        {
            try
            {
                var j = await GetJson("https://www.sec.gov/files/company_tickers.json");
                foreach (var p in (j as JObject)?.Properties() ?? Enumerable.Empty<JProperty>())
                {
                    string sTicker = SecTicker(p.Value.Value<string>("ticker") ?? "");
                    int nCik = p.Value.Value<int?>("cik_str") ?? 0;
                    if (sTicker == "" || nCik <= 0) continue;
                    if (!snap.CikByTicker.ContainsKey(sTicker)) snap.CikByTicker[sTicker] = nCik;
                    if (!snap.MainTicker.ContainsKey(nCik)) snap.MainTicker[nCik] = sTicker;
                }
            }
            catch (Exception ex)
            {
                snap.Failed++;
                BMSCommon.Common.Log("SEC fundamentals tickers: " + ex.Message);
            }
        }

        // One frame: every filer's value of a concept for one period, stored under sKey (fFillOnly: only where the
        // company has no value yet, for a fallback concept).
        private static async Task Frame(Snapshot snap, string sConcept, string sUnit, string sPeriod, string sKey, Func<Company, Dictionary<string, double>> pick, bool fFillOnly = false)
        {
            try
            {
                var j = await GetJson("https://data.sec.gov/api/xbrl/frames/us-gaap/" + sConcept + "/" + sUnit + "/" + sPeriod + ".json");
                if (j == null) return;
                foreach (var d in (j["data"] as JArray) ?? new JArray())
                {
                    int nCik = d.Value<int?>("cik") ?? 0;
                    double? v = d.Value<double?>("val");
                    if (nCik <= 0 || v == null) continue;
                    if (!snap.ByCik.TryGetValue(nCik, out var c))
                        snap.ByCik[nCik] = c = new Company { Cik = nCik, Name = d.Value<string>("entityName") ?? "", Location = d.Value<string>("loc") ?? "" };
                    var dict = pick(c);
                    if (fFillOnly && dict.ContainsKey(sKey)) continue;
                    dict[sKey] = v.Value;
                    if (!sPeriod.EndsWith("I") && !c.PeriodEnd.ContainsKey(sKey)
                        && DateTime.TryParse(d.Value<string>("end"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dEnd))
                        c.PeriodEnd[sKey] = dEnd;
                }
            }
            catch (Exception ex)
            {
                snap.Failed++;
                BMSCommon.Common.Log("SEC fundamentals " + sConcept + " " + sPeriod + ": " + ex.Message);
            }
        }
    }
}
