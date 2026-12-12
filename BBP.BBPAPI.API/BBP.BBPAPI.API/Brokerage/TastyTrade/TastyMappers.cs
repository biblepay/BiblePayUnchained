using BBPModelShared.Quant;
using Newtonsoft.Json.Linq;
using System.Globalization;

namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Maps TastyTrade JSON into the broker-neutral Quant models (BBPModelShared/Quant).
    public static class TastyMappers
    {
        // One item from /market-data/by-type.
        public static QuantQuote ToQuote(JToken item) => new QuantQuote
        {
            Symbol = item.Value<string>("symbol") ?? "",
            InstrumentType = item.Value<string>("instrument-type") ?? "",
            Bid = D(item["bid"]),
            Ask = D(item["ask"]),
            BidSize = D(item["bid-size"]),
            AskSize = D(item["ask-size"]),
            Mid = D(item["mid"]),
            Mark = D(item["mark"]),
            Last = D(item["last"]),
            Open = D(item["open"]),
            DayHigh = D(item["day-high-price"]),
            DayLow = D(item["day-low-price"]),
            PrevClose = D(item["prev-close"]),
            Volume = D(item["volume"]),
            UpdatedAt = DateTime.TryParse(item.Value<string>("updated-at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var dt) ? dt : null,
        };

        // TastyTrade sends decimals as strings.
        public static double? D(JToken? t) =>
            t != null && t.Type != JTokenType.Null && double.TryParse(t.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
    }
}
