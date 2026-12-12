using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Chart history (OHLCV bars) for the Quant chart, served by BBP.CORE.API from TastyTrade (DXLink Candle events).

	public class QuantCandle
	{
		public long Time { get; set; }        // bar start, Unix epoch seconds (UTC)
		public decimal Open { get; set; }
		public decimal High { get; set; }
		public decimal Low { get; set; }
		public decimal Close { get; set; }
		public decimal Volume { get; set; }
	}

	// Range is what the user picks; the API chooses the bar size for it:
	//   1D = 1m bars, 5D = 5m, 1M = 30m, 3M / 6M / 1Y = daily, 5Y = weekly.
	public class QuantCandleRequest
	{
		public string Symbol { get; set; } = "";
		public string Range { get; set; } = "6M";
	}

	public class QuantCandleResponse
	{
		public string Symbol { get; set; } = "";
		public string Range { get; set; } = "";
		public string Period { get; set; } = "";       // bar size used, e.g. 1d, 5m
		public int PeriodSeconds { get; set; }        // the same in seconds (for building the live bar)
		public List<QuantCandle> Candles { get; set; } = new List<QuantCandle>();   // oldest first
		public string Error { get; set; } = "";

		public static readonly string[] Ranges = { "1D", "5D", "1M", "3M", "6M", "1Y", "5Y" };
	}
}
