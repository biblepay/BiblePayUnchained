using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Live option positions on one underlying, from every account the TastyTrade token can see, for the Analyzer.
    // TastyTrade reports positions leg by leg; legs opened together (same account, same minute) are grouped into one
    // position of up to 4 legs, the way a multi-leg order fills. Stock / future positions aren't analyzed (yet).
    // Uses whichever token TastyClient uses (today the API's own account; later the signed-in user's OAuth token).
    public static class PositionService
    {
        private static readonly TimeSpan AccountsCacheFor = TimeSpan.FromMinutes(10);
        private static (DateTime At, List<string> Accounts)? _accounts;
        private static readonly SemaphoreSlim AccountsLock = new SemaphoreSlim(1, 1);

        public static async Task<List<QuantAnalysisOrder>> Get(bool fTestNet, string sUnderlying)
        {
            var legs = new List<(string Account, string Opened, QuantOrderLeg Leg)>();
            foreach (string sAccount in await Accounts(fTestNet))
            {
                JToken j = await TastyClient.GetAsync(fTestNet, "/accounts/" + Uri.EscapeDataString(sAccount)
                    + "/positions?underlying-symbol[]=" + Uri.EscapeDataString(sUnderlying));
                foreach (JToken p in (j["data"]?["items"] as JArray) ?? new JArray())
                {
                    QuantOrderLeg? leg = ToLeg(p, sUnderlying);
                    if (leg == null) continue;
                    string sOpened = p.Value<string>("created-at") ?? "";
                    legs.Add((sAccount, sOpened.Length >= 16 ? sOpened.Substring(0, 16) : sOpened, leg));
                }
            }

            var orders = new List<QuantAnalysisOrder>();
            int nSort = 0;
            foreach (var g in legs.GroupBy(x => x.Account + "|" + x.Opened).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var sorted = g.Select(x => x.Leg).OrderBy(l => l.Expiration, StringComparer.Ordinal).ThenBy(l => l.Strike).ToList();
                for (int i = 0; i < sorted.Count; i += 4)
                {
                    orders.Add(new QuantAnalysisOrder
                    {
                        Id = "LIVE:" + g.Key + ":" + i,
                        Underlying = sUnderlying,
                        Source = QuantAnalysisOrder.Actual,
                        Account = g.First().Account,
                        Included = true,
                        SortOrder = nSort++,
                        Legs = sorted.Skip(i).Take(4).ToList(),
                    });
                }
            }
            return orders;
        }

        // Open accounts the token can see (cached 10 minutes).
        public static async Task<List<string>> Accounts(bool fTestNet)
        {
            var hit = _accounts;
            if (hit.HasValue && DateTime.UtcNow - hit.Value.At < AccountsCacheFor) return hit.Value.Accounts;
            await AccountsLock.WaitAsync();
            try
            {
                hit = _accounts;
                if (hit.HasValue && DateTime.UtcNow - hit.Value.At < AccountsCacheFor) return hit.Value.Accounts;
                JToken j = await TastyClient.GetAsync(fTestNet, "/customers/me/accounts");
                var list = new List<string>();
                foreach (JToken item in (j["data"]?["items"] as JArray) ?? new JArray())
                {
                    JToken a = item["account"] ?? item;
                    if (a.Value<bool?>("is-closed") == true) continue;
                    string s = a.Value<string>("account-number") ?? "";
                    if (s != "") list.Add(s);
                }
                _accounts = (DateTime.UtcNow, list);
                return list;
            }
            finally
            {
                AccountsLock.Release();
            }
        }

        // One TastyTrade position item -> an option leg (null for stock, futures, zero quantity or unparsable symbols).
        internal static QuantOrderLeg? ToLeg(JToken p, string sUnderlying)
        {
            string sType = p.Value<string>("instrument-type") ?? "";
            if (sType != "Equity Option" && sType != "Index Option") return null;
            if (!decimal.TryParse(p.Value<string>("quantity"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal dQty)) return null;
            int nQty = (int)Math.Abs(dQty);
            string sDir = p.Value<string>("quantity-direction") ?? "";
            if (nQty == 0 || sDir == "Zero") return null;

            var occ = ParseOcc(p.Value<string>("symbol") ?? "");
            if (occ == null) return null;
            var (sRoot, dtExp, fCall, dStrike) = occ.Value;

            double.TryParse(p.Value<string>("average-open-price"), NumberStyles.Float, CultureInfo.InvariantCulture, out double dOpen);
            int nMult = 100;
            if (decimal.TryParse(p.Value<string>("multiplier"), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal dMult) && dMult > 0) nMult = (int)dMult;

            return new QuantOrderLeg
            {
                Side = sDir == "Short" || dQty < 0 ? QuantOrderLeg.Sell : QuantOrderLeg.Buy,
                Quantity = nQty,
                Underlying = sUnderlying,
                Root = sRoot,
                Expiration = dtExp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DaysToExpiration = Math.Max(0, (int)(dtExp - DateTime.UtcNow.Date).TotalDays),
                Strike = dStrike,
                OptionType = fCall ? QuantOrderLeg.Call : QuantOrderLeg.Put,
                Symbol = p.Value<string>("symbol") ?? "",
                StreamerSymbol = StreamerSymbol(sRoot, dtExp, fCall, dStrike),
                Multiplier = nMult,
                OpenPrice = dOpen > 0 ? dOpen : null,
            };
        }

        // OCC symbol: root padded to 6, yyMMdd, C/P, strike x 1000 in 8 digits ("SLV   270115C00030000").
        public static (string Root, DateTime Expiration, bool Call, decimal Strike)? ParseOcc(string s)
        {
            if (s.Length < 21) return null;
            string sTail = s.Substring(s.Length - 15);
            string sRoot = s.Substring(0, s.Length - 15).Trim();
            if (sRoot == "") return null;
            if (!DateTime.TryParseExact(sTail.Substring(0, 6), "yyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)) return null;
            char cType = sTail[6];
            if (cType != 'C' && cType != 'P') return null;
            if (!long.TryParse(sTail.Substring(7), NumberStyles.None, CultureInfo.InvariantCulture, out long nStrike)) return null;
            return (sRoot, dt, cType == 'C', nStrike / 1000m);
        }

        // DXLink option symbol: ".SLV270115C30", ".SPXW261231P7300", ".SPY270115C622.5".
        public static string StreamerSymbol(string sRoot, DateTime dtExp, bool fCall, decimal dStrike)
        {
            return "." + sRoot + dtExp.ToString("yyMMdd", CultureInfo.InvariantCulture) + (fCall ? "C" : "P")
                + dStrike.ToString("0.########", CultureInfo.InvariantCulture);
        }
    }
}
