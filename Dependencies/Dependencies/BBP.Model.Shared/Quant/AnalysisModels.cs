using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// The Analyzer's positions: a list of orders (each 1-4 legs) on one underlying.
	// Simulated ones are stored per user by BBP.CORE.API (brokerage.AnalysisOrder / brokerage.AnalysisLeg) and are
	// deleted automatically once any leg has expired. (Actual broker positions will come in as Source = ACTUAL.)
	public class QuantAnalysisOrder
	{
		public const string Simulated = "SIM";
		public const string Actual = "ACTUAL";

		public string Id { get; set; } = "";
		public string Underlying { get; set; } = "";
		public string Source { get; set; } = Simulated;
		public bool Included { get; set; } = true;     // counted in the P&L chart
		public int SortOrder { get; set; }
		public string Account { get; set; } = "";      // ACTUAL: the broker account holding it
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();

		public bool IsLive
		{
			get { return Source == Actual; }
		}
	}

	// What the signed-in user may do in Quant beyond the read-only basics (quotes, charts, chains, news and their own
	// simulations, which every signed-in user has).
	public class QuantAccessResponse
	{
		public bool LivePositions { get; set; }   // see the broker account's positions (bms.conf quant_live_positions_users)
		public bool PlaceOrders { get; set; }     // send and work real orders (same users as LivePositions, for now)
		public string Error { get; set; } = "";
	}

	// Underlying facts the Analyzer prices with (TastyTrade market metrics).
	public class QuantMarketMetricsResponse
	{
		public string Symbol { get; set; } = "";
		public double? DividendYield { get; set; }    // fraction: 0.012 = 1.2%
		public double? IvRank { get; set; }           // 0-100
		public string Error { get; set; } = "";
	}

	// One shape for every analysis call:
	//   GetAnalysis: Underlying.  SaveAnalysisOrder: Order (empty Id = new).  DeleteAnalysisOrder: Underlying, OrderId.
	//   GetLivePositions: Underlying (Orders come back as Source = ACTUAL, grouped into positions of up to 4 legs).
	//   GetMarketMetrics: Underlying.
	public class QuantAnalysisRequest
	{
		public string Underlying { get; set; } = "";
		public string OrderId { get; set; } = "";
		public QuantAnalysisOrder Order { get; set; }
	}

	// Every call returns the caller's current orders for the underlying, so the client simply redraws.
	public class QuantAnalysisResponse
	{
		public string Underlying { get; set; } = "";
		public List<QuantAnalysisOrder> Orders { get; set; } = new List<QuantAnalysisOrder>();
		public string SavedId { get; set; } = "";     // SaveAnalysisOrder: the order's id
		public int ExpiredRemoved { get; set; }       // orders deleted because a leg had expired
		public string Error { get; set; } = "";
	}
}
