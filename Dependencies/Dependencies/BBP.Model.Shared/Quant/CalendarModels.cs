using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Calendar tab: the dates that matter for what is held: option expirations (each date, daily or monthly), earnings
	// reports and ex-dividend dates (projected when TastyTrade only knows the last one).

	public class QuantCalendarEvent
	{
		public const string Expiration = "Expiration";
		public const string Earnings = "Earnings";
		public const string ExDividend = "ExDividend";

		public DateTime Date { get; set; }                 // AM-settled expirations: the last trading day (the day before)
		public bool AmSettled { get; set; }                // SPX / NDX / RUT / VIX / DJX standard options: settle on the next morning's open
		public DateTime? SettlesOn { get; set; }           // AM-settled: the expiration date itself
		public int DaysAway { get; set; }                  // calendar days from today (New York)
		public string Kind { get; set; } = Expiration;
		public string Underlying { get; set; } = "";
		public string Title { get; set; } = "";            // "4 legs expire" / "Earnings AMC" / "Ex-dividend $0.27"
		public List<string> Legs { get; set; } = new List<string>();   // "-1 730 Put  (5WT01234)"
		public int Contracts { get; set; }                 // expiring contracts
		public int ShortContracts { get; set; }
		public bool Held { get; set; } = true;             // false: a watchlist symbol (earnings only)
		public bool Estimated { get; set; }                // date not confirmed (estimated earnings, projected ex-div)
		public bool Critical { get; set; }                 // needs a decision now (within CriticalDays, or a short leg in the money)
		public bool Watch { get; set; }                    // the same kind of risk, but further out than CriticalDays
		public string Warning { get; set; } = "";          // why it matters, one or more sentences

		public const int CriticalDays = 21;
	}

	public class QuantCalendarRequest
	{
		// Add earnings for the symbols in the user's watchlists. Null: use the user's saved choice; a value is saved.
		public bool? IncludeWatchlists { get; set; }
	}

	public class QuantCalendarResponse
	{
		public List<QuantCalendarEvent> Events { get; set; } = new List<QuantCalendarEvent>();
		public DateTime Today { get; set; }                // New York date the days are counted from
		public bool IncludeWatchlists { get; set; }        // the choice used (the saved one when the request had none)
		public DateTime AtUtc { get; set; }
		public string Note { get; set; } = "";
		public string Error { get; set; } = "";
	}
}
