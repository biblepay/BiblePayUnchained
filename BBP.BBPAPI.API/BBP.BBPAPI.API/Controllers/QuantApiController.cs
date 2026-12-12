using BBP.CORE.API.Brokerage.Data;
using BBP.CORE.API.Brokerage.TastyTrade;
using BBP.CORE.API.Internal;
using BBPModelShared.Quant;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using static BBP.CORE.API.Internal.BaseApiController;

namespace bbp.core.api.Controllers;

// Production endpoints for the Quant page in WIDGET.UI. Callers must be signed-in Widget users ([RequireUser]:
// temple signature + session token), called through BBPClientApi/Interface/Quant.cs.
// (The debug-only proofs live in QuantController under /api/quant/test.)
[ApiController]
public class QuantApiController
{
    private const bool TestNet = false;   // the cert sandbox does not serve market data
    private static readonly Regex SymbolPattern = new Regex(@"^[A-Z0-9./ ]{1,32}$");

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetQuotes")]
    public async Task<QuantQuoteResponse> GetQuotes([FromHeader] string body)
    {
        var resp = new QuantQuoteResponse();
        try
        {
            QuantQuoteRequest req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantQuoteRequest>(body ?? "") ?? new QuantQuoteRequest();
            List<string> symbols = req.Symbols
                .Select(s => (s ?? "").Trim().ToUpperInvariant())
                .Where(s => SymbolPattern.IsMatch(s))
                .Distinct()
                .Take(100)   // TastyTrade's limit per request
                .ToList();
            if (symbols.Count == 0)
            {
                resp.Error = "No valid symbols.";
                return resp;
            }

            // Served from the live stream (MarketDataHub). Asking also keeps each symbol subscribed for another minute.
            int nDelay = BBP.CORE.API.Brokerage.QuantSettings.DelaySeconds;
            var quotes = MarketDataHub.Instance?.GetQuotes(symbols, nDelay) ?? new List<QuantQuote>();

            // A symbol just subscribed has no streamed data for a second or two: fill it from a REST snapshot,
            // so the first view is never empty. (Not when delaying: REST quotes are real-time.)
            // Stocks/ETFs only: option streamer symbols (.SPXW...) and indexes aren't REST equity symbols; the stream fills
            // those in a moment later. A failed fallback must not lose the streamed quotes.
            var missing = symbols.Where(s => !s.StartsWith(".") && !quotes.Any(q => q.Symbol == s)).ToList();
            if (missing.Count > 0 && nDelay == 0)
            {
                try
                {
                    var json = await TastyClient.GetQuotes(TestNet, missing);
                    var items = json["data"]?["items"];
                    if (items != null) quotes.AddRange(items.Select(TastyMappers.ToQuote));
                }
                catch (TastyApiException ex)
                {
                    BMSCommon.Common.Log("Quant GetQuotes fallback: " + ex.Message);
                }
            }

            // Return them in the order asked for.
            resp.Quotes = symbols.Select(s => quotes.FirstOrDefault(q => q.Symbol == s)).Where(q => q != null).Select(q => q!).ToList();
        }
        catch (TastyApiException ex)
        {
            BMSCommon.Common.Log("Quant GetQuotes: " + ex.Message);
            resp.Error = "Quote service error (" + ex.StatusCode + ").";
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetQuotes: " + ex.Message);
            resp.Error = "Quote service error.";
        }
        return resp;
    }

    // ---------------- Analyzer positions (per user and underlying) ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetAnalysis")]
    public QuantAnalysisResponse GetAnalysis([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Analysis(sTok, body, (u, r, resp) => { });

    [RequireUser]
    [HttpPost]
    [Route("api/quant/SaveAnalysisOrder")]
    public QuantAnalysisResponse SaveAnalysisOrder([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Analysis(sTok, body, (u, r, resp) =>
        {
            if (r.Order != null) r.Order.Underlying = r.Underlying;
            resp.SavedId = AnalysisStore.Save(u, r.Order);
        });

    [RequireUser]
    [HttpPost]
    [Route("api/quant/DeleteAnalysisOrder")]
    public QuantAnalysisResponse DeleteAnalysisOrder([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Analysis(sTok, body, (u, r, resp) => AnalysisStore.Delete(u, r.OrderId));

    // Access levels in Quant: every signed-in user can view symbols, charts, chains and news and run their own
    // simulations; live broker positions and real orders are only for the users in bms.conf
    // quant_live_positions_users (the TastyTrade token is still the API's own account).
    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetAccess")]
    public QuantAccessResponse GetAccess([FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantAccessResponse { Error = "Please sign in again." };
        bool fOwner = BBP.CORE.API.Brokerage.QuantSettings.LivePositionUsers.Contains(sUserId);
        return new QuantAccessResponse
        {
            LivePositions = fOwner,
            PlaceOrders = fOwner,
        };
    }

    // ---------------- The user's Quant settings (Home tab gear) ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetUserSettings")]
    public QuantUserSettings GetUserSettings([FromHeader(Name = "x-user-id")] string sTok) =>
        UserSettings(sTok, u => UserSettingsStore.Get(u));

    [RequireUser]
    [HttpPost]
    [Route("api/quant/SaveUserSettings")]
    public QuantUserSettings SaveUserSettings([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        UserSettings(sTok, u => UserSettingsStore.Save(u, Newtonsoft.Json.JsonConvert.DeserializeObject<QuantUserSettings>(body ?? "")));

    private static QuantUserSettings UserSettings(string sTok, Func<string, QuantUserSettings> action)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantUserSettings { Error = "Please sign in again." };
        try
        {
            return action(sUserId);
        }
        catch (OrderException ex)
        {
            return new QuantUserSettings { Error = ex.Message };
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant user settings: " + ex.Message);
            return new QuantUserSettings { Error = "Settings service error." };
        }
    }

    // ---------------- Real orders (broker owner only; see OrderService) ----------------

    // Dry run: the legs' open / close actions, buying power effect, fees and warnings. Sends nothing.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/PreviewOrder")]
    public async Task<QuantOrderPreviewResponse> PreviewOrder([FromHeader] string body)
    {
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantLiveOrderRequest>(body ?? "") ?? new QuantLiveOrderRequest();
            return await OrderService.Preview(req.Order);
        }
        catch (Exception ex)
        {
            return new QuantOrderPreviewResponse { Error = OrderError("PreviewOrder", ex) };
        }
    }

    // Sends a real order to TastyTrade.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/PlaceOrder")]
    public Task<QuantWorkingOrdersResponse> PlaceOrder([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("PlaceOrder", sTok, body, async (u, r) => (await OrderService.Place(u, r.ClientOrderId, r.Order)).Id);

    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/ReplaceOrder")]
    public Task<QuantWorkingOrdersResponse> ReplaceOrder([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("ReplaceOrder", sTok, body, async (u, r) => (await OrderService.Replace(u, r.WorkingOrderId, r.NewPrice)).Id);

    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/CancelOrder")]
    public Task<QuantWorkingOrdersResponse> CancelOrder([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("CancelOrder", sTok, body, async (u, r) => (await OrderService.Cancel(u, r.WorkingOrderId)).Id);

    // History tab: filled option orders at the broker (no sync of working orders: this is read-only).
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetOrderHistory")]
    public async Task<QuantWorkingOrdersResponse> GetOrderHistory([FromHeader] string body)
    {
        var resp = new QuantWorkingOrdersResponse();
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantOrderHistoryRequest>(body ?? "") ?? new QuantOrderHistoryRequest();
            resp.Orders = await HistoryService.Filled(req);
        }
        catch (Exception ex)
        {
            resp.Error = OrderError("GetOrderHistory", ex);
        }
        return resp;
    }

    // The closing order for a filled one (optionally sized to everything still held); sends nothing.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetClosingOrder")]
    public async Task<QuantClosingOrderResponse> GetClosingOrder([FromHeader] string body)
    {
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantClosingOrderRequest>(body ?? "");
            return await HistoryService.Closing(req);
        }
        catch (Exception ex)
        {
            return new QuantClosingOrderResponse { Error = OrderError("GetClosingOrder", ex) };
        }
    }

    // Toolbox, Lighten Position: proposes one order of up to 4 legs that trims the position; sends nothing.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetLightenTrade")]
    public async Task<QuantLightenResponse> GetLightenTrade([FromHeader] string body)
    {
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantLightenRequest>(body ?? "");
            return await LightenService.Build(req);
        }
        catch (Exception ex)
        {
            return new QuantLightenResponse { Error = OrderError("GetLightenTrade", ex) };
        }
    }

    // Toolbox, Close Entire Position: the closing orders (4 legs each while 4 are left) for everything held; sends nothing.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetCloseAllTrades")]
    public async Task<QuantCloseAllResponse> GetCloseAllTrades([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantCloseAllResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCloseAllRequest>(body ?? "");
            return await CloseService.Build(sUserId, req);
        }
        catch (Exception ex)
        {
            return new QuantCloseAllResponse { Error = OrderError("GetCloseAllTrades", ex) };
        }
    }

    // Get Me Out: remember the trades one run sent (for its fill cost report).
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/RecordCloseBatch")]
    public QuantCloseReportResponse RecordCloseBatch([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantCloseReportResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCloseBatchRequest>(body ?? "");
            CloseService.Record(sUserId, req);
            return new QuantCloseReportResponse { BatchId = req?.BatchId ?? "" };
        }
        catch (Exception ex)
        {
            return new QuantCloseReportResponse { Error = OrderError("RecordCloseBatch", ex) };
        }
    }

    // Get Me Out: the fill cost report of one run (or the latest), covering only that run's trades.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetCloseReport")]
    public async Task<QuantCloseReportResponse> GetCloseReport([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantCloseReportResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCloseReportRequest>(body ?? "");
            return await CloseService.Report(sUserId, req);
        }
        catch (Exception ex)
        {
            return new QuantCloseReportResponse { Error = OrderError("GetCloseReport", ex) };
        }
    }

    // Analyzer, TIMM line: market mids of the expirations nearest the times asked for (TimmService).
    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetTimmSurface")]
    public async Task<QuantTimmResponse> GetTimmSurface([FromHeader] string body)
    {
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantTimmRequest>(body ?? "");
            return await TimmService.Get(req);
        }
        catch (Exception ex)
        {
            return new QuantTimmResponse { Error = OrderError("GetTimmSurface", ex) };
        }
    }

    // Auto-work: the API steps the price toward a fill on its own, up to the user's cap (OrderService.AutoWorkTick).
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/StartAutoWork")]
    public Task<QuantWorkingOrdersResponse> StartAutoWork([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("StartAutoWork", sTok, body, async (u, r) => (await OrderService.StartAutoWork(u, r.WorkingOrderId, r.AutoWork)).Id);

    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/StopAutoWork")]
    public Task<QuantWorkingOrdersResponse> StopAutoWork([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("StopAutoWork", sTok, body, async (u, r) => (await OrderService.StopAutoWork(u, r.WorkingOrderId)).Id);

    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetWorkingOrders")]
    public Task<QuantWorkingOrdersResponse> GetWorkingOrders([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        LiveOrder("GetWorkingOrders", sTok, body, (u, r) => Task.FromResult(""));

    // Runs one order action, then returns the caller's orders synced with the broker (even after an error).
    private static async Task<QuantWorkingOrdersResponse> LiveOrder(string sName, string sTok, string body,
        Func<string, QuantLiveOrderRequest, Task<string>> action)
    {
        var resp = new QuantWorkingOrdersResponse();
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "")
        {
            resp.Error = "Please sign in again.";
            return resp;
        }
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantLiveOrderRequest>(body ?? "") ?? new QuantLiveOrderRequest();
            resp.ChangedId = await action(sUserId, req);
        }
        catch (Exception ex)
        {
            resp.Error = OrderError(sName, ex);
        }
        try
        {
            resp.Orders = await OrderService.Sync(sUserId);
        }
        catch (Exception ex)
        {
            string s = OrderError("GetWorkingOrders", ex);
            if (resp.Error == "") resp.Error = s;
        }
        return resp;
    }

    private static string OrderError(string sName, Exception ex)
    {
        if (ex is OrderException) return ex.Message;
        BMSCommon.Common.Log("Quant " + sName + ": " + ex.Message);
        if (ex is TastyApiException t) return "TastyTrade: " + t.BrokerMessage;
        return "Order service error.";
    }

    // Live option positions on the underlying, grouped into positions (Source = ACTUAL). Only for the BBP users listed
    // in bms.conf quant_live_positions_users: the TastyTrade token is still the API's own account.
    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetLivePositions")]
    public async Task<QuantAnalysisResponse> GetLivePositions([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        var resp = new QuantAnalysisResponse();
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "")
        {
            resp.Error = "Please sign in again.";
            return resp;
        }
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantAnalysisRequest>(body ?? "") ?? new QuantAnalysisRequest();
            resp.Underlying = (req.Underlying ?? "").Trim().ToUpperInvariant();
            if (!WatchSymbolPattern.IsMatch(resp.Underlying))
            {
                resp.Error = "Please pick a symbol.";
                return resp;
            }
            if (!BBP.CORE.API.Brokerage.QuantSettings.LivePositionUsers.Contains(sUserId))
            {
                BMSCommon.Common.Log("Quant GetLivePositions: not enabled for user " + sUserId);
                resp.Error = "Live positions aren't linked to your login yet (user id " + sUserId + ").";
                return resp;
            }
            resp.Orders = await PositionService.Get(TestNet, resp.Underlying);
        }
        catch (TastyApiException ex)
        {
            BMSCommon.Common.Log("Quant GetLivePositions: " + ex.Message);
            resp.Error = "Positions service error (" + ex.StatusCode + ").";
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetLivePositions: " + ex.Message);
            resp.Error = "Positions service error.";
        }
        return resp;
    }

    // ---------------- News (every signed-in user) ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetNews")]
    public async Task<QuantNewsResponse> GetNews([FromHeader] string body)
    {
        var resp = new QuantNewsResponse();
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantNewsRequest>(body ?? "") ?? new QuantNewsRequest();
            resp.Symbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
            if (!WatchSymbolPattern.IsMatch(resp.Symbol))
            {
                resp.Error = "Please pick a symbol.";
                return resp;
            }
            resp.Items = await BBP.CORE.API.Brokerage.News.ArticleReader.GetHeadlines(resp.Symbol);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetNews: " + ex.Message);
            resp.Error = "News service error.";
        }
        return resp;
    }

    // A readable copy of one of the articles GetNews listed (see ArticleReader).
    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetArticle")]
    public async Task<QuantArticleResponse> GetArticle([FromHeader] string body)
    {
        string sUrl = "";
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantNewsRequest>(body ?? "") ?? new QuantNewsRequest();
            sUrl = req.Url ?? "";
            return await BBP.CORE.API.Brokerage.News.ArticleReader.GetArticle(sUrl);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetArticle: " + ex.Message);
            return new QuantArticleResponse { Url = sUrl, Error = "Couldn't load this article; use Open original." };
        }
    }

    // Dividend yield (and IV rank) of an underlying, from TastyTrade market metrics.
    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetMarketMetrics")]
    public async Task<QuantMarketMetricsResponse> GetMarketMetrics([FromHeader] string body)
    {
        var resp = new QuantMarketMetricsResponse();
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantAnalysisRequest>(body ?? "") ?? new QuantAnalysisRequest();
            resp.Symbol = (req.Underlying ?? "").Trim().ToUpperInvariant();
            if (!WatchSymbolPattern.IsMatch(resp.Symbol))
            {
                resp.Error = "Please pick a symbol.";
                return resp;
            }
            var json = await TastyClient.GetMarketMetrics(TestNet, new[] { resp.Symbol });
            var item = (json["data"]?["items"] as Newtonsoft.Json.Linq.JArray)?.FirstOrDefault();
            if (item == null)
            {
                resp.Error = "No market metrics for " + resp.Symbol + ".";
                return resp;
            }
            resp.DividendYield = Num(item, "dividend-yield");
            // TastyTrade gives it as a fraction (0.0123); guard against a percent slipping through.
            if (resp.DividendYield > 0.25) resp.DividendYield /= 100.0;
            double? rank = Num(item, "implied-volatility-index-rank") ?? Num(item, "tw-implied-volatility-index-rank");
            resp.IvRank = rank.HasValue ? (rank <= 1 ? rank * 100 : rank) : null;
        }
        catch (TastyApiException ex)
        {
            BMSCommon.Common.Log("Quant GetMarketMetrics: " + ex.Message);
            resp.Error = "Market metrics service error (" + ex.StatusCode + ").";
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetMarketMetrics: " + ex.Message);
            resp.Error = "Market metrics service error.";
        }
        return resp;
    }

    // ---------------- Scanner (stage 1: market metrics of every symbol of a list) ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetScanUniverses")]
    public async Task<QuantScanUniversesResponse> GetScanUniverses([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantScanUniversesResponse { Error = "Please sign in again." };
        try
        {
            return await ScannerService.GetUniverses(TestNet, sUserId);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetScanUniverses: " + ex.Message);
            return new QuantScanUniversesResponse { Error = "Couldn't load the lists to scan." };
        }
    }

    [RequireUser]
    [HttpPost]
    [Route("api/quant/RunScan")]
    public async Task<QuantScanResponse> RunScan([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantScanResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantScanRequest>(body ?? "") ?? new QuantScanRequest();
            return await ScannerService.Run(TestNet, sUserId, (req.Universe ?? "").Trim());
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant RunScan: " + ex.Message);
            return new QuantScanResponse { Error = "Scan service error." };
        }
    }

    [RequireUser]
    [HttpPost]
    [Route("api/quant/RunParityScan")]
    public async Task<QuantParityResponse> RunParityScan([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantParityResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantParityRequest>(body ?? "") ?? new QuantParityRequest();
            return await ParityScanService.Run(TestNet, sUserId, (req.Universe ?? "").Trim(), req.IncludeEasy, Math.Max(0, req.PriceMin));
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant RunParityScan: " + ex.Message);
            return new QuantParityResponse { Error = "Parity scan service error." };
        }
    }

    [RequireUser]
    [HttpPost]
    [Route("api/quant/RunCanslimScan")]
    public async Task<QuantCanslimResponse> RunCanslimScan([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantCanslimResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCanslimRequest>(body ?? "") ?? new QuantCanslimRequest();
            return await CanslimService.Run(TestNet, sUserId, req);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant RunCanslimScan: " + ex.Message);
            return new QuantCanslimResponse { Error = "CANSLIM scan service error." };
        }
    }

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetScanSettings")]
    public QuantScanSettings GetScanSettings([FromHeader(Name = "x-user-id")] string sTok) =>
        ScanSettings(sTok, u => UserSettingsStore.GetScan(u));

    [RequireUser]
    [HttpPost]
    [Route("api/quant/SaveScanSettings")]
    public QuantScanSettings SaveScanSettings([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        ScanSettings(sTok, u => UserSettingsStore.SaveScan(u, Newtonsoft.Json.JsonConvert.DeserializeObject<QuantScanSettings>(body ?? "")));

    private static QuantScanSettings ScanSettings(string sTok, Func<string, QuantScanSettings> action)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantScanSettings { Error = "Please sign in again." };
        try
        {
            return action(sUserId);
        }
        catch (OrderException ex)
        {
            return new QuantScanSettings { Error = ex.Message };
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant scan settings: " + ex.Message);
            return new QuantScanSettings { Error = "Settings service error." };
        }
    }

    // ---------------- Summary tab: every position held, by symbol ----------------

    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetPositionSummary")]
    public async Task<QuantSummaryResponse> GetPositionSummary([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantSummaryResponse { Error = "Please sign in again." };
        try
        {
            var resp = await SummaryService.Get(TestNet);
            // Account balances only when this user turned them on (Home tab gear); otherwise never read or sent.
            QuantUserSettings us = UserSettingsStore.Get(sUserId);
            if (us.ShowNetLiquidation || us.ShowOptionBuyingPower)
                resp.Balances = await SummaryService.Balances(TestNet, us.ShowNetLiquidation, us.ShowOptionBuyingPower);
            return resp;
        }
        catch (Exception ex)
        {
            return new QuantSummaryResponse { Error = OrderError("GetPositionSummary", ex) };
        }
    }

    // Calendar tab: expirations of held options, earnings and ex-dividend dates.
    [RequireBrokerOwner]
    [HttpPost]
    [Route("api/quant/GetCalendar")]
    public async Task<QuantCalendarResponse> GetCalendar([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "") return new QuantCalendarResponse { Error = "Please sign in again." };
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCalendarRequest>(body ?? "") ?? new QuantCalendarRequest();
            bool fWatch;
            if (req.IncludeWatchlists.HasValue)
            {
                fWatch = req.IncludeWatchlists.Value;
                UserSettingsStore.SaveCalendarWatchlists(sUserId, fWatch);
            }
            else fWatch = UserSettingsStore.GetCalendarWatchlists(sUserId);
            return await CalendarService.Get(TestNet, sUserId, fWatch);
        }
        catch (Exception ex)
        {
            return new QuantCalendarResponse { Error = OrderError("GetCalendar", ex) };
        }
    }

    private static double? Num(Newtonsoft.Json.Linq.JToken j, string sKey)
    {
        string? s = j.Value<string>(sKey);
        return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) ? d : null;
    }

    // Runs one analysis action for the caller, then returns their orders for the underlying (even after an error).
    private static QuantAnalysisResponse Analysis(string sTok, string body, Action<string, QuantAnalysisRequest, QuantAnalysisResponse> action)
    {
        var resp = new QuantAnalysisResponse();
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "")
        {
            resp.Error = "Please sign in again.";
            return resp;
        }
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantAnalysisRequest>(body ?? "") ?? new QuantAnalysisRequest();
            req.Underlying = (req.Underlying ?? "").Trim().ToUpperInvariant();
            resp.Underlying = req.Underlying;
            action(sUserId, req, resp);
        }
        catch (AnalysisException ex)
        {
            resp.Error = ex.Message;
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant analysis: " + ex.Message);
            resp.Error = "Analysis service error.";
        }
        try
        {
            if (resp.Underlying != "")
            {
                var (orders, nExpired) = AnalysisStore.GetAll(sUserId, resp.Underlying);
                resp.Orders = orders;
                resp.ExpiredRemoved = nExpired;
            }
        }
        catch (AnalysisException ex)
        {
            if (resp.Error == "") resp.Error = ex.Message;
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant analysis load: " + ex.Message);
            if (resp.Error == "") resp.Error = "Analysis service error.";
        }
        return resp;
    }

    // ---------------- Option chain ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetOptionChain")]
    public async Task<QuantOptionChainResponse> GetOptionChain([FromHeader] string body)
    {
        var resp = new QuantOptionChainResponse();
        try
        {
            QuantOptionChainRequest req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantOptionChainRequest>(body ?? "") ?? new QuantOptionChainRequest();
            string sSymbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
            resp.Symbol = sSymbol;
            if (!WatchSymbolPattern.IsMatch(sSymbol))
            {
                resp.Error = "Please enter a symbol, e.g. SPY.";
                return resp;
            }
            return await OptionChainService.Get(TestNet, sSymbol, req.ExpirationKey ?? "");
        }
        catch (TastyApiException ex) when (ex.StatusCode == 404 || ex.StatusCode == 400)
        {
            resp.Error = "No options found for " + resp.Symbol + ".";
        }
        catch (TastyApiException ex)
        {
            BMSCommon.Common.Log("Quant GetOptionChain: " + ex.Message);
            resp.Error = "Option chain service error (" + ex.StatusCode + ").";
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetOptionChain: " + ex.Message);
            resp.Error = "Option chain service error.";
        }
        return resp;
    }

    // ---------------- Chart history ----------------

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetCandles")]
    public async Task<QuantCandleResponse> GetCandles([FromHeader] string body)
    {
        var resp = new QuantCandleResponse();
        try
        {
            QuantCandleRequest req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantCandleRequest>(body ?? "") ?? new QuantCandleRequest();
            string sSymbol = (req.Symbol ?? "").Trim().ToUpperInvariant();
            string sRange = (req.Range ?? "").Trim().ToUpperInvariant();
            if (!WatchSymbolPattern.IsMatch(sSymbol))
            {
                resp.Error = "Please pick a stock or ETF symbol.";
                return resp;
            }
            if (!CandleService.IsRange(sRange))
            {
                resp.Error = "Unknown chart range: " + sRange;
                return resp;
            }
            return await CandleService.Get(TestNet, sSymbol, sRange);
        }
        catch (TastyApiException ex)
        {
            BMSCommon.Common.Log("Quant GetCandles: " + ex.Message);
            resp.Error = "Chart service error (" + ex.StatusCode + ").";
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant GetCandles: " + ex.Message);
            resp.Error = ex is TimeoutException ? ex.Message : "Chart service error.";
        }
        return resp;
    }

    // ---------------- Watchlists (per user; the owner is always the session's user) ----------------

    private static readonly Regex WatchSymbolPattern = new Regex(@"^[A-Z][A-Z0-9./]{0,9}$");

    [RequireUser]
    [HttpPost]
    [Route("api/quant/GetWatchlists")]
    public Task<QuantWatchlistResponse> GetWatchlists([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, (u, r) => Task.CompletedTask, body);

    [RequireUser]
    [HttpPost]
    [Route("api/quant/CreateWatchlist")]
    public Task<QuantWatchlistResponse> CreateWatchlist([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, (u, r) => { WatchlistStore.Create(u, r.Name); return Task.CompletedTask; }, body);

    [RequireUser]
    [HttpPost]
    [Route("api/quant/RenameWatchlist")]
    public Task<QuantWatchlistResponse> RenameWatchlist([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, (u, r) => { WatchlistStore.Rename(u, r.WatchlistId, r.Name); return Task.CompletedTask; }, body);

    [RequireUser]
    [HttpPost]
    [Route("api/quant/DeleteWatchlist")]
    public Task<QuantWatchlistResponse> DeleteWatchlist([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, (u, r) => { WatchlistStore.Delete(u, r.WatchlistId); return Task.CompletedTask; }, body);

    [RequireUser]
    [HttpPost]
    [Route("api/quant/AddWatchlistSymbol")]
    public Task<QuantWatchlistResponse> AddWatchlistSymbol([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, async (u, r) =>
        {
            string s = await ValidateSymbol(r.Symbol);
            WatchlistStore.AddSymbol(u, r.WatchlistId, s);
        }, body);

    [RequireUser]
    [HttpPost]
    [Route("api/quant/RemoveWatchlistSymbol")]
    public Task<QuantWatchlistResponse> RemoveWatchlistSymbol([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok) =>
        Watchlist(sTok, (u, r) => { WatchlistStore.RemoveSymbol(u, r.WatchlistId, (r.Symbol ?? "").Trim().ToUpperInvariant()); return Task.CompletedTask; }, body);

    // Runs one watchlist action for the caller, then returns all of the caller's lists (even after an error, so the
    // client can redraw from the truth).
    private static async Task<QuantWatchlistResponse> Watchlist(string sTok, Func<string, QuantWatchlistRequest, Task> action, string body)
    {
        var resp = new QuantWatchlistResponse();
        string sUserId = SessionTokens.CallerId(sTok);
        if (sUserId == "")
        {
            resp.Error = "Please sign in again.";
            return resp;
        }
        try
        {
            var req = Newtonsoft.Json.JsonConvert.DeserializeObject<QuantWatchlistRequest>(body ?? "") ?? new QuantWatchlistRequest();
            await action(sUserId, req);
        }
        catch (WatchlistException ex)
        {
            resp.Error = ex.Message;
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant watchlist: " + ex.Message);
            resp.Error = "Watchlist service error.";
        }
        try
        {
            resp.Watchlists = WatchlistStore.GetAllOrCreateDefault(sUserId);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("Quant watchlist load: " + ex.Message);
            if (resp.Error == "") resp.Error = "Watchlist service error.";
        }
        return resp;
    }

    // Upper-cases the symbol and checks TastyTrade knows it (stocks and ETFs), so typos don't end up in a list.
    private static async Task<string> ValidateSymbol(string? sSymbol)
    {
        string s = (sSymbol ?? "").Trim().ToUpperInvariant();
        if (!WatchSymbolPattern.IsMatch(s)) throw new WatchlistException("Please enter a stock or ETF symbol, e.g. AAPL.");
        try
        {
            await TastyClient.GetEquity(TestNet, s);
        }
        catch (TastyApiException ex) when (ex.StatusCode == 404 || ex.StatusCode == 400)
        {
            throw new WatchlistException("Unknown symbol: " + s);
        }
        catch (TastyApiException)
        {
            throw new WatchlistException("Couldn't check " + s + " with the quote service right now; please try again.");
        }
        return s;
    }
}
