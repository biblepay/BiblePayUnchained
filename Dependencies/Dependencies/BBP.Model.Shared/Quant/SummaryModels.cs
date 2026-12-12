using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Summary tab: every position held in the broker accounts, one entry per underlying with totals, its legs under it.
	// Greeks are position totals in share terms (per-share Greek x signed quantity x multiplier): Delta in shares,
	// Gamma in shares per $1, Theta in $ per day, Vega in $ per vol point. P/L is mark against the average open price.

	public class QuantSummaryLeg
	{
		public const string Option = "Option";
		public const string Stock = "Stock";

		public string Account { get; set; } = "";
		public string Kind { get; set; } = Option;
		public string Symbol { get; set; } = "";
		public string Description { get; set; } = "";   // "Jan 15 '27 7300 Call" / "Shares"
		public QuantOrderLeg Leg { get; set; }          // options only
		public int Quantity { get; set; }               // signed: contracts (options) or shares (stock)
		public int DaysToExpiration { get; set; }
		public double? OpenPrice { get; set; }
		public double? Mark { get; set; }
		public double? Delta { get; set; }
		public double? Gamma { get; set; }
		public double? Theta { get; set; }
		public double? Vega { get; set; }
		public double? PnL { get; set; }
		public bool American { get; set; }              // equity / ETF options (exercisable any day); index options are European
		public double? Extrinsic { get; set; }          // per share: mark minus intrinsic value (options with a mark and an underlying price)
		public string Alert { get; set; } = "";         // set when the leg needs action now (early assignment risk)
	}

	public class QuantSummaryPosition
	{
		public string Underlying { get; set; } = "";
		public double? Price { get; set; }
		public int Contracts { get; set; }              // option contracts held, long and short added up
		public int Shares { get; set; }                 // signed
		public double Delta { get; set; }
		public double Gamma { get; set; }
		public double Theta { get; set; }
		public double Vega { get; set; }
		public double PnL { get; set; }
		public int MissingGreeks { get; set; }          // option legs with no live Greeks yet (totals leave them out)
		public int MissingMarks { get; set; }           // legs with no mark (P/L leaves them out)
		public int? DaysToNextExpiration { get; set; }
		public string NextExpiration { get; set; } = "";
		public string Accounts { get; set; } = "";
		public int Alerts { get; set; }                 // legs with an Alert
		// What the position was opened for: open price x signed quantity x multiplier over the legs with an open price
		// (+ = net debit paid, - = net credit received). The profit alert's % is of its size.
		public double OpenValue { get; set; }
		// Stress test: the position's P/L change if the underlying moved by each of the response's StressMoves right now
		// (implied volatility held). Empty when the underlying has no price.
		public List<double> Stress { get; set; } = new List<double>();
		public List<QuantSummaryLeg> Legs { get; set; } = new List<QuantSummaryLeg>();
	}

	public class QuantAccountBalance
	{
		public string Account { get; set; } = "";
		public decimal? NetLiquidation { get; set; }      // TastyTrade net-liquidating-value
		public decimal? OptionBuyingPower { get; set; }   // TastyTrade derivative-buying-power
	}

	public class QuantSummaryResponse
	{
		public List<QuantSummaryPosition> Positions { get; set; } = new List<QuantSummaryPosition>();
		// Each account's balances, sent only when the user turned them on (Home tab gear: ShowNetLiquidation /
		// ShowOptionBuyingPower); a value the user didn't turn on stays null.
		public List<QuantAccountBalance> Balances { get; set; } = new List<QuantAccountBalance>();
		// The stress test's underlying moves as fractions (-0.50 .. +0.50); each position's Stress lines up with them.
		public List<double> StressMoves { get; set; } = new List<double>();
		public DateTime AtUtc { get; set; }
		public string Note { get; set; } = "";
		public string Error { get; set; } = "";
	}
}
