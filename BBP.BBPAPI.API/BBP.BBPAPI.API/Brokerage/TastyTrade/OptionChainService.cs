using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Option chains for the Build New Trade form, mapped from TastyTrade's nested chain into the broker-neutral
    // QuantOption* models. The nested chain lists each root separately (SPX monthly AM + SPXW weekly PM); they are
    // merged into one date-sorted list keyed Root|Date. Cached per underlying for a few minutes: strikes and
    // expirations change at most daily, and an SPX chain is several MB.
    public static class OptionChainService
    {
        private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(5);
        private static readonly ConcurrentDictionary<string, (DateTime At, List<QuantOptionExpiration> Exps)> Cache = new();

        public static async Task<QuantOptionChainResponse> Get(bool fTestNet, string sSymbol, string sExpirationKey)
        {
            List<QuantOptionExpiration> all = await Load(fTestNet, sSymbol);
            var resp = new QuantOptionChainResponse { Symbol = sSymbol };
            if (all.Count == 0)
            {
                resp.Error = "No options found for " + sSymbol + ".";
                return resp;
            }

            // Default: the nearest expiration that isn't expiring today (0DTE quotes can be empty after the close).
            var selected = all.FirstOrDefault(e => e.Key == sExpirationKey)
                ?? all.FirstOrDefault(e => e.DaysToExpiration > 0)
                ?? all[0];
            resp.SelectedKey = selected.Key;
            resp.Expirations = all.Select(e => new QuantOptionExpiration
            {
                Key = e.Key, Root = e.Root, Date = e.Date, DaysToExpiration = e.DaysToExpiration,
                ExpirationType = e.ExpirationType, SettlementType = e.SettlementType, SharesPerContract = e.SharesPerContract,
                Strikes = e.Key == selected.Key ? e.Strikes : new List<QuantOptionStrike>(),
            }).ToList();
            return resp;
        }

        // Every expiration with all its strikes (also WeeklyOptionsService).
        internal static async Task<List<QuantOptionExpiration>> Load(bool fTestNet, string sSymbol)
        {
            if (Cache.TryGetValue(sSymbol, out var hit) && DateTime.UtcNow - hit.At < CacheFor) return hit.Exps;

            JToken j = await TastyClient.GetOptionChainNested(fTestNet, sSymbol);
            var list = new List<QuantOptionExpiration>();
            foreach (JToken item in (j["data"]?["items"] as JArray) ?? new JArray())
            {
                string sRoot = item.Value<string>("root-symbol") ?? sSymbol;
                int nShares = item.Value<int?>("shares-per-contract") ?? 100;
                foreach (JToken e in (item["expirations"] as JArray) ?? new JArray())
                {
                    string sDate = e.Value<string>("expiration-date") ?? "";
                    var exp = new QuantOptionExpiration
                    {
                        Key = sRoot + "|" + sDate,
                        Root = sRoot,
                        Date = sDate,
                        DaysToExpiration = e.Value<int?>("days-to-expiration") ?? 0,
                        ExpirationType = e.Value<string>("expiration-type") ?? "",
                        SettlementType = e.Value<string>("settlement-type") ?? "",
                        SharesPerContract = nShares,
                    };
                    foreach (JToken k in (e["strikes"] as JArray) ?? new JArray())
                    {
                        if (!decimal.TryParse(k.Value<string>("strike-price"), NumberStyles.Float, CultureInfo.InvariantCulture, out var dStrike)) continue;
                        exp.Strikes.Add(new QuantOptionStrike
                        {
                            Strike = dStrike,
                            CallSymbol = k.Value<string>("call") ?? "",
                            CallStreamerSymbol = k.Value<string>("call-streamer-symbol") ?? "",
                            PutSymbol = k.Value<string>("put") ?? "",
                            PutStreamerSymbol = k.Value<string>("put-streamer-symbol") ?? "",
                        });
                    }
                    exp.Strikes = exp.Strikes.OrderBy(s => s.Strike).ToList();
                    if (exp.Strikes.Count > 0 && sDate != "") list.Add(exp);
                }
            }
            list = list.OrderBy(e => e.Date, StringComparer.Ordinal).ThenBy(e => e.Root, StringComparer.Ordinal).ToList();
            Cache[sSymbol] = (DateTime.UtcNow, list);
            if (Cache.Count > 500) foreach (var kv in Cache) if (DateTime.UtcNow - kv.Value.At > CacheFor) Cache.TryRemove(kv.Key, out _);
            return list;
        }
    }
}
