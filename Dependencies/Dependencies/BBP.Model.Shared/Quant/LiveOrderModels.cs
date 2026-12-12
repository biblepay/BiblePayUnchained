using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Real (broker) orders: Review (a dry run), Submit, then the Orders tab works them (replace at a new price, cancel).
	// Each trade keeps one id (a GUID) for its whole life, across every replacement; the API stores it in
	// brokerage.WorkingOrder with a history in brokerage.WorkingOrderEvent, so an algorithm can work it later.

	public class QuantWorkingOrder
	{
		public string Id { get; set; } = "";              // the trade's GUID (stays the same across replacements)
		public string BrokerOrderId { get; set; } = "";   // TastyTrade's id of the order working now (changes on replace)
		public string Account { get; set; } = "";
		public string Underlying { get; set; } = "";
		public string SpreadName { get; set; } = "";
		public int Quantity { get; set; }                 // spread units
		public decimal LimitPrice { get; set; }           // per spread unit, always positive
		public string PriceEffect { get; set; } = QuantOrder.Debit;
		public string TimeInForce { get; set; } = "DAY";
		public string Status { get; set; } = "";          // TastyTrade's status: Received, Routed, Live, Filled, Cancelled...
		public bool Working { get; set; }                 // can still be replaced or cancelled
		public int FilledQuantity { get; set; }
		public int ReplaceCount { get; set; }
		public string Source { get; set; } = "";          // QUANT (sent from here) or BROKER (found at the broker)
		public string Message { get; set; } = "";         // the broker's reject reason, if any
		public DateTime Placed { get; set; }              // UTC
		public DateTime Updated { get; set; }             // UTC
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();

		// Auto-work: null when off, else the API steps the price toward a fill on its own (see QuantAutoWork).
		public QuantAutoWork AutoWork { get; set; }
	}

	// Auto-work "STEP": while the order is Live (market open), the API gives StepPercent of the price (at least one
	// tick) every IntervalSeconds, never past Cap, until it fills. It stops on a fill, a cancel, reaching the cap
	// (the order then keeps working at the cap), MaxSteps, or repeated errors; StopReason says why.
	public class QuantAutoWork
	{
		public const string Step = "STEP";

		public string Algo { get; set; } = Step;
		public bool Active { get; set; }
		public decimal StepPercent { get; set; } = 1m;
		public int IntervalSeconds { get; set; } = 30;
		public decimal Cap { get; set; }                  // most to pay (debit) / least to receive (credit), per spread
		// The max move from the price at start that this order may use (%). Defaults to the user's Order setting;
		// set higher in the auto-work dialog for one order (shown in red there), up to 500%.
		public decimal MaxMovePercent { get; set; }
		public int MaxSteps { get; set; } = 50;
		public int Steps { get; set; }                    // replacements made so far
		public int Errors { get; set; }                   // in a row
		public DateTime Started { get; set; }             // UTC
		public DateTime? LastStep { get; set; }           // UTC
		public DateTime? LiveSince { get; set; }          // UTC: when the order was last seen go Live (the pause starts there)
		public string StopReason { get; set; } = "";
	}

	// PreviewOrder / PlaceOrder: Order (+ ClientOrderId on PlaceOrder: the new trade's GUID, made by the client at
	// Review; sending the same one twice is refused, so a double click can't place two orders).
	// ReplaceOrder: WorkingOrderId + NewPrice.  CancelOrder: WorkingOrderId.  GetWorkingOrders: nothing.
	// StartAutoWork: WorkingOrderId + AutoWork (StepPercent, IntervalSeconds, Cap).  StopAutoWork: WorkingOrderId.
	public class QuantLiveOrderRequest
	{
		public QuantOrder Order { get; set; }
		public string ClientOrderId { get; set; } = "";
		public string WorkingOrderId { get; set; } = "";
		public decimal NewPrice { get; set; }
		public QuantAutoWork AutoWork { get; set; }
	}

	// The user's Quant settings (Home tab gear, Order settings), stored per user by the API (brokerage.UserSetting).
	// GetUserSettings: nothing. SaveUserSettings: the settings. Both return the stored values.
	public class QuantUserSettings
	{
		public const decimal DefaultMaxCapPercent = 25m;
		public const decimal DefaultStepPercent = 1m;

		// Auto-work may raise a debit (or lower a credit) at most this % from the order's price when it starts.
		public decimal OrderMaxCapPercent { get; set; } = DefaultMaxCapPercent;
		// Give / Take and auto-work's default step, % of the price.
		public decimal OrderStepPercent { get; set; } = DefaultStepPercent;
		// Auto-work's default pause between steps, in seconds (10 to 3600).
		public int OrderStepIntervalSeconds { get; set; } = DefaultStepIntervalSeconds;
		public const int DefaultStepIntervalSeconds = 10;
		// Summary tab: show the accounts' net liquidation value / option buying power. Off unless the user turns them
		// on (Home tab gear); the API doesn't even send them while off.
		public bool ShowNetLiquidation { get; set; }
		public bool ShowOptionBuyingPower { get; set; }
		// Profit alert (Summary tab, checked every minute even while another tab is shown): a symbol turns green with a
		// Get Me Out button when its open P/L is up at least ProfitAlertDollars, or ProfitAlertPercent of what the
		// position was opened for (the net debit paid or credit received), or rose ProfitJumpDollars within the last
		// ProfitJumpMinutes. 0 turns that test off.
		public const decimal DefaultProfitAlertPercent = 50m;
		public const int DefaultProfitJumpMinutes = 15;
		public decimal ProfitAlertDollars { get; set; }
		public decimal ProfitAlertPercent { get; set; } = DefaultProfitAlertPercent;
		public decimal ProfitJumpDollars { get; set; }
		public int ProfitJumpMinutes { get; set; } = DefaultProfitJumpMinutes;
		public bool ProfitAlertsOn { get { return ProfitAlertDollars > 0 || ProfitAlertPercent > 0 || ProfitJumpDollars > 0; } }
		public string Error { get; set; } = "";

		// The furthest auto-work may go from dPrice: up for a debit, down for a credit (rounded to the cent, safe side).
		public decimal CapLimit(decimal dPrice, bool fDebit)
		{
			return CapLimit(dPrice, fDebit, OrderMaxCapPercent);
		}

		public static decimal CapLimit(decimal dPrice, bool fDebit, decimal dMaxPercent)
		{
			decimal d = dPrice * dMaxPercent / 100m;
			return fDebit ? Math.Floor((dPrice + d) * 100m) / 100m : Math.Max(0.01m, Math.Ceiling((dPrice - d) * 100m) / 100m);
		}
	}

	public class QuantOrderPreviewResponse
	{
		public string Account { get; set; } = "";
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();   // with Action filled in
		public decimal? BuyingPowerChange { get; set; }   // negative = uses buying power
		public decimal? Fees { get; set; }
		public List<string> Warnings { get; set; } = new List<string>();
		public string Error { get; set; } = "";
	}

	// History tab: the user's filled option orders at the broker over the last Days (1-365), optionally one underlying.
	// Comes back as QuantWorkingOrdersResponse (Updated = when it filled; Id = the Quant trade id when Quant knows it).
	public class QuantOrderHistoryRequest
	{
		public int Days { get; set; } = 30;
		public string Underlying { get; set; } = "";
		// Only orders that opened something the account still holds (an opening leg still held the same way).
		public bool OpenOnly { get; set; }
	}

	// A closing order for a filled one: every leg flipped. MaxQuantity: sized to the largest whole multiple of the
	// spread that the account still holds in every leg (e.g. the same butterfly bought 11 times: close all 11).
	public class QuantClosingOrderRequest
	{
		public string Account { get; set; } = "";
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();   // the filled order's legs
		public bool MaxQuantity { get; set; }
	}

	public class QuantClosingOrderResponse
	{
		public List<QuantOrderLeg> Legs { get; set; } = new List<QuantOrderLeg>();   // the closing legs
		public string Note { get; set; } = "";            // e.g. "Closes x11: the account holds +11 / -22 / +11"
		public string Error { get; set; } = "";
	}

	public class QuantWorkingOrdersResponse
	{
		public List<QuantWorkingOrder> Orders { get; set; } = new List<QuantWorkingOrder>();
		public string ChangedId { get; set; } = "";       // Place / Replace / Cancel: the trade acted on
		public string Error { get; set; } = "";
	}
}
