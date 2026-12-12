using BBPModelShared.Quant;
using System;
using System.Linq;
using System.Threading.Tasks;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
	// Quant product: market data from BBP.CORE.API (api/quant/*), which gets it from TastyTrade.
	// Goes through core.ReturnObject, so every call carries the temple signature and the user's session.
	// Models are shared with the API: BBPModelShared/Quant/QuantModels.cs.
	public static class Quant
	{
		public static async Task<QuantQuoteResponse> GetQuotes(params string[] symbols)
		{
			QuantQuoteRequest req = new QuantQuoteRequest();
			req.Symbols = symbols.ToList();
			try
			{
				QuantQuoteResponse r = await core.ReturnObject<QuantQuoteResponse>("quant/GetQuotes", req);
				return r ?? new QuantQuoteResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantQuoteResponse { Error = ex.Message };
			}
		}

		// ---- Analyzer positions: the signed-in user's simulated orders per underlying. Every call returns them all. ----

		public static Task<QuantAnalysisResponse> GetAnalysis(string sUnderlying)
		{
			return Analysis("quant/GetAnalysis", new QuantAnalysisRequest { Underlying = sUnderlying });
		}

		// Empty order.Id: a new order.
		public static Task<QuantAnalysisResponse> SaveAnalysisOrder(QuantAnalysisOrder order)
		{
			return Analysis("quant/SaveAnalysisOrder", new QuantAnalysisRequest { Underlying = order.Underlying, Order = order });
		}

		public static Task<QuantAnalysisResponse> DeleteAnalysisOrder(string sUnderlying, string sOrderId)
		{
			return Analysis("quant/DeleteAnalysisOrder", new QuantAnalysisRequest { Underlying = sUnderlying, OrderId = sOrderId });
		}

		// Live broker option positions on the underlying (Source = ACTUAL), grouped into positions of up to 4 legs.
		public static Task<QuantAnalysisResponse> GetLivePositions(string sUnderlying)
		{
			return Analysis("quant/GetLivePositions", new QuantAnalysisRequest { Underlying = sUnderlying });
		}

		// What the signed-in user may do beyond read-only use (live positions; placing orders).
		public static async Task<QuantAccessResponse> GetAccess()
		{
			try
			{
				QuantAccessResponse r = await core.ReturnObject<QuantAccessResponse>("quant/GetAccess", new QuantAnalysisRequest());
				return r ?? new QuantAccessResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantAccessResponse { Error = ex.Message };
			}
		}

		// ---------------- the user's Quant settings ----------------

		public static async Task<QuantUserSettings> GetUserSettings()
		{
			try
			{
				QuantUserSettings r = await core.ReturnObject<QuantUserSettings>("quant/GetUserSettings", new QuantUserSettings());
				return r ?? new QuantUserSettings { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantUserSettings { Error = ex.Message };
			}
		}

		public static async Task<QuantUserSettings> SaveUserSettings(QuantUserSettings s)
		{
			try
			{
				QuantUserSettings r = await core.ReturnObject<QuantUserSettings>("quant/SaveUserSettings", s);
				return r ?? new QuantUserSettings { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantUserSettings { Error = ex.Message };
			}
		}

		// ---------------- real orders (broker owner only) ----------------

		// Dry run at the broker: open / close actions, buying power, fees, warnings. Sends nothing.
		public static async Task<QuantOrderPreviewResponse> PreviewOrder(QuantOrder order)
		{
			try
			{
				QuantOrderPreviewResponse r = await core.ReturnObject<QuantOrderPreviewResponse>("quant/PreviewOrder", new QuantLiveOrderRequest { Order = order });
				return r ?? new QuantOrderPreviewResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantOrderPreviewResponse { Error = ex.Message };
			}
		}

		// Sends the order for real. sClientOrderId: a new GUID per Review (the trade's id; a repeat is refused).
		public static Task<QuantWorkingOrdersResponse> PlaceOrder(QuantOrder order, string sClientOrderId)
		{
			return LiveOrder("quant/PlaceOrder", new QuantLiveOrderRequest { Order = order, ClientOrderId = sClientOrderId },
				"No answer from the API: the order may have been sent. Check the Orders tab before sending it again.");
		}

		public static Task<QuantWorkingOrdersResponse> ReplaceOrder(string sWorkingOrderId, decimal dNewPrice)
		{
			return LiveOrder("quant/ReplaceOrder", new QuantLiveOrderRequest { WorkingOrderId = sWorkingOrderId, NewPrice = dNewPrice },
				"No answer from the API: the price may have changed. Refresh the Orders tab.");
		}

		public static Task<QuantWorkingOrdersResponse> CancelOrder(string sWorkingOrderId)
		{
			return LiveOrder("quant/CancelOrder", new QuantLiveOrderRequest { WorkingOrderId = sWorkingOrderId },
				"No answer from the API: the order may have been cancelled. Refresh the Orders tab.");
		}

		// Auto-work: the API gives StepPercent every IntervalSeconds while the order is live, up to Cap.
		public static Task<QuantWorkingOrdersResponse> StartAutoWork(string sWorkingOrderId, QuantAutoWork settings)
		{
			return LiveOrder("quant/StartAutoWork", new QuantLiveOrderRequest { WorkingOrderId = sWorkingOrderId, AutoWork = settings }, "");
		}

		public static Task<QuantWorkingOrdersResponse> StopAutoWork(string sWorkingOrderId)
		{
			return LiveOrder("quant/StopAutoWork", new QuantLiveOrderRequest { WorkingOrderId = sWorkingOrderId },
				"No answer from the API: auto-work may still be on. Refresh the Orders tab.");
		}

		// History tab: filled option orders at the broker over the last nDays (optionally one underlying).
		public static async Task<QuantWorkingOrdersResponse> GetOrderHistory(int nDays, string sUnderlying, bool fOpenOnly = false)
		{
			try
			{
				QuantWorkingOrdersResponse r = await core.ReturnObject<QuantWorkingOrdersResponse>("quant/GetOrderHistory",
					new QuantOrderHistoryRequest { Days = nDays, Underlying = sUnderlying ?? "", OpenOnly = fOpenOnly });
				return r ?? new QuantWorkingOrdersResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantWorkingOrdersResponse { Error = ex.Message };
			}
		}

		// The closing legs for a filled order; fMax sizes it to everything the account still holds of that spread.
		public static async Task<QuantClosingOrderResponse> GetClosingOrder(QuantWorkingOrder filled, bool fMax)
		{
			try
			{
				QuantClosingOrderResponse r = await core.ReturnObject<QuantClosingOrderResponse>("quant/GetClosingOrder",
					new QuantClosingOrderRequest { Account = filled.Account, Legs = filled.Legs, MaxQuantity = fMax });
				return r ?? new QuantClosingOrderResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantClosingOrderResponse { Error = ex.Message };
			}
		}

		// Toolbox, Lighten Position: the proposed trim of the position (sends nothing).
		public static async Task<QuantLightenResponse> GetLightenTrade(QuantLightenRequest req)
		{
			try
			{
				QuantLightenResponse r = await core.ReturnObject<QuantLightenResponse>("quant/GetLightenTrade", req);
				return r ?? new QuantLightenResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantLightenResponse { Error = ex.Message };
			}
		}

		// Toolbox, Close Entire Position: the closing orders for everything held in one symbol (sends nothing).
		public static async Task<QuantCloseAllResponse> GetCloseAllTrades(QuantCloseAllRequest req)
		{
			try
			{
				QuantCloseAllResponse r = await core.ReturnObject<QuantCloseAllResponse>("quant/GetCloseAllTrades", req);
				return r ?? new QuantCloseAllResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCloseAllResponse { Error = ex.Message };
			}
		}

		// Get Me Out: remember the trades a run sent, then its fill cost report (sBatchId "" = the latest run).
		public static async Task<QuantCloseReportResponse> RecordCloseBatch(QuantCloseBatchRequest req)
		{
			try
			{
				QuantCloseReportResponse r = await core.ReturnObject<QuantCloseReportResponse>("quant/RecordCloseBatch", req);
				return r ?? new QuantCloseReportResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCloseReportResponse { Error = ex.Message };
			}
		}

		public static async Task<QuantCloseReportResponse> GetCloseReport(string sBatchId)
		{
			try
			{
				QuantCloseReportResponse r = await core.ReturnObject<QuantCloseReportResponse>("quant/GetCloseReport", new QuantCloseReportRequest { BatchId = sBatchId ?? "" });
				return r ?? new QuantCloseReportResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCloseReportResponse { Error = ex.Message };
			}
		}

		// The user's orders (working, or changed in the last day), synced with the broker.
		public static Task<QuantWorkingOrdersResponse> GetWorkingOrders()
		{
			return LiveOrder("quant/GetWorkingOrders", new QuantLiveOrderRequest(), "");
		}

		private static async Task<QuantWorkingOrdersResponse> LiveOrder(string sMethod, QuantLiveOrderRequest req, string sNoAnswer)
		{
			try
			{
				QuantWorkingOrdersResponse r = await core.ReturnObject<QuantWorkingOrdersResponse>(sMethod, req);
				return r ?? new QuantWorkingOrdersResponse { Error = sNoAnswer != "" ? sNoAnswer : "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantWorkingOrdersResponse { Error = sNoAnswer != "" ? sNoAnswer + " (" + ex.Message + ")" : ex.Message };
			}
		}

		// Latest headlines for a symbol, newest first.
		public static async Task<QuantNewsResponse> GetNews(string sSymbol)
		{
			try
			{
				QuantNewsResponse r = await core.ReturnObject<QuantNewsResponse>("quant/GetNews", new QuantNewsRequest { Symbol = sSymbol });
				return r ?? new QuantNewsResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantNewsResponse { Error = ex.Message };
			}
		}

		// A readable copy of one article from GetNews (captured by the API, since most sites can't be framed).
		public static async Task<QuantArticleResponse> GetArticle(string sUrl)
		{
			try
			{
				QuantArticleResponse r = await core.ReturnObject<QuantArticleResponse>("quant/GetArticle", new QuantNewsRequest { Url = sUrl });
				return r ?? new QuantArticleResponse { Url = sUrl, Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantArticleResponse { Url = sUrl, Error = ex.Message };
			}
		}

		// Dividend yield and IV rank of an underlying.
		public static async Task<QuantMarketMetricsResponse> GetMarketMetrics(string sUnderlying)
		{
			try
			{
				QuantMarketMetricsResponse r = await core.ReturnObject<QuantMarketMetricsResponse>("quant/GetMarketMetrics", new QuantAnalysisRequest { Underlying = sUnderlying });
				return r ?? new QuantMarketMetricsResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantMarketMetricsResponse { Error = ex.Message };
			}
		}

		// Scan tab: the lists that can be scanned (the user's watchlists, TastyTrade's public ones).
		public static async Task<QuantScanUniversesResponse> GetScanUniverses()
		{
			try
			{
				QuantScanUniversesResponse r = await core.ReturnObject<QuantScanUniversesResponse>("quant/GetScanUniverses", new QuantScanRequest());
				return r ?? new QuantScanUniversesResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantScanUniversesResponse { Error = ex.Message };
			}
		}

		// Market metrics for every symbol of one list (sUniverse: a QuantScanUniverse.Key).
		public static async Task<QuantScanResponse> RunScan(string sUniverse)
		{
			try
			{
				QuantScanResponse r = await core.ReturnObject<QuantScanResponse>("quant/RunScan", new QuantScanRequest { Universe = sUniverse });
				return r ?? new QuantScanResponse { Universe = sUniverse, Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantScanResponse { Universe = sUniverse, Error = ex.Message };
			}
		}

		// Scan tab: the user's saved list and filters.
		// Hard-to-borrow put-call parity scan of a list (see QuantParityRow).
		public static async Task<QuantParityResponse> RunParityScan(string sUniverse, bool fIncludeEasy, double dPriceMin)
		{
			try
			{
				QuantParityResponse r = await core.ReturnObject<QuantParityResponse>("quant/RunParityScan",
					new QuantParityRequest { Universe = sUniverse, IncludeEasy = fIncludeEasy, PriceMin = dPriceMin });
				return r ?? new QuantParityResponse { Universe = sUniverse, Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantParityResponse { Universe = sUniverse, Error = ex.Message };
			}
		}

		// CANSLIM growth scan (see QuantCanslimRow): SEC fundamentals, TastyTrade metrics and candles.
		public static async Task<QuantCanslimResponse> RunCanslimScan(QuantCanslimRequest req)
		{
			try
			{
				QuantCanslimResponse r = await core.ReturnObject<QuantCanslimResponse>("quant/RunCanslimScan", req);
				return r ?? new QuantCanslimResponse { Universe = req.Universe, Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCanslimResponse { Universe = req.Universe, Error = ex.Message };
			}
		}

		public static async Task<QuantScanSettings> GetScanSettings()
		{
			try
			{
				QuantScanSettings r = await core.ReturnObject<QuantScanSettings>("quant/GetScanSettings", new QuantScanSettings());
				return r ?? new QuantScanSettings { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantScanSettings { Error = ex.Message };
			}
		}

		public static async Task<QuantScanSettings> SaveScanSettings(QuantScanSettings s)
		{
			try
			{
				QuantScanSettings r = await core.ReturnObject<QuantScanSettings>("quant/SaveScanSettings", s);
				return r ?? new QuantScanSettings { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantScanSettings { Error = ex.Message };
			}
		}

		// Calendar tab: expirations of held options, earnings and ex-dividend dates (broker owner only).
		// fIncludeWatchlists: null uses the user's saved choice; a value is saved as the new choice.
		public static async Task<QuantCalendarResponse> GetCalendar(bool? fIncludeWatchlists)
		{
			try
			{
				QuantCalendarResponse r = await core.ReturnObject<QuantCalendarResponse>("quant/GetCalendar",
					new QuantCalendarRequest { IncludeWatchlists = fIncludeWatchlists });
				return r ?? new QuantCalendarResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCalendarResponse { Error = ex.Message };
			}
		}

		// Summary tab: every position held, by underlying, with live Greeks and P/L (broker owner only).
		public static async Task<QuantSummaryResponse> GetPositionSummary()
		{
			try
			{
				QuantSummaryResponse r = await core.ReturnObject<QuantSummaryResponse>("quant/GetPositionSummary", new QuantScanRequest());
				return r ?? new QuantSummaryResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantSummaryResponse { Error = ex.Message };
			}
		}

		private static async Task<QuantAnalysisResponse> Analysis(string sEndPoint, QuantAnalysisRequest req)
		{
			try
			{
				QuantAnalysisResponse r = await core.ReturnObject<QuantAnalysisResponse>(sEndPoint, req);
				return r ?? new QuantAnalysisResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantAnalysisResponse { Error = ex.Message };
			}
		}

		// TIMM snapshot: market mids of the expirations nearest each number of days, strikes inside the band.
		public static async Task<QuantTimmResponse> GetTimmSurface(QuantTimmRequest req)
		{
			try
			{
				QuantTimmResponse r = await core.ReturnObject<QuantTimmResponse>("quant/GetTimmSurface", req);
				return r ?? new QuantTimmResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantTimmResponse { Error = ex.Message };
			}
		}

		// All expirations, with strikes for one of them (sExpirationKey empty: the API picks the nearest).
		public static async Task<QuantOptionChainResponse> GetOptionChain(string sSymbol, string sExpirationKey)
		{
			QuantOptionChainRequest req = new QuantOptionChainRequest { Symbol = sSymbol, ExpirationKey = sExpirationKey ?? "" };
			try
			{
				QuantOptionChainResponse r = await core.ReturnObject<QuantOptionChainResponse>("quant/GetOptionChain", req);
				return r ?? new QuantOptionChainResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantOptionChainResponse { Error = ex.Message };
			}
		}

		// Chart bars; sRange is one of QuantCandleResponse.Ranges (1D, 5D, 1M, 3M, 6M, 1Y, 5Y).
		public static async Task<QuantCandleResponse> GetCandles(string sSymbol, string sRange)
		{
			QuantCandleRequest req = new QuantCandleRequest { Symbol = sSymbol, Range = sRange };
			try
			{
				QuantCandleResponse r = await core.ReturnObject<QuantCandleResponse>("quant/GetCandles", req);
				return r ?? new QuantCandleResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantCandleResponse { Error = ex.Message };
			}
		}

		// ---- Watchlists: the signed-in user's own lists. Every call returns all of the user's lists. ----

		public static Task<QuantWatchlistResponse> GetWatchlists()
		{
			return Watchlist("quant/GetWatchlists", new QuantWatchlistRequest());
		}

		public static Task<QuantWatchlistResponse> CreateWatchlist(string sName)
		{
			return Watchlist("quant/CreateWatchlist", new QuantWatchlistRequest { Name = sName });
		}

		public static Task<QuantWatchlistResponse> RenameWatchlist(string sWatchlistId, string sName)
		{
			return Watchlist("quant/RenameWatchlist", new QuantWatchlistRequest { WatchlistId = sWatchlistId, Name = sName });
		}

		public static Task<QuantWatchlistResponse> DeleteWatchlist(string sWatchlistId)
		{
			return Watchlist("quant/DeleteWatchlist", new QuantWatchlistRequest { WatchlistId = sWatchlistId });
		}

		public static Task<QuantWatchlistResponse> AddWatchlistSymbol(string sWatchlistId, string sSymbol)
		{
			return Watchlist("quant/AddWatchlistSymbol", new QuantWatchlistRequest { WatchlistId = sWatchlistId, Symbol = sSymbol });
		}

		public static Task<QuantWatchlistResponse> RemoveWatchlistSymbol(string sWatchlistId, string sSymbol)
		{
			return Watchlist("quant/RemoveWatchlistSymbol", new QuantWatchlistRequest { WatchlistId = sWatchlistId, Symbol = sSymbol });
		}

		private static async Task<QuantWatchlistResponse> Watchlist(string sEndPoint, QuantWatchlistRequest req)
		{
			try
			{
				QuantWatchlistResponse r = await core.ReturnObject<QuantWatchlistResponse>(sEndPoint, req);
				return r ?? new QuantWatchlistResponse { Error = "No response from the API." };
			}
			catch (Exception ex)
			{
				return new QuantWatchlistResponse { Error = ex.Message };
			}
		}
	}
}
