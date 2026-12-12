using BBPModelShared.Quant;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Chart history for the Quant chart. TastyTrade serves candles only over DXLink, so each fetch opens a short
    // DXLink session (DxLinkClient.Snapshot). Results are cached briefly per symbol+range, and at most two fetches
    // run at once: TastyTrade allows 5 DXLink sessions per account and MarketDataHub already holds one.
    public static class CandleService
    {
        private class RangeSpec
        {
            public string Period = "";
            public int PeriodSeconds;
            public int FetchDays;        // calendar days to ask for (covers weekends/holidays)
            public int KeepSessions;     // intraday: keep only the last N trading dates (0 = keep all)
            public TimeSpan CacheFor;
        }

        private static readonly Dictionary<string, RangeSpec> Specs = new(StringComparer.OrdinalIgnoreCase)
        {
            ["1D"] = new RangeSpec { Period = "1m",  PeriodSeconds = 60,      FetchDays = 5,    KeepSessions = 1, CacheFor = TimeSpan.FromSeconds(20) },
            ["5D"] = new RangeSpec { Period = "5m",  PeriodSeconds = 300,     FetchDays = 10,   KeepSessions = 5, CacheFor = TimeSpan.FromSeconds(60) },
            ["1M"] = new RangeSpec { Period = "30m", PeriodSeconds = 1800,    FetchDays = 31,   CacheFor = TimeSpan.FromMinutes(2) },
            ["3M"] = new RangeSpec { Period = "1d",  PeriodSeconds = 86400,   FetchDays = 92,   CacheFor = TimeSpan.FromMinutes(5) },
            ["6M"] = new RangeSpec { Period = "1d",  PeriodSeconds = 86400,   FetchDays = 183,  CacheFor = TimeSpan.FromMinutes(5) },
            ["1Y"] = new RangeSpec { Period = "1d",  PeriodSeconds = 86400,   FetchDays = 366,  CacheFor = TimeSpan.FromMinutes(5) },
            ["5Y"] = new RangeSpec { Period = "1w",  PeriodSeconds = 604800,  FetchDays = 1830, CacheFor = TimeSpan.FromMinutes(30) },
        };

        private static readonly ConcurrentDictionary<string, (DateTime At, QuantCandleResponse Resp)> Cache = new();
        private static readonly SemaphoreSlim Gate = new(2, 2);
        private static readonly TimeZoneInfo Eastern = FindEastern();

        public static bool IsRange(string sRange) => Specs.ContainsKey(sRange ?? "");

        public static async Task<QuantCandleResponse> Get(bool fTestNet, string sSymbol, string sRange)
        {
            RangeSpec spec = Specs[sRange];
            string sKey = sSymbol + "|" + sRange.ToUpperInvariant();
            if (Cache.TryGetValue(sKey, out var hit) && DateTime.UtcNow - hit.At < spec.CacheFor) return hit.Resp;

            if (!await Gate.WaitAsync(TimeSpan.FromSeconds(30))) throw new TimeoutException("Chart service is busy.");
            try
            {
                // Someone may have filled it while we waited.
                if (Cache.TryGetValue(sKey, out hit) && DateTime.UtcNow - hit.At < spec.CacheFor) return hit.Resp;

                long nFrom = DateTimeOffset.UtcNow.AddDays(-spec.FetchDays).ToUnixTimeMilliseconds();
                var snap = await DxLinkClient.Snapshot(fTestNet, new List<DxLinkClient.Subscription>
                {
                    new() { Type = "Candle", Symbol = DxLinkClient.CandleSymbol(sSymbol, spec.Period), FromTime = nFrom }
                }, nIdleMs: 1500, nMaxMs: 20000);

                var candles = new SortedDictionary<long, QuantCandle>();   // keyed by time: de-dupes updated bars
                foreach (var e in snap.Events)
                {
                    long? nMs = L(e.GetValueOrDefault("time"));
                    decimal? o = D(e.GetValueOrDefault("open")), h = D(e.GetValueOrDefault("high")),
                             l = D(e.GetValueOrDefault("low")), c = D(e.GetValueOrDefault("close"));
                    if (nMs == null || o == null || h == null || l == null || c == null) continue;
                    long nSec = nMs.Value / 1000;
                    candles[nSec] = new QuantCandle { Time = nSec, Open = o.Value, High = h.Value, Low = l.Value, Close = c.Value, Volume = D(e.GetValueOrDefault("volume")) ?? 0 };
                }

                List<QuantCandle> list = candles.Values.ToList();
                if (spec.KeepSessions > 0 && list.Count > 0)
                {
                    var dates = list.Select(x => EasternDate(x.Time)).Distinct().OrderBy(d => d).ToList();
                    var keep = new HashSet<DateTime>(dates.Skip(Math.Max(0, dates.Count - spec.KeepSessions)));
                    list = list.Where(x => keep.Contains(EasternDate(x.Time))).ToList();
                }

                var resp = new QuantCandleResponse
                {
                    Symbol = sSymbol,
                    Range = sRange.ToUpperInvariant(),
                    Period = spec.Period,
                    PeriodSeconds = spec.PeriodSeconds,
                    Candles = list,
                };
                if (list.Count == 0)
                {
                    resp.Error = "No chart data for " + sSymbol + ".";
                    if (snap.Errors.Count > 0) BMSCommon.Common.Log("Quant candles " + sKey + ": " + string.Join(" | ", snap.Errors));
                    return resp;   // not cached, so the next try asks again
                }
                Cache[sKey] = (DateTime.UtcNow, resp);
                if (Cache.Count > 2000) PruneCache();
                return resp;
            }
            finally
            {
                Gate.Release();
            }
        }

        private static void PruneCache()
        {
            foreach (var kv in Cache)
                if (DateTime.UtcNow - kv.Value.At > TimeSpan.FromMinutes(30)) Cache.TryRemove(kv.Key, out _);
        }

        private static DateTime EasternDate(long nUnixSec) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTimeOffset.FromUnixTimeSeconds(nUnixSec).UtcDateTime, Eastern).Date;

        private static TimeZoneInfo FindEastern()
        {
            foreach (string id in new[] { "America/New_York", "Eastern Standard Time" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* not a zone name on this OS: try the next */ }
            }
            return TimeZoneInfo.Utc;
        }

        // DXLink values arrive as numbers, or as the string "NaN".
        private static decimal? D(object? v)
        {
            if (v == null) return null;
            if (v is double dbl) return double.IsNaN(dbl) || double.IsInfinity(dbl) ? null : (decimal)dbl;
            if (v is long lng) return lng;
            if (v is int i) return i;
            if (v is decimal dec) return dec;
            string s = Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";
            return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ? r : null;
        }

        private static long? L(object? v)
        {
            decimal? d = D(v);
            return d == null ? null : (long)d.Value;
        }
    }
}
