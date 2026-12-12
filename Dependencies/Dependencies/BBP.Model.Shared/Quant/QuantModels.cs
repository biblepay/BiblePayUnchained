using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Models shared by BBP.CORE.API (api/quant/*) and its callers (BBPClientApi, WIDGET.UI) for the Quant product.
	// Broker-neutral on purpose: the API maps TastyTrade's JSON into these (Brokerage/TastyTrade), so the UI never
	// sees broker formats. Built for net48 and net8.0, so keep to C# 7.3.

	public class QuantQuote
	{
		public string Symbol { get; set; } = "";
		public string InstrumentType { get; set; } = "";
		public double? Bid { get; set; }
		public double? Ask { get; set; }
		public double? BidSize { get; set; }
		public double? AskSize { get; set; }
		public double? Mid { get; set; }
		public double? Mark { get; set; }
		public double? Last { get; set; }
		public double? Open { get; set; }
		public double? DayHigh { get; set; }
		public double? DayLow { get; set; }
		public double? PrevClose { get; set; }
		public double? Volume { get; set; }
		public DateTime? UpdatedAt { get; set; }

		// Options only (streamed Greeks / Summary events).
		public double? Delta { get; set; }
		public double? Gamma { get; set; }
		public double? Theta { get; set; }
		public double? Vega { get; set; }
		public double? ImpliedVolatility { get; set; }   // fraction: 0.25 = 25%
		public double? OpenInterest { get; set; }

		// Change from the previous close, using Last (or Mark when there is no trade yet).
		public double? Change
		{
			get
			{
				double? p = Last ?? Mark;
				return (p.HasValue && PrevClose.HasValue) ? p.Value - PrevClose.Value : (double?)null;
			}
		}

		public double? ChangePercent
		{
			get
			{
				return (Change.HasValue && PrevClose.HasValue && PrevClose.Value != 0) ? Change.Value / PrevClose.Value * 100 : (double?)null;
			}
		}
	}

	public class QuantQuoteRequest
	{
		public List<string> Symbols { get; set; } = new List<string>();
	}

	public class QuantQuoteResponse
	{
		public List<QuantQuote> Quotes { get; set; } = new List<QuantQuote>();
		public string Error { get; set; } = "";
	}
}
