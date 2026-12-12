using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Option chain for the Build New Trade form, served by BBP.CORE.API (api/quant/GetOptionChain) from TastyTrade.
	// The full list of expirations always comes back, but strikes only for the one asked for (an SPX chain with every
	// strike of every expiration is several MB).

	public class QuantOptionStrike
	{
		public decimal Strike { get; set; }
		public string CallSymbol { get; set; } = "";           // broker (OCC) symbol, used for orders
		public string CallStreamerSymbol { get; set; } = "";   // streaming symbol, used for quotes
		public string PutSymbol { get; set; } = "";
		public string PutStreamerSymbol { get; set; } = "";
	}

	public class QuantOptionExpiration
	{
		public string Key { get; set; } = "";            // Root|Date: SPX and SPXW can both expire on one date
		public string Root { get; set; } = "";           // e.g. SPXW
		public string Date { get; set; } = "";           // yyyy-MM-dd
		public int DaysToExpiration { get; set; }
		public string ExpirationType { get; set; } = "";   // Regular, Weekly, Quarterly, End-Of-Month
		public string SettlementType { get; set; } = "";   // AM or PM
		public int SharesPerContract { get; set; } = 100;
		public List<QuantOptionStrike> Strikes { get; set; } = new List<QuantOptionStrike>();   // only for the selected one
	}

	public class QuantOptionChainRequest
	{
		public string Symbol { get; set; } = "";
		public string ExpirationKey { get; set; } = "";   // empty: the API picks the nearest one that isn't expiring today
	}

	public class QuantOptionChainResponse
	{
		public string Symbol { get; set; } = "";
		public string SelectedKey { get; set; } = "";
		public List<QuantOptionExpiration> Expirations { get; set; } = new List<QuantOptionExpiration>();
		public string Error { get; set; } = "";
	}
}
