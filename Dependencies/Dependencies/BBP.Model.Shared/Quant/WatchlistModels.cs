using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Per-user Quant watchlists, stored by BBP.CORE.API (tables brokerage.Watchlist / brokerage.WatchlistSymbol).
	// The owner is always the signed-in caller (from the session token), never a field the client sends.

	public class QuantWatchlist
	{
		public string Id { get; set; } = "";
		public string Name { get; set; } = "";
		public int SortOrder { get; set; }
		public List<string> Symbols { get; set; } = new List<string>();   // in display order
	}

	// One request shape for every watchlist call; each call uses the fields it needs:
	//   GetWatchlists: none.  CreateWatchlist: Name.  RenameWatchlist: WatchlistId, Name.  DeleteWatchlist: WatchlistId.
	//   AddWatchlistSymbol / RemoveWatchlistSymbol: WatchlistId, Symbol.
	public class QuantWatchlistRequest
	{
		public string WatchlistId { get; set; } = "";
		public string Name { get; set; } = "";
		public string Symbol { get; set; } = "";
	}

	// Every call returns the caller's full, current set of lists, so the client simply redraws.
	public class QuantWatchlistResponse
	{
		public List<QuantWatchlist> Watchlists { get; set; } = new List<QuantWatchlist>();
		public string Error { get; set; } = "";
	}
}
