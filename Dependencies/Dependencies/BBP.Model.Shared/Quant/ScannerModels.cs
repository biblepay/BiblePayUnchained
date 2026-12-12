using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Scan tab, stage 1: TastyTrade market metrics (IV rank, IV percentile, term structure, liquidity, earnings...) for
	// every symbol of a list, filtered and sorted on the page. TastyTrade has no market-wide screener, so a scan always
	// starts from a list: one of TastyTrade's public watchlists, or one of the user's own.

	// A list to scan. Key: "pub:<name>" (TastyTrade public watchlist) or "wl:<id>" (the user's own watchlist).
	public class QuantScanUniverse
	{
		public string Key { get; set; } = "";
		public string Name { get; set; } = "";
		public string Group { get; set; } = "";     // "My watchlists" / "TastyTrade"
		public int Count { get; set; }
	}

	public class QuantScanUniversesResponse
	{
		public List<QuantScanUniverse> Universes { get; set; } = new List<QuantScanUniverse>();
		public string Error { get; set; } = "";
	}

	//   GetScanUniverses: none.   RunScan: Universe (a QuantScanUniverse.Key).
	public class QuantScanRequest
	{
		public string Universe { get; set; } = "";
	}

	// One symbol's metrics. Volatilities are in percent (23.5 = 23.5%); ranks and percentiles 0-100.
	public class QuantScanRow
	{
		public string Symbol { get; set; } = "";
		public double? IvIndex { get; set; }          // TastyTrade's IV index
		public double? IvRank { get; set; }
		public double? IvPercentile { get; set; }
		public double? Iv5dChange { get; set; }       // IV index change over 5 days, in vol points
		public double? Hv30 { get; set; }             // 30-day historical (realized) volatility
		public double? IvHv { get; set; }             // 30-day IV minus 30-day HV, vol points: > 0 = options rich
		public double? Iv30 { get; set; }             // term structure: IV interpolated at 30 and 90 days
		public double? Iv90 { get; set; }
		public double? Term { get; set; }             // Iv90 - Iv30: < 0 = backwardation (front month rich)
		public int? Liquidity { get; set; }           // TastyTrade's liquidity rating, 0-4 stars
		public double? Beta { get; set; }
		public double? CorrSpy { get; set; }          // 3-month correlation with SPY
		public double? DividendYield { get; set; }    // percent
		public DateTime? EarningsDate { get; set; }   // next expected report date
		public bool EarningsEstimated { get; set; }
		public double? MarketCap { get; set; }        // dollars
		public string Sector { get; set; } = "";
		public string Lendability { get; set; } = "";
		public double? BorrowRate { get; set; }       // percent
		public double? EpsActual { get; set; }        // last reported quarter's EPS, as TastyTrade has it
		public double? EpsConsensus { get; set; }     // and the consensus estimate for it
	}

	// The Scan tab's list and filters, saved per user (brokerage.UserSetting, as JSON) so the tab opens as it was left.
	//   GetScanSettings: nothing.  SaveScanSettings: the settings.  Both return the stored values.
	public class QuantScanSettings
	{
		public string Universe { get; set; } = "";
		public int IvRankMin { get; set; }
		public int IvPercentileMin { get; set; }
		public int LiquidityMin { get; set; }          // 0 = any
		public int Term { get; set; }                  // 0 any, 1 front rich (backwardation), 2 back rich (contango)
		public bool IvAboveHv { get; set; }
		public bool NoEarnings { get; set; }
		public int EarningsDays { get; set; } = 30;
		public string Find { get; set; } = "";
		public string SortColumn { get; set; } = "";   // the grid column's Name
		public bool SortDescending { get; set; } = true;
		public int ScanType { get; set; }              // 0 IV metrics, 1 hard-to-borrow parity, 2 CANSLIM growth
		public bool ParityIncludeEasy { get; set; }    // parity scan: also easy-to-borrow names
		public int ParityGapMin { get; set; }          // parity scan: |implied - broker borrow| at least this, points
		public bool ParityExecutableOnly { get; set; } // parity scan: only gaps that survive the bid/ask spread
		public int ParityPriceMin { get; set; } = 10;  // parity scan: underlying at least this, dollars (applied before the cap)
		public int ParityMaxRange { get; set; } = 50;  // parity scan: High - Low at most this, points (0 = any)
		public string CanslimUniverse { get; set; } = "sec:all";   // CANSLIM scan: its own list (default: every US SEC filer)
		public int CanslimEpsQ { get; set; } = 25;     // CANSLIM scan: minimums, percent (see QuantCanslimRequest)
		public int CanslimSalesQ { get; set; } = 25;
		public int CanslimEpsY { get; set; } = 25;
		public int CanslimRoe { get; set; } = 15;
		public bool CanslimUsOnly { get; set; } = true;
		public int CanslimAvgVolK { get; set; } = 300; // CANSLIM scan: 20-day average volume at least this, thousands of shares
		public int CanslimNearHigh { get; set; }       // CANSLIM scan: within this % of the 52-week high (0 = any)
		public string Error { get; set; } = "";
	}

	// ---------------- Scan type 2: hard-to-borrow put-call parity ----------------
	// When shares are hard to borrow, puts trade rich against calls (nobody can short the stock to arbitrage them), so
	// call - put drifts below S - K*e^(-rT). The scan turns that gap into the borrow rate the options imply:
	//   C - P = S*e^(-(q+b)T) - K*e^(-rT)   =>   b = -ln((C - P + K*e^(-rT)) / S) / T - q
	// from near-the-money strikes only (deep in-the-money puts carry early-exercise value). Rates are in percent.

	//   RunParityScan: Universe (a QuantScanUniverse.Key); IncludeEasy also scans easy-to-borrow names.
	public class QuantParityRequest
	{
		public string Universe { get; set; } = "";
		public bool IncludeEasy { get; set; }
		public double PriceMin { get; set; }          // skip underlyings below this before taking the first MaxCandidates
	}

	// One expiration: the implied borrow from the mids, and its range when crossing the spread
	// (Low from call ask - put bid, High from call bid - put ask).
	public class QuantParityExpiry
	{
		public DateTime Expiration { get; set; }
		public int Days { get; set; }
		public double? Implied { get; set; }
		public double? Low { get; set; }
		public double? High { get; set; }
		public int Strikes { get; set; }              // strikes that had two-sided call and put quotes
	}

	public class QuantParityRow
	{
		public string Symbol { get; set; } = "";
		public double? Price { get; set; }            // the underlying used
		public string Lendability { get; set; } = "";
		public double? BorrowRate { get; set; }       // the broker's borrow rate, percent; null = not published (hard-to-borrow names often show 0)
		public double? DividendYield { get; set; }    // percent, taken out of the implied borrow
		public int? Liquidity { get; set; }
		public DateTime? MainExpiration { get; set; } // the best-quoted expiration (then nearest 45 days): Implied, Low and High are its
		public int MainDays { get; set; }
		public double? Implied { get; set; }
		public double? Low { get; set; }
		public double? High { get; set; }
		public double? Range { get; set; }            // High - Low: how far the spread alone moves the implied borrow
		public double? Gap { get; set; }              // Implied - BorrowRate (null when the broker publishes no rate)
		public string Edge { get; set; } = "";        // "Reversal", "Conversion", "Within spread" or ""
		public List<QuantParityExpiry> Expiries { get; set; } = new List<QuantParityExpiry>();   // nearest 30, 60, 90 days
		public string Note { get; set; } = "";
	}

	public class QuantParityResponse
	{
		public string Universe { get; set; } = "";
		public string UniverseName { get; set; } = "";
		public List<QuantParityRow> Rows { get; set; } = new List<QuantParityRow>();
		public int Asked { get; set; }                // symbols in the list
		public int Candidates { get; set; }           // hard to borrow (or all, with IncludeEasy)
		public int Skipped { get; set; }              // candidates past the cap
		public int BelowPrice { get; set; }           // candidates under PriceMin
		public int NoOptions { get; set; }            // candidates with no usable expirations or quotes
		public double RatePct { get; set; }           // the risk-free rate used
		public DateTime AtUtc { get; set; }
		public string Error { get; set; } = "";
	}

	// ---------------- Scan type 3: CANSLIM growth ----------------
	// Fundamentals from SEC EDGAR (XBRL "frames": one figure for every filer per period, cached on the API server's
	// disk and refreshed weekly), market data from TastyTrade
	// (metrics, and daily candles for volume, the 52-week high and relative strength). Growth figures are percent,
	// against the same period a year earlier. The universe "sec:all" is every SEC filer with a ticker.

	//   RunCanslimScan: Universe, and the fundamental minimums every row must meet (percent).
	public class QuantCanslimRequest
	{
		public string Universe { get; set; } = "sec:all";
		public double EpsQMin { get; set; } = 25;     // C: latest quarter's EPS vs the same quarter a year ago
		public double SalesQMin { get; set; } = 25;   // latest quarter's revenue vs a year ago
		public double EpsYMin { get; set; } = 25;     // A: the last 12 months' EPS vs the 12 before
		public double RoeMin { get; set; } = 15;      // trailing net income / stockholders' equity (unknown ROE passes)
		public bool UsOnly { get; set; } = true;      // the filer's address is in the US
	}

	public class QuantCanslimRow
	{
		public string Symbol { get; set; } = "";
		public string Name { get; set; } = "";
		public double Score { get; set; }             // 0-100: the average percentile of EPS Q, sales Q, EPS Y, ROE and RS
		public DateTime? QuarterEnd { get; set; }     // the quarter EpsQ and SalesQ are from
		public double? Eps { get; set; }              // that quarter's diluted EPS
		public double? EpsYearAgo { get; set; }
		public double? EpsQ { get; set; }             // growth, percent (null: turned profitable, see Note)
		public double? EpsQPrior { get; set; }        // the quarter before's growth: EpsQ above it = accelerating
		public double? SalesQ { get; set; }
		public double? EpsY { get; set; }             // the last 12 months' EPS vs the 12 before (else the last fiscal year's)
		public double? EpsY1 { get; set; }            // the last fiscal year's EPS growth
		public double? EpsY2 { get; set; }            // the year before's (CANSLIM wants 3 up years)
		public double? Roe { get; set; }              // null: not in the SEC data, or negative equity
		public double? Surprise { get; set; }         // last quarter's EPS vs consensus, percent (TastyTrade)
		public double? Price { get; set; }
		public double? AvgVolume { get; set; }        // 20-day average, shares
		public double? FromHigh { get; set; }         // percent below the 52-week high (0 = at the high)
		public int? Rs { get; set; }                  // relative strength rating 1-99 among the rows (IBD-style weighting)
		public double? VsSpy { get; set; }            // the same weighted 12-month return minus SPY's, points
		public int? Liquidity { get; set; }           // TastyTrade's option liquidity rating
		public double? MarketCap { get; set; }
		public string Sector { get; set; } = "";
		public string Location { get; set; } = "";    // the filer's state or country (SEC), e.g. US-CA
		public string Note { get; set; } = "";
	}

	public class QuantCanslimResponse
	{
		public string Universe { get; set; } = "";
		public string UniverseName { get; set; } = "";
		public List<QuantCanslimRow> Rows { get; set; } = new List<QuantCanslimRow>();
		public int Asked { get; set; }                // symbols in the list
		public int WithFundamentals { get; set; }     // of those, with SEC figures
		public int PassedFundamentals { get; set; }   // meeting the minimums
		public int Charted { get; set; }              // given candles (the best by fundamentals, up to a cap)
		public string Market { get; set; } = "";      // M: SPY against its 50- and 200-day averages
		public DateTime FundamentalsAtUtc { get; set; }
		public DateTime AtUtc { get; set; }
		public string Error { get; set; } = "";
	}

	public class QuantScanResponse
	{
		public string Universe { get; set; } = "";
		public string UniverseName { get; set; } = "";
		public List<QuantScanRow> Rows { get; set; } = new List<QuantScanRow>();
		public int Asked { get; set; }                // symbols in the list (after dropping futures and crypto)
		public int Skipped { get; set; }              // symbols of the list that weren't scanned (futures, crypto, over the cap)
		public DateTime AtUtc { get; set; }
		public string Error { get; set; } = "";
	}
}
