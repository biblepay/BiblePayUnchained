using BBP.CORE.API.Internal;
using BBP.OPTIONS.API.Utilities.TastyTrade;
using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBPModelShared.Analysis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text;
using static Options.DB;
using static BBP.CORE.API.Internal.BaseApiController;

namespace bbp.options.api.Controllers;

// Every endpoint here uses the API's own TastyTrade account (positions, orders), so all of them require a
// signed-in user listed in bms.conf "quant_live_positions_users".
[ApiController]
[RequireBrokerOwner]
public class TastyTradeController
{
    public TastyTradeController()
    {
    }
    public static dynamic Des<T>(string json)
    {
        dynamic z = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json);
        return z;
    }


    public static bool IsTestNet = false;
    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/GetRefreshToken")]
    public async Task<string> GetRefreshToken()
    {
        ConfigKey ckAT = await TastyTradeOAuth.GetRefreshToken(IsTestNet);
        return "1";
    }

    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/GetSingleAccount")]
    public async Task<string> GetSingleAccount()
    {
        IsTestNet = false;
        await TastyTradeOAuth.GetRefreshToken(IsTestNet);
        string sAcctNum = TastyTradeOAuth.GetAcctNum(IsTestNet);
        CustomerAccount ca0 = await TastyTradeOAuth.GetAccountInfo(IsTestNet, sAcctNum);
        AccountBalance ca1 = await TastyTradeOAuth.GetAccountBalance(IsTestNet, sAcctNum);
        return "1";
    }

    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/GetPositions")]
    public async Task<string> GetPositions()
    {
        await TastyTradeOAuth.GetRefreshToken(IsTestNet);


        // Test getting the tesla chain
        TastyChain t = await TastyTradeOAuth.GetOptionChain(false, "TSLA");
        string s1 = Newtonsoft.Json.JsonConvert.SerializeObject(t);
        string s2 = BMSCommon.HexadecimalEncoding.StringToHex(s1);



        TastyPositionData p = await TastyTradeOAuth.GetAccountPositions(IsTestNet, TastyTradeOAuth.GetAcctNum(IsTestNet));
        string sOut = Newtonsoft.Json.JsonConvert.SerializeObject(p);
        string sData = BMSCommon.HexadecimalEncoding.StringToHex(sOut);



        return sData;
    }


    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/GetChain")]
    public async Task<string> GetChain([FromHeader] string body)
    {
        OptionRequest or = Des<OptionRequest>(body);
        await TastyTradeOAuth.GetRefreshToken(or.TestNet);
        TastyChain t = await TastyTradeOAuth.GetOptionChain(or.TestNet, or.Symbol);
        string sOut = Newtonsoft.Json.JsonConvert.SerializeObject(t);
        string sData = BMSCommon.HexadecimalEncoding.StringToHex(sOut);
        return sData;
    }



    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/GetMarketData")]
    public async Task<string> GetMarketData([FromHeader] string body)
    {
        List<OptionRequest> or = Des<List<OptionRequest>>(body);
        await TastyTradeOAuth.GetRefreshToken(or[0].TestNet);
        TastyMarketData t = await TastyTradeOAuth.GetMarketData(or[0].TestNet, or);
        string sOut = Newtonsoft.Json.JsonConvert.SerializeObject(t);
        string sData = BMSCommon.HexadecimalEncoding.StringToHex(sOut);
        return sData;
    }



    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/SubmitTastyOrder")]
    public async Task<string> SubmitTastyOrder([FromHeader] string body)
    {
        AnalysisPosition ap = Des<AnalysisPosition>(body);
        string sAcctNum = TastyTradeOAuth.GetAcctNum(IsTestNet);
        await TastyTradeOAuth.GetRefreshToken(IsTestNet);
        TastyOrder tastyOrder = new TastyOrder();

        foreach (PriceB l in ap.Legs)
        {
            TastyOrderLeg tol = new TastyOrderLeg();
            tol.instrumenttype = "Equity Option";
            tol.symbol = TastyOrder.GetOpraCode(l.Symbol, l.Expiration, l.Type, l.Strike);
            tol.quantity = Math.Abs(l.Quantity);
            tol.action = tol.quantity > 0 ? "Buy to Open" : "Sell to Open";
            tastyOrder.legs.Add(tol);
        }

        tastyOrder.timeinforce = "Day";
        tastyOrder.price = ap.submitPrice;
        tastyOrder.priceeffect = ap.submitPrice > 0 ? "Debit" : "Credit";
        tastyOrder.ordertype = "Limit";
        tastyOrder.source = "API-TRADER-1.0";

        TastyBuyingPowerEffect tbpee = await TastyTradeOAuth.PostOrder(IsTestNet, tastyOrder, sAcctNum);
        string s = Newtonsoft.Json.JsonConvert.SerializeObject(tbpee);
        string sData = BMSCommon.HexadecimalEncoding.StringToHex(s);
        return sData;
    }




    // Places a real order on the server's TastyTrade account: answers only local calls with a debugger attached (404 otherwise).
    [DebugLocalOnly]
    [HttpPost]
    [Route("api/tastytrade/SubmitTestOrder")]
    public async Task<string> SubmitTestOrder()
    {
        string sAcctNum = TastyTradeOAuth.GetAcctNum(IsTestNet);
        await TastyTradeOAuth.GetRefreshToken(IsTestNet);

        // fake tsla vertical order.
        TastyOrder ord1 = new TastyOrder();
        TastyOrderLeg l1 = new TastyOrderLeg();
        l1.instrumenttype = "Equity Option";
        DateTime dtExpMar = Utils.ThirdFriday(Convert.ToDateTime("3-15-2026"));
        DateTime dtExpApr = Utils.ThirdFriday(Convert.ToDateTime("4-15-2026"));

        l1.symbol = TastyOrder.GetOpraCode("AAPL", dtExpMar, "C", 270);

        l1.quantity = 5;
        l1.action = "Sell to Open";

        TastyOrderLeg l2 = new TastyOrderLeg();
        l2.instrumenttype = "Equity Option";
        l2.symbol = TastyOrder.GetOpraCode("AAPL", dtExpApr, "C", 270);

        l2.quantity = 5;
        l2.action = "Buy to Open";

        ord1.legs.Add(l1);
        ord1.legs.Add(l2);
        ord1.timeinforce = "Day";
        ord1.price = 1.75;
        ord1.priceeffect = "Debit";
        ord1.ordertype = "Limit";
        ord1.source = "API-TRADER-1.0";

        TastyBuyingPowerEffect tbpee = await TastyTradeOAuth.PostOrder(IsTestNet, ord1, sAcctNum);
        string s = Newtonsoft.Json.JsonConvert.SerializeObject(tbpee);

        return s;

        return "1";
    }

    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/SaveOrderSpread")]
    public async Task<BBPModelShared.BBPResult> SaveOrderSpread([FromHeader] string body)
    {
        AnalysisPosition v = Des<AnalysisPosition>(body);
        BBPModelShared.BBPResult b = new BBPModelShared.BBPResult();
        bool f = Options.DB.Financial.UpsertAnalysisPosition(v, "TastyPosition");
        b.Success = f;
        string s = Newtonsoft.Json.JsonConvert.SerializeObject(b);
        return b;
    }



    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/SaveAnalysisSpread")]
    public async Task<BBPModelShared.BBPResult> SaveAnalysisSpread([FromHeader] string body)
    {
        AnalysisPosition v = Des<AnalysisPosition>(body);
        BBPModelShared.BBPResult b = new BBPModelShared.BBPResult();
        bool f = Options.DB.Financial.UpsertAnalysisPosition(v, "AnalysisPosition");
        b.Success = f;
        string s = Newtonsoft.Json.JsonConvert.SerializeObject(b);
        return b;
    }

    [DebugLocalOnly]   // retired with the old Options Analyzer (2026-12-12); the Quant product uses QuantApiController
    [HttpPost]
    [Route("api/tastytrade/RetrieveAnalysisPosition")]
    public async Task<List<AnalysisPosition>> RetrieveAnalysisPosition([FromHeader] string body)
    {
        OptionRequest v = Des<OptionRequest>(body);
        List<AnalysisPosition> l = Options.DB.Financial.RetrieveAnalysisPosition(v);
        return l;
    }


}
