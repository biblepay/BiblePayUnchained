using BBP.CORE.API.Brokerage.TastyTrade;

namespace BBP.CORE.API.Brokerage
{
    // Quant settings from bms.conf, read once at startup (restart the API to change them).
    public static class QuantSettings
    {
        // "quant_delay_seconds": serve quotes this many seconds old (e.g. 900 for 15-minute delayed data).
        // 0 or missing = real-time.
        public static readonly int DelaySeconds = ReadDelay();

        // "quant_live_positions_users": comma-separated BBP user ids allowed to see live broker positions.
        // Until each user links their own TastyTrade login (OAuth), every call uses the API's own TastyTrade account,
        // so its positions must not be shown to anyone else. Empty or missing = nobody.
        public static readonly HashSet<string> LivePositionUsers = ReadUsers("quant_live_positions_users");

        // "quant_trade_account": the TastyTrade account number real orders go to. Missing = the first open account.
        public static readonly string TradeAccount = (BMSCommon.Common.GetConfigKeyValue("quant_trade_account") ?? "").Trim();

        // "quant_autowork": 0 turns off this server's auto-work worker. Missing or anything else = on.
        public static readonly bool AutoWorkEnabled = (BMSCommon.Common.GetConfigKeyValue("quant_autowork") ?? "").Trim() != "0";

        // "quant_weekly_options": 0 turns off this server's Friday load of Symbol2025 option quotes into
        // dboptions.dbo.OptionsData (WeeklyOptionsService). Missing or anything else = on. Run it on one server only.
        public static readonly bool WeeklyOptionsEnabled = (BMSCommon.Common.GetConfigKeyValue("quant_weekly_options") ?? "").Trim() != "0";

        private static HashSet<string> ReadUsers(string sKey)
        {
            string s = BMSCommon.Common.GetConfigKeyValue(sKey) ?? "";
            return new HashSet<string>(s.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);
        }

        private static int ReadDelay()
        {
            int.TryParse(BMSCommon.Common.GetConfigKeyValue("quant_delay_seconds"), out int n);
            return Math.Clamp(n, 0, MarketDataHub.MaxDelaySeconds);
        }
    }
}
