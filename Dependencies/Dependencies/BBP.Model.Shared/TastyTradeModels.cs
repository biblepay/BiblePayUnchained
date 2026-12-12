using BBPModelShared.Analysis;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;


namespace BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels
{


    public class OptionRequest
    {
        public string Symbol { get; set; } = String.Empty;
        public bool TestNet { get; set; } = false;
        public string UserID { get; set; } = String.Empty;
    }

    public static class Functions
    {
        public static string ToDateOnlyStr(this DateTime o)
        {
            string sOut = o.ToString("MM/dd/yyyy");
            return sOut;
        }
        public static double GetDouble2(object o)
        {
            try
            {
                if (o == null) return 0;
                if (o.ToString() == "") return 0;
                double d = Convert.ToDouble(o.ToString());
                return d;
            }
            catch (Exception)
            {
                // Someone probably entered letters here
                return 0;
            }
        }
        public static double ToDouble2(this object o)
        {
            double d = GetDouble2(o);
            return d;
        }
    }


    public class TastyOrderLeg
    {
        [JsonProperty("instrument-type")]
        public string instrumenttype { get; set; }
        public string symbol { get; set; }
        public string action { get; set; }
        public double quantity { get; set; }
    }

    public class TastyOrder
    {
        public string source { get; set; }

        [JsonProperty("order-type")]
        public string ordertype { get; set; }

        [JsonProperty("time-in-force")]
        public string timeinforce { get; set; }
        public double price { get; set; }

        [JsonProperty("price-effect")]
        public string priceeffect { get; set; }
        public List<TastyOrderLeg> legs { get; set; } = new List<TastyOrderLeg>();


        public static string GetOpraCode(string sSymbol, DateTime dtExp, string sType, double nStrike)
        {
            //"AAPL  221118C00155000",
            string sExp = dtExp.ToString("yyMMdd");
            string sMySymbol = sSymbol.PadRight(6, ' ');
            int nPreStrike = (int)(Math.Round(nStrike * 1000,0));
            string sStrike = "00000000" + nPreStrike.ToString();
            string sOpra = sMySymbol + sExp + sType + sStrike.Substring(sStrike.Length - 8, 8);
            return sOpra;
        }
    }



    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);
    public class CustomerAccount
    {
        [JsonProperty("account-number")]
        public string accountnumber { get; set; }

        [JsonProperty("account-type-name")]
        public string accounttypename { get; set; }

        [JsonProperty("created-at")]
        public DateTime createdat { get; set; }

        [JsonProperty("day-trader-status")]
        public bool daytraderstatus { get; set; }

        [JsonProperty("investment-objective")]
        public string investmentobjective { get; set; }

        [JsonProperty("is-closed")]
        public bool isclosed { get; set; }

        [JsonProperty("is-firm-error")]
        public bool isfirmerror { get; set; }

        [JsonProperty("is-firm-proprietary")]
        public bool isfirmproprietary { get; set; }

        [JsonProperty("is-foreign")]
        public bool isforeign { get; set; }

        [JsonProperty("is-futures-approved")]
        public bool isfuturesapproved { get; set; }

        [JsonProperty("is-test-drive")]
        public bool istestdrive { get; set; }

        [JsonProperty("margin-or-cash")]
        public string marginorcash { get; set; }
        public string nickname { get; set; }

        [JsonProperty("opened-at")]
        public DateTime openedat { get; set; }

        [JsonProperty("suitable-options-level")]
        public string suitableoptionslevel { get; set; }
    }

    public class CustomerAccountRoot
    {
        public CustomerAccount data { get; set; }
        public string context { get; set; }
    }








    public class AccountBalance
    {
        [JsonProperty("account-number")]
        public string accountnumber { get; set; }

        [JsonProperty("available-trading-funds")]
        public string availabletradingfunds { get; set; }

        [JsonProperty("bond-margin-requirement")]
        public string bondmarginrequirement { get; set; }

        [JsonProperty("cash-available-to-withdraw")]
        public string cashavailabletowithdraw { get; set; }

        [JsonProperty("cash-balance")]
        public string cashbalance { get; set; }

        [JsonProperty("cash-settle-balance")]
        public string cashsettlebalance { get; set; }

        [JsonProperty("closed-loop-available-balance")]
        public string closedloopavailablebalance { get; set; }

        [JsonProperty("cryptocurrency-margin-requirement")]
        public string cryptocurrencymarginrequirement { get; set; }
        public string currency { get; set; }

        [JsonProperty("day-equity-call-value")]
        public string dayequitycallvalue { get; set; }

        [JsonProperty("day-trade-excess")]
        public string daytradeexcess { get; set; }

        [JsonProperty("day-trading-buying-power")]
        public string daytradingbuyingpower { get; set; }

        [JsonProperty("day-trading-call-value")]
        public string daytradingcallvalue { get; set; }

        [JsonProperty("derivative-buying-power")]
        public string derivativebuyingpower { get; set; }

        [JsonProperty("equity-buying-power")]
        public string equitybuyingpower { get; set; }

        [JsonProperty("equity-offering-margin-requirement")]
        public string equityofferingmarginrequirement { get; set; }

        [JsonProperty("fixed-income-security-margin-requirement")]
        public string fixedincomesecuritymarginrequirement { get; set; }

        [JsonProperty("futures-margin-requirement")]
        public string futuresmarginrequirement { get; set; }

        [JsonProperty("intraday-equities-cash-amount")]
        public string intradayequitiescashamount { get; set; }

        [JsonProperty("intraday-equities-cash-effect")]
        public string intradayequitiescasheffect { get; set; }

        [JsonProperty("intraday-futures-cash-amount")]
        public string intradayfuturescashamount { get; set; }

        [JsonProperty("intraday-futures-cash-effect")]
        public string intradayfuturescasheffect { get; set; }

        [JsonProperty("long-bond-value")]
        public string longbondvalue { get; set; }

        [JsonProperty("long-cryptocurrency-value")]
        public string longcryptocurrencyvalue { get; set; }

        [JsonProperty("long-derivative-value")]
        public string longderivativevalue { get; set; }

        [JsonProperty("long-equity-value")]
        public string longequityvalue { get; set; }

        [JsonProperty("long-fixed-income-security-value")]
        public string longfixedincomesecurityvalue { get; set; }

        [JsonProperty("long-futures-derivative-value")]
        public string longfuturesderivativevalue { get; set; }

        [JsonProperty("long-futures-value")]
        public string longfuturesvalue { get; set; }

        [JsonProperty("long-margineable-value")]
        public string longmargineablevalue { get; set; }

        [JsonProperty("maintenance-call-value")]
        public string maintenancecallvalue { get; set; }

        [JsonProperty("maintenance-requirement")]
        public string maintenancerequirement { get; set; }

        [JsonProperty("margin-equity")]
        public string marginequity { get; set; }

        [JsonProperty("margin-settle-balance")]
        public string marginsettlebalance { get; set; }

        [JsonProperty("net-liquidating-value")]
        public string netliquidatingvalue { get; set; }

        [JsonProperty("pending-cash")]
        public string pendingcash { get; set; }

        [JsonProperty("pending-cash-effect")]
        public string pendingcasheffect { get; set; }

        [JsonProperty("previous-day-cryptocurrency-fiat-amount")]
        public string previousdaycryptocurrencyfiatamount { get; set; }

        [JsonProperty("previous-day-cryptocurrency-fiat-effect")]
        public string previousdaycryptocurrencyfiateffect { get; set; }

        [JsonProperty("reg-t-call-value")]
        public string regtcallvalue { get; set; }

        [JsonProperty("short-cryptocurrency-value")]
        public string shortcryptocurrencyvalue { get; set; }

        [JsonProperty("short-derivative-value")]
        public string shortderivativevalue { get; set; }

        [JsonProperty("short-equity-value")]
        public string shortequityvalue { get; set; }

        [JsonProperty("short-futures-derivative-value")]
        public string shortfuturesderivativevalue { get; set; }

        [JsonProperty("short-futures-value")]
        public string shortfuturesvalue { get; set; }

        [JsonProperty("short-margineable-value")]
        public string shortmargineablevalue { get; set; }

        [JsonProperty("sma-equity-option-buying-power")]
        public string smaequityoptionbuyingpower { get; set; }

        [JsonProperty("special-memorandum-account-apex-adjustment")]
        public string specialmemorandumaccountapexadjustment { get; set; }

        [JsonProperty("special-memorandum-account-value")]
        public string specialmemorandumaccountvalue { get; set; }

        [JsonProperty("total-settle-balance")]
        public string totalsettlebalance { get; set; }

        [JsonProperty("unsettled-cryptocurrency-fiat-amount")]
        public string unsettledcryptocurrencyfiatamount { get; set; }

        [JsonProperty("unsettled-cryptocurrency-fiat-effect")]
        public string unsettledcryptocurrencyfiateffect { get; set; }

        [JsonProperty("used-derivative-buying-power")]
        public string usedderivativebuyingpower { get; set; }

        [JsonProperty("snapshot-date")]
        public string snapshotdate { get; set; }

        [JsonProperty("reg-t-margin-requirement")]
        public string regtmarginrequirement { get; set; }

        [JsonProperty("futures-overnight-margin-requirement")]
        public string futuresovernightmarginrequirement { get; set; }

        [JsonProperty("futures-intraday-margin-requirement")]
        public string futuresintradaymarginrequirement { get; set; }

        [JsonProperty("maintenance-excess")]
        public string maintenanceexcess { get; set; }

        [JsonProperty("pending-margin-interest")]
        public string pendingmargininterest { get; set; }

        [JsonProperty("buying-power-adjustment")]
        public string buyingpoweradjustment { get; set; }

        [JsonProperty("buying-power-adjustment-effect")]
        public string buyingpoweradjustmenteffect { get; set; }

        [JsonProperty("effective-cryptocurrency-buying-power")]
        public string effectivecryptocurrencybuyingpower { get; set; }

        [JsonProperty("total-pending-liquidity-pool-rebate")]
        public string totalpendingliquiditypoolrebate { get; set; }

        [JsonProperty("updated-at")]
        public DateTime updatedat { get; set; }
    }

    public class AccountBalanceRoot
    {
        public AccountBalance data { get; set; }
        public string context { get; set; }
    }






    public class TastyBuyingPowerInner
    {
        [JsonProperty("change-in-margin-requirement")]
        public string changeinmarginrequirement { get; set; }

        [JsonProperty("change-in-margin-requirement-effect")]
        public string changeinmarginrequirementeffect { get; set; }

        [JsonProperty("change-in-buying-power")]
        public string changeinbuyingpower { get; set; }

        [JsonProperty("change-in-buying-power-effect")]
        public string changeinbuyingpowereffect { get; set; }

        [JsonProperty("current-buying-power")]
        public string currentbuyingpower { get; set; }

        [JsonProperty("current-buying-power-effect")]
        public string currentbuyingpowereffect { get; set; }

        [JsonProperty("new-buying-power")]
        public string newbuyingpower { get; set; }

        [JsonProperty("new-buying-power-effect")]
        public string newbuyingpowereffect { get; set; }

        [JsonProperty("isolated-order-margin-requirement")]
        public string isolatedordermarginrequirement { get; set; }

        [JsonProperty("isolated-order-margin-requirement-effect")]
        public string isolatedordermarginrequirementeffect { get; set; }

        [JsonProperty("is-spread")]
        public bool isspread { get; set; }
        public string impact { get; set; }
        public string effect { get; set; }
    }

    public class ClearingFeesBreakdown
    {
        public string name { get; set; }
        public string value { get; set; }
        public string effect { get; set; }
    }

    public class CommissionBreakdown
    {
        public string name { get; set; }
        public string value { get; set; }
        public string effect { get; set; }
    }

    public class TastyBuyingPowerEffect
    {
        [JsonProperty("buying-power-effect")]
        public TastyBuyingPowerInner buyingpowereffect { get; set; }

        [JsonProperty("fee-calculation")]
        public FeeCalculation feecalculation { get; set; }
        public Order order { get; set; }
        public List<Warning> warnings { get; set; }
    }

    public class FeeCalculation
    {
        [JsonProperty("regulatory-fees")]
        public string regulatoryfees { get; set; }

        [JsonProperty("regulatory-fees-effect")]
        public string regulatoryfeeseffect { get; set; }

        [JsonProperty("regulatory-fees-breakdown")]
        public List<RegulatoryFeesBreakdown> regulatoryfeesbreakdown { get; set; }

        [JsonProperty("clearing-fees")]
        public string clearingfees { get; set; }

        [JsonProperty("clearing-fees-effect")]
        public string clearingfeeseffect { get; set; }

        [JsonProperty("clearing-fees-breakdown")]
        public List<ClearingFeesBreakdown> clearingfeesbreakdown { get; set; }
        public string commission { get; set; }

        [JsonProperty("commission-effect")]
        public string commissioneffect { get; set; }

        [JsonProperty("commission-breakdown")]
        public List<CommissionBreakdown> commissionbreakdown { get; set; }

        [JsonProperty("proprietary-index-option-fees")]
        public string proprietaryindexoptionfees { get; set; }

        [JsonProperty("proprietary-index-option-fees-effect")]
        public string proprietaryindexoptionfeeseffect { get; set; }

        [JsonProperty("proprietary-fees-breakdown")]
        public List<ProprietaryFeesBreakdown> proprietaryfeesbreakdown { get; set; }

        [JsonProperty("total-fees")]
        public string totalfees { get; set; }

        [JsonProperty("total-fees-effect")]
        public string totalfeeseffect { get; set; }
        public string rebates { get; set; }

        [JsonProperty("rebates-effect")]
        public string rebateseffect { get; set; }

        [JsonProperty("rebates-breakdown")]
        public List<RebatesBreakdown> rebatesbreakdown { get; set; }

        [JsonProperty("per-quantity")]
        public bool perquantity { get; set; }
    }

    public class Leg
    {
        public string action { get; set; }

        [JsonProperty("instrument-type")]
        public string instrumenttype { get; set; }
        public int quantity { get; set; }

        [JsonProperty("remaining-quantity")]
        public int remainingquantity { get; set; }
        public string symbol { get; set; }
        public List<object> fills { get; set; }
    }

    public class Order
    {
        public int id { get; set; }

        [JsonProperty("account-number")]
        public string accountnumber { get; set; }
        public bool cancellable { get; set; }
        public bool editable { get; set; }
        public bool edited { get; set; }

        [JsonProperty("global-request-id")]
        public string globalrequestid { get; set; }

        [JsonProperty("order-type")]
        public string ordertype { get; set; }
        public string price { get; set; }

        [JsonProperty("price-effect")]
        public string priceeffect { get; set; }

        [JsonProperty("received-at")]
        public DateTime receivedat { get; set; }
        public int size { get; set; }
        public string source { get; set; }
        public string status { get; set; }

        [JsonProperty("time-in-force")]
        public string timeinforce { get; set; }

        [JsonProperty("underlying-instrument-type")]
        public string underlyinginstrumenttype { get; set; }

        [JsonProperty("underlying-symbol")]
        public string underlyingsymbol { get; set; }

        [JsonProperty("updated-at")]
        public long updatedat { get; set; }
        public List<Leg> legs { get; set; }
    }

    public class ProprietaryFeesBreakdown
    {
        public string name { get; set; }
        public string value { get; set; }
        public string effect { get; set; }
    }

    public class RebatesBreakdown
    {
        public string name { get; set; }
        public string value { get; set; }
        public string effect { get; set; }
    }

    public class RegulatoryFeesBreakdown
    {
        public string name { get; set; }
        public string value { get; set; }
        public string effect { get; set; }
    }

    public class TastyBuyingPowerEffectRoot
    {
        public TastyBuyingPowerEffect data { get; set; }
        public string context { get; set; }
    }

    public class Warning
    {
        public string code { get; set; }
        public string message { get; set; }
    }










    
    public class TastyChain
    {
        public DateTime dtCacheTime = DateTime.MinValue;
        public List<TastyChainItem> items { get; set; }
    }

    public class TastyChainItem
    {
        public bool active { get; set; }

        [JsonProperty("days-to-expiration")]
        public int daystoexpiration { get; set; }

        [JsonProperty("exercise-style")]
        public string exercisestyle { get; set; }

        [JsonProperty("expiration-date")]
        public string expirationdate { get; set; }

        [JsonProperty("expiration-type")]
        public string expirationtype { get; set; }

        [JsonProperty("expires-at")]
        public DateTime expiresat { get; set; }

        [JsonProperty("instrument-type")]
        public string instrumenttype { get; set; }

        [JsonProperty("is-closing-only")]
        public bool isclosingonly { get; set; }

        [JsonProperty("market-time-instrument-collection")]
        public string markettimeinstrumentcollection { get; set; }

        [JsonProperty("option-chain-type")]
        public string optionchaintype { get; set; }

        [JsonProperty("option-type")]
        public string optiontype { get; set; }

        [JsonProperty("root-symbol")]
        public string rootsymbol { get; set; }

        [JsonProperty("settlement-type")]
        public string settlementtype { get; set; }

        [JsonProperty("shares-per-contract")]
        public int sharespercontract { get; set; }

        [JsonProperty("stops-trading-at")]
        public DateTime stopstradingat { get; set; }

        [JsonProperty("streamer-symbol")]
        public string streamersymbol { get; set; }

        [JsonProperty("strike-price")]
        public string strikeprice { get; set; }
        public string symbol { get; set; }

        [JsonProperty("underlying-symbol")]
        public string underlyingsymbol { get; set; }
    }

    public class TastyChainRoot
    {
        public TastyChain data { get; set; }
        public string context { get; set; }
    }




    public class TastyPositionData
    {
        public List<TastyPositionItem> items { get; set; }
    }


    public class TastyPositionItem
    {
        [JsonProperty("account-number")]
        public string accountnumber { get; set; }

        [JsonProperty("instrument-type")]
        public string instrumenttype { get; set; }

        [JsonProperty("streamer-symbol")]
        public string streamersymbol { get; set; }
        public string symbol { get; set; }

        [JsonProperty("underlying-symbol")]
        public string underlyingsymbol { get; set; }
        public int quantity { get; set; }

        [JsonProperty("average-daily-market-close-price")]
        public string averagedailymarketcloseprice { get; set; }

        [JsonProperty("average-open-price")]
        public string averageopenprice { get; set; }

        [JsonProperty("average-yearly-market-close-price")]
        public string averageyearlymarketcloseprice { get; set; }

        [JsonProperty("close-price")]
        public string closeprice { get; set; }

        [JsonProperty("cost-effect")]
        public string costeffect { get; set; }

        [JsonProperty("is-frozen")]
        public bool isfrozen { get; set; }

        [JsonProperty("is-suppressed")]
        public bool issuppressed { get; set; }
        public string multiplier { get; set; }

        [JsonProperty("quantity-direction")]
        public string quantitydirection { get; set; }

        [JsonProperty("restricted-quantity")]
        public int restrictedquantity { get; set; }

        [JsonProperty("expires-at")]
        public DateTime expiresat { get; set; }

        [JsonProperty("realized-day-gain")]
        public string realizeddaygain { get; set; }

        [JsonProperty("realized-day-gain-date")]
        public string realizeddaygaindate { get; set; }

        [JsonProperty("realized-day-gain-effect")]
        public string realizeddaygaineffect { get; set; }

        [JsonProperty("realized-today")]
        public string realizedtoday { get; set; }

        [JsonProperty("realized-today-date")]
        public string realizedtodaydate { get; set; }

        [JsonProperty("realized-today-effect")]
        public string realizedtodayeffect { get; set; }

        [JsonProperty("created-at")]
        public DateTime createdat { get; set; }

        [JsonProperty("updated-at")]
        public DateTime updatedat { get; set; }

        public PriceB GetPriceB()
        {
            PriceB p = new PriceB();
            if (String.IsNullOrEmpty(symbol))
            {
                return p;
            }
            if (symbol.Length < 13)
            {
                // Underlying STOCK only.
                p.Type = "STOCK";
                p.Symbol = symbol;
                p.Strike = 0;
                return p;
            }
            p.Strike = Helper.GetStrikeFromOpra(symbol);
            p.Expiration = Helper.GetExpirationFromOpra(symbol);
            p.Symbol = Helper.GetSymbolFromOpra(symbol);
            p.Type = Helper.GetTypeFromOpra(symbol);
            return p;
        }
        public PriceB priceb { get; set; }
    }

    public class TastyPositionRoot
    {
        public TastyPositionData data { get; set; }
        public string context { get; set; }
    }


}






















public class TastyMarketData
{
    public List<TastyMarketDataItem> items { get; set; }
}

public class TastyMarketDataItem
{
    public string symbol { get; set; }

    [JsonProperty("instrument-type")]
    public string instrumenttype { get; set; }

    [JsonProperty("updated-at")]
    public DateTime updatedat { get; set; }
    public string bid { get; set; }

    [JsonProperty("bid-size")]
    public string bidsize { get; set; }
    public string ask { get; set; }

    [JsonProperty("ask-size")]
    public string asksize { get; set; }
    public string mid { get; set; }
    public string mark { get; set; }

    [JsonProperty("close-price-type")]
    public string closepricetype { get; set; }

    [JsonProperty("prev-close-price-type")]
    public string prevclosepricetype { get; set; }

    [JsonProperty("summary-date")]
    public string summarydate { get; set; }

    [JsonProperty("prev-close-date")]
    public string prevclosedate { get; set; }

    [JsonProperty("is-trading-halted")]
    public bool istradinghalted { get; set; }

    [JsonProperty("halt-start-time")]
    public int haltstarttime { get; set; }

    [JsonProperty("halt-end-time")]
    public int haltendtime { get; set; }
    public string volatility { get; set; }
    public string delta { get; set; }
    public string gamma { get; set; }
    public string theta { get; set; }
    public string rho { get; set; }
    public string vega { get; set; }

    [JsonProperty("theo-price")]
    public string theoprice { get; set; }

    [JsonProperty("dx-mark")]
    public string dxmark { get; set; }

    [JsonProperty("tick-size")]
    public string ticksize { get; set; }

    [JsonProperty("open-interest")]
    public int openinterest { get; set; }
    public string last { get; set; }

    [JsonProperty("last-mkt")]
    public string lastmkt { get; set; }
    public string open { get; set; }

    [JsonProperty("day-high-price")]
    public string dayhighprice { get; set; }

    [JsonProperty("day-low-price")]
    public string daylowprice { get; set; }

    [JsonProperty("prev-close")]
    public string prevclose { get; set; }
    public string volume { get; set; }

    public PriceB GetPriceB()
    {
        PriceB p = new PriceB();
        if (String.IsNullOrEmpty(symbol))
        {
            return p;
        }
        if (symbol.Length < 13)
        {
            // Underlying STOCK only.
            p.Type = "STOCK";
            p.Symbol = symbol;
            p.Strike = 0;
            return p;
        }
        p.Strike = Helper.GetStrikeFromOpra(symbol);
        p.Expiration = Helper.GetExpirationFromOpra(symbol);
        p.Symbol = Helper.GetSymbolFromOpra(symbol);
        p.Type = Helper.GetTypeFromOpra(symbol);
        return p;
    }
}

public class TastyMarketDataRoot
{
    public TastyMarketData data { get; set; }
    public object pagination { get; set; }
}

public class TradeIdea
{
    public string id { get; set; } = String.Empty;
    public string StrategyId { get; set; } = String.Empty;
    public string Symbol { get; set; } = String.Empty;
    public DateTime TradeDate { get; set; } = DateTime.MinValue;
    public DateTime Added { get; set; } = DateTime.MinValue;
    public string StrategyName { get; set; } = String.Empty;
    public string JSON { get; set; } = String.Empty;
    public string ChartImage { get; set; } = String.Empty;
    public double PMRequirements { get; set; } = 0;
    public double AvgReward { get; set; } = 0;
    public double ROI { get; set; } = 0;
    public string SymbolList { get; set; } = String.Empty;
}


