using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Toolbox (Home tab): tools that work on the position held in one symbol.

	// Lighten Position: one order of up to 4 legs that trims the position.
	//   QuantityPercent: how much of the position to trade, as a % of each leg held (+10 = close about 10%;
	//                    negative = add to the legs held, the same way they're held).
	//   DeltaPercent / ThetaPercent: the change wanted in the position's total delta / theta, as a % of today's total
	//                    (long 1200 delta at -10 aims for -120). 0 = keep it where it is.
	//   AllowNewStrikes: off = only legs already held (as close as it gets); on = may also open nearby strikes in the
	//                    same expirations, so the delta and theta targets can actually be met.
	public class QuantLightenRequest
	{
		public string Underlying { get; set; } = "";
		public double QuantityPercent { get; set; } = 10;
		public double DeltaPercent { get; set; }
		public double ThetaPercent { get; set; }
		public bool AllowNewStrikes { get; set; }
	}

	// One leg of the proposed trade, with what it does to the position.
	public class QuantLightenLine
	{
		public QuantOrderLeg Leg { get; set; } = new QuantOrderLeg();
		public int Held { get; set; }          // signed contracts held before the trade (0 for a new strike)
		public bool NewStrike { get; set; }
		public double Delta { get; set; }      // per share, from the live Greeks
		public double Theta { get; set; }      // per share per day
		public double? Bid { get; set; }
		public double? Ask { get; set; }
		public double? Mid { get; set; }
	}

	public class QuantLightenResponse
	{
		public string Account { get; set; } = "";
		public string Underlying { get; set; } = "";
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();   // the order, ready to send
		public List<QuantLightenLine> Lines { get; set; } = new List<QuantLightenLine>();

		// The position before (share delta, $ theta per day, contracts), what was asked for, and what this trade does.
		public double PositionDelta { get; set; }
		public double PositionTheta { get; set; }
		public int PositionContracts { get; set; }
		public double TargetDelta { get; set; }
		public double TargetTheta { get; set; }
		public int TargetContracts { get; set; }
		public double TradeDelta { get; set; }
		public double TradeTheta { get; set; }
		public int TradeContracts { get; set; }

		// One spread unit (the GCD of the leg quantities): positive = debit, negative = credit. Null without quotes.
		public double? Mid { get; set; }
		public double? NaturalPay { get; set; }    // buy legs at the ask, sell legs at the bid
		public double? NaturalGet { get; set; }    // the other way

		public string Note { get; set; } = "";
		public string Error { get; set; } = "";
	}

	// Close Entire Position ("get me out of here"): closing orders for everything held in one symbol, 4 legs each for
	// as long as 4 legs are left (the last one may have fewer). Contracts already in a working closing order are left
	// out. Sends nothing.
	//   DeltaNeutral (default): each 4-leg order is sized so its own delta is about zero (as many contracts as that
	//     allows), so whichever orders fill first, the position left isn't pushed one way. When no 4 legs can be
	//     balanced any more, the rest is closed in plain orders (their delta shows).
	//   Off: each 4-leg order closes the same number of contracts of every leg in it, longs paired with shorts.
	public class QuantCloseAllRequest
	{
		public string Underlying { get; set; } = "";
		public bool DeltaNeutral { get; set; } = true;
	}

	public class QuantCloseAllOrder
	{
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();   // ready to send
		// One spread unit (the GCD of the leg quantities): positive = debit, negative = credit. Null without quotes.
		public double? Mid { get; set; }
		public double? NaturalPay { get; set; }    // buy legs at the ask, sell legs at the bid: crossing the market now
		public double? NaturalGet { get; set; }
		public double Delta { get; set; }          // what the order does to the position: share delta, $ theta per day
		public double Theta { get; set; }
		public int Contracts { get; set; }
		public bool Neutral { get; set; }          // sized to be delta neutral
	}

	// Get Me Out fill cost report. After a run sends its orders, the Widget records them as one batch
	// (RecordCloseBatch); the report (GetCloseReport) covers exactly those trades, so other orders in the same
	// symbol - even auto-worked ones - never count. Prices are per spread unit, signed like a mid (+ debit, - credit).
	public class QuantCloseBatchItem
	{
		public string OrderId { get; set; } = "";     // the trade's GUID (QuantWorkingOrder.Id)
		public double Mid { get; set; }               // the order's mid when sent
		public double? Natural { get; set; }          // crossing the market when sent (NaturalPay)
		public int Multiplier { get; set; } = 100;
	}

	public class QuantCloseBatchRequest
	{
		public string BatchId { get; set; } = "";     // a new GUID per run
		public string Underlying { get; set; } = "";
		public List<QuantCloseBatchItem> Items { get; set; } = new List<QuantCloseBatchItem>();
	}

	// GetCloseReport: BatchId, or empty for the user's latest run.
	public class QuantCloseReportRequest
	{
		public string BatchId { get; set; } = "";
	}

	public class QuantCloseReportLine
	{
		public int Seq { get; set; }                  // the order's number in the run (#1, #2...)
		public string OrderId { get; set; } = "";
		public string SpreadName { get; set; } = "";
		public int Units { get; set; }
		public int FilledUnits { get; set; }
		public string Status { get; set; } = "";
		public bool Working { get; set; }
		public bool AutoWork { get; set; }
		public double MidAtSend { get; set; }
		public double? NaturalAtSend { get; set; }
		public double LimitNow { get; set; }          // the order's price now (signed)
		public double? FillPrice { get; set; }        // what it filled at (signed), once filled
		public double CostDollars { get; set; }       // the filled part: (fill - mid) x units x multiplier; + = worse than the mid
		public double MidDollars { get; set; }        // the filled part's value at the mid, |mid| x units x multiplier
	}

	public class QuantCloseBatchInfo
	{
		public string BatchId { get; set; } = "";
		public string Underlying { get; set; } = "";
		public DateTime Created { get; set; }         // UTC
		public int Orders { get; set; }
	}

	public class QuantCloseReportResponse
	{
		public string BatchId { get; set; } = "";
		public string Underlying { get; set; } = "";
		public DateTime Created { get; set; }         // UTC
		public List<QuantCloseReportLine> Lines { get; set; } = new List<QuantCloseReportLine>();
		public List<QuantCloseBatchInfo> Batches { get; set; } = new List<QuantCloseBatchInfo>();   // the user's recent runs
		// Over the filled parts: the cost against the mid when sent ($, and as a % of the value at the mid), and what
		// crossing the market at send time would have cost instead.
		public double CostDollars { get; set; }
		public double MidDollars { get; set; }
		public double CostPercent { get; set; }
		public double? NaturalCostDollars { get; set; }
		public int OrdersFilled { get; set; }
		public int OrdersWorking { get; set; }
		public int OrdersOther { get; set; }          // cancelled, rejected, expired
		public string Note { get; set; } = "";
		public string Error { get; set; } = "";
	}

	public class QuantCloseAllResponse
	{
		public string Account { get; set; } = "";
		public string Underlying { get; set; } = "";
		public List<QuantCloseAllOrder> Orders { get; set; } = new List<QuantCloseAllOrder>();
		public int PositionContracts { get; set; }        // held now
		public int WorkingContracts { get; set; }         // already in working closing orders (left out)
		public double PositionDelta { get; set; }
		public double PositionTheta { get; set; }
		public string Note { get; set; } = "";
		public string Error { get; set; } = "";
	}
}
