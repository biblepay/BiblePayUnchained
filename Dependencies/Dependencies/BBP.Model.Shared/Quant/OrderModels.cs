using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BBPModelShared.Quant
{
	// A multi-leg option order (1 to 4 legs), as built in WIDGET.UI's QuantOrderGrid. Broker-neutral: the API maps it
	// to TastyTrade's order format when submitting is added. Also meant for the simulator (analyzing an order).

	public class QuantOrderLeg
	{
		public const string Buy = "BUY";
		public const string Sell = "SELL";
		public const string Call = "CALL";
		public const string Put = "PUT";

		public string Side { get; set; } = Buy;
		public int Quantity { get; set; } = 1;            // always positive; Side gives the direction
		public string Underlying { get; set; } = "";
		public string Root { get; set; } = "";
		public string Expiration { get; set; } = "";      // yyyy-MM-dd
		public int DaysToExpiration { get; set; }
		public string SettlementType { get; set; } = "";
		public decimal Strike { get; set; }
		public string OptionType { get; set; } = Call;
		public string Symbol { get; set; } = "";          // broker (OCC) symbol
		public string StreamerSymbol { get; set; } = "";  // quote symbol
		public int Multiplier { get; set; } = 100;

		// Live (broker) positions only: the average price per share paid (BUY) or received (SELL) when opened.
		// The Analyzer uses it as the leg's cost basis; simulated legs have none and use their current mid.
		public double? OpenPrice { get; set; }

		// Live orders only: the broker action the API chose ("Buy to Open", "Sell to Close"...), from the account's
		// positions. Empty while an order is being built.
		public string Action { get; set; } = "";

		// Matches QuantOptionExpiration.Key.
		public string ExpirationKey
		{
			get { return Root + "|" + Expiration; }
		}

		public int SignedQuantity
		{
			get { return Side == Sell ? -Quantity : Quantity; }
		}

		// e.g. 17 JUL 26
		public string ExpirationLabel
		{
			get
			{
				DateTime d;
				return DateTime.TryParseExact(Expiration, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
					? d.ToString("dd MMM yy", CultureInfo.InvariantCulture).ToUpperInvariant() : Expiration;
			}
		}

		public QuantOrderLeg Clone()
		{
			return (QuantOrderLeg)MemberwiseClone();
		}
	}

	public class QuantOrder
	{
		public const string Debit = "DEBIT";
		public const string Credit = "CREDIT";

		public string Underlying { get; set; } = "";
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();
		public string SpreadName { get; set; } = "";
		public int Quantity { get; set; }                 // spread units: the GCD of the leg quantities
		public string OrderType { get; set; } = "LIMIT";
		public string TimeInForce { get; set; } = "DAY";
		public decimal LimitPrice { get; set; }           // per spread unit, always positive
		public string PriceEffect { get; set; } = Debit;  // DEBIT (pay) or CREDIT (receive)

		// Dollars paid (debit) or received (credit) if filled at the limit.
		public decimal TotalAmount
		{
			get
			{
				int nMult = Legs.Count > 0 ? Legs[0].Multiplier : 100;
				return LimitPrice * Quantity * nMult;
			}
		}

		// One line, TOS style: BUY +13 BUTTERFLY SPX 17 JUL 26 5500/5950/6500 PUT @11.55 LMT DEBIT
		public string Describe()
		{
			if (Legs.Count == 0) return "(no legs)";
			bool fSameExp = Legs.All(l => l.Expiration == Legs[0].Expiration);
			bool fSameType = Legs.All(l => l.OptionType == Legs[0].OptionType);
			string sStrikes = string.Join("/", Legs.Select(l => QuantOrderMath.Px(l.Strike)).Distinct());
			string sSide = PriceEffect == Debit ? "BUY" : "SELL";
			string sBody = fSameExp && fSameType
				? Legs[0].ExpirationLabel + " " + sStrikes + " " + Legs[0].OptionType
				: string.Join(" / ", Legs.Select(l => l.ExpirationLabel + " " + QuantOrderMath.Px(l.Strike) + " " + l.OptionType));
			return sSide + " " + (sSide == "BUY" ? "+" : "-") + Quantity + " " + SpreadName + " " + Underlying + " " + sBody
				+ " @" + LimitPrice.ToString("0.00", CultureInfo.InvariantCulture) + " LMT " + PriceEffect;
		}
	}

	// Spread arithmetic shared by the order grid, the simulator and (later) the API.
	public static class QuantOrderMath
	{
		public static int Gcd(IEnumerable<int> values)
		{
			int g = 0;
			foreach (int v in values)
			{
				int a = Math.Abs(v), b = g;
				while (b != 0) { int t = a % b; a = b; b = t; }
				g = a;
			}
			return g == 0 ? 1 : g;
		}

		// Spread quantity: 13 for +13/-26/+13.
		public static int SpreadQuantity(IList<QuantOrderLeg> legs)
		{
			return legs.Count == 0 ? 0 : Gcd(legs.Select(l => l.Quantity));
		}

		// Net price of one spread unit from per-leg prices: positive = debit, negative = credit.
		// price(leg) picks which price to use per leg (mid, or bid/ask for the natural price).
		public static double? NetPrice(IList<QuantOrderLeg> legs, Func<QuantOrderLeg, double?> price)
		{
			if (legs.Count == 0) return null;
			int g = SpreadQuantity(legs);
			double total = 0;
			foreach (var l in legs)
			{
				double? p = price(l);
				if (!p.HasValue) return null;
				total += (double)l.SignedQuantity / g * p.Value;
			}
			return total;
		}

		public static string SpreadName(IList<QuantOrderLeg> legs)
		{
			int n = legs.Count;
			if (n == 0) return "";
			if (n == 1) return "SINGLE";
			bool fSameExp = legs.All(l => l.Expiration == legs[0].Expiration);
			bool fSameType = legs.All(l => l.OptionType == legs[0].OptionType);
			int g = SpreadQuantity(legs);
			var r = legs.OrderBy(l => l.Strike).Select(l => l.SignedQuantity / g).ToList();
			var k = legs.OrderBy(l => l.Strike).Select(l => l.Strike).ToList();

			if (n == 2)
			{
				bool fOpposite = legs[0].Side != legs[1].Side && legs[0].Quantity == legs[1].Quantity;
				if (fSameType && fOpposite)
				{
					if (fSameExp) return "VERTICAL";
					return legs[0].Strike == legs[1].Strike ? "CALENDAR" : "DIAGONAL";
				}
				if (!fSameType && fSameExp && legs[0].Side == legs[1].Side && legs[0].Quantity == legs[1].Quantity)
					return legs[0].Strike == legs[1].Strike ? "STRADDLE" : "STRANGLE";
				if (fSameType && fSameExp && legs[0].Side != legs[1].Side) return "BACKRATIO";
				return "CUSTOM";
			}
			if (n == 3 && fSameType && fSameExp && k.Distinct().Count() == 3
				&& Math.Abs(r[0]) == 1 && Math.Abs(r[2]) == 1 && r[1] == -2 * r[0] && r[2] == r[0])
			{
				return k[1] - k[0] == k[2] - k[1] ? "BUTTERFLY" : "BROKEN WING BUTTERFLY";
			}
			if (n == 4 && fSameExp && legs.All(l => l.Quantity == g))
			{
				if (fSameType && k.Distinct().Count() == 4 && r[0] == -r[1] && r[1] == r[2] && r[2] == -r[3]) return "CONDOR";
				var puts = legs.Where(l => l.OptionType == QuantOrderLeg.Put).OrderBy(l => l.Strike).ToList();
				var calls = legs.Where(l => l.OptionType == QuantOrderLeg.Call).OrderBy(l => l.Strike).ToList();
				if (puts.Count == 2 && calls.Count == 2 && puts[0].Side != puts[1].Side && calls[0].Side != calls[1].Side
					&& puts[1].Side == calls[0].Side && puts[1].Strike <= calls[0].Strike)
					return puts[1].Strike == calls[0].Strike ? "IRON BUTTERFLY" : "IRON CONDOR";
			}
			return "CUSTOM";
		}

		// 6500 -> "6500", 152.5 -> "152.5"
		public static string Px(decimal d)
		{
			return d.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}
}
