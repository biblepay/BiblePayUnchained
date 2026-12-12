using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace BBP.WIDGET.UI
{
    // Where the order grid gets the expirations and strikes for its leg dropdowns. The Build New Trade form provides
    // one (QuantChainCache); the simulator can provide its own, or none (then the dropdowns show the leg as it is).
    public interface IQuantChainSource
    {
        string Symbol { get; }

        // Expirations to offer (honours "Show weekly options").
        List<QuantOptionExpiration> ExpirationChoices();

        // An expiration with its strikes, if already loaded; otherwise null.
        QuantOptionExpiration Cached(string sKey);

        // An expiration with its strikes (loads it from the API the first time).
        Task<QuantOptionExpiration> GetAsync(string sKey);
    }

    // One underlying's chain for a session: the expiration list, plus the strikes of each expiration once loaded.
    public class QuantChainCache : IQuantChainSource
    {
        private readonly Dictionary<string, QuantOptionExpiration> _loaded = new Dictionary<string, QuantOptionExpiration>(StringComparer.Ordinal);

        public QuantChainCache(QuantOptionChainResponse r)
        {
            Symbol = r.Symbol;
            All = r.Expirations;
            Remember(r);
        }

        public string Symbol { get; private set; }
        public List<QuantOptionExpiration> All { get; private set; }
        public bool ShowWeeklies { get; set; }

        public bool IsVisible(QuantOptionExpiration x)
        {
            return ShowWeeklies || !String.Equals(x.ExpirationType, "Weekly", StringComparison.OrdinalIgnoreCase);
        }

        public List<QuantOptionExpiration> ExpirationChoices()
        {
            return All.Where(IsVisible).ToList();
        }

        public QuantOptionExpiration Cached(string sKey)
        {
            QuantOptionExpiration x;
            return _loaded.TryGetValue(sKey ?? "", out x) ? x : null;
        }

        public async Task<QuantOptionExpiration> GetAsync(string sKey)
        {
            QuantOptionExpiration x = Cached(sKey);
            if (x != null) return x;
            QuantOptionChainResponse r = await Quant.GetOptionChain(Symbol, sKey);
            if (!String.IsNullOrEmpty(r.Error)) throw new InvalidOperationException(r.Error);
            Remember(r);
            x = Cached(sKey);
            if (x == null) throw new InvalidOperationException("Expiration not found: " + sKey);
            return x;
        }

        // The expiration closest to dtTarget (visible ones first), other than sExceptKey.
        public QuantOptionExpiration Nearest(DateTime dtTarget, string sExceptKey)
        {
            Func<IEnumerable<QuantOptionExpiration>, QuantOptionExpiration> pick = list => list
                .Where(x => x.Key != sExceptKey)
                .OrderBy(x => Math.Abs((ParseDate(x.Date) - dtTarget).TotalDays))
                .FirstOrDefault();
            return pick(ExpirationChoices()) ?? pick(All);
        }

        public static DateTime ParseDate(string s)
        {
            DateTime d;
            return DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.MinValue;
        }

        // The strike nearest to dStrike in an expiration (null if it has none).
        public static QuantOptionStrike NearestStrike(QuantOptionExpiration x, decimal dStrike)
        {
            return x == null ? null : x.Strikes.OrderBy(k => Math.Abs(k.Strike - dStrike)).FirstOrDefault();
        }

        // Points a leg at another option (expiration / strike / type), keeping side and quantity.
        public static void Apply(QuantOrderLeg leg, QuantOptionExpiration x, QuantOptionStrike k, string sType)
        {
            bool fCall = sType == QuantOrderLeg.Call;
            leg.Root = x.Root;
            leg.Expiration = x.Date;
            leg.DaysToExpiration = x.DaysToExpiration;
            leg.SettlementType = x.SettlementType;
            leg.Multiplier = x.SharesPerContract;
            leg.Strike = k.Strike;
            leg.OptionType = sType;
            leg.Symbol = fCall ? k.CallSymbol : k.PutSymbol;
            leg.StreamerSymbol = fCall ? k.CallStreamerSymbol : k.PutStreamerSymbol;
        }

        private void Remember(QuantOptionChainResponse r)
        {
            foreach (var x in r.Expirations)
                if (x.Strikes != null && x.Strikes.Count > 0) _loaded[x.Key] = x;
        }
    }
}
