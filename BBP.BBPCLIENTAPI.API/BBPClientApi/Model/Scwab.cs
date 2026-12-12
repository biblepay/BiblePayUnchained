using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPClientAPI.XModel
{


    public class XSchwab
    {
        public class SchwabSpread
        {
            public List<SchwabPrice> Positions { get; set; }
            public string Strategy { get; set; }
            public string id { get; set; }
            public string UserId { get; set; }

            public SchwabSpread()
            {
                Positions = new List<SchwabPrice>();
            }
        }

        public class OptionsSearch
        {
            public List<string> SymbolList { get; set; }
            public string TickerType { get; set; }

            public OptionsSearch()
            {
                SymbolList = new List<string>();
            }
        }
        public class SchwabPrice
        {
            public double MidPrice { get; set; }
            public bool Enabled { get; set; }
            public string OPRASymbol { get; set; }
            public double RiskFreeRate { get; set; }
            public double DividendYield { get; set; }
            public string Type { get; set; }
            public string Symbol { get; set; }
            public double Strike { get; set; }
            public int Quantity { get; set; }
            public double UnderlyingPrice { get; set; }
            public double Volatility { get; set; }
            public DateTime DataDate { get; set; }

            public DateTime Expiration { get; set; }
            public SchwabPrice()
            {
                Symbol = String.Empty;
            }


            public double GetExtrinsic()
            {
                double nExtrinsic = 0;

                if (this.Type == "C")
                {
                    nExtrinsic = MidPrice - (UnderlyingPrice - Strike);
                    if (Strike > UnderlyingPrice)
                    {
                        nExtrinsic = MidPrice;
                    }
                }
                else
                {
                    nExtrinsic = MidPrice - (Strike - UnderlyingPrice);
                    if (Strike < UnderlyingPrice)
                    {
                        nExtrinsic = MidPrice;
                    }
                }
                return nExtrinsic;
            }

            public double GetIntrinsic()
            {
                double nIntrinsic = 0;

                if (Type == "C")
                {
                    nIntrinsic = UnderlyingPrice - Strike;

                    if (Strike > UnderlyingPrice)
                    {
                        nIntrinsic = 0;
                    }
                }
                else
                {
                    nIntrinsic = Strike - UnderlyingPrice;
                    if (Strike < UnderlyingPrice)
                    {
                        nIntrinsic = 0;
                    }
                }
                return nIntrinsic;
            }

        }

        public class SymbolRequest
        {
            public string Symbol { get; set; }
            public string UserId { get; set; }
        }



        public class SchwabAuth
        {
            public string Pin = String.Empty;
            public string URL = String.Empty;
        }
        public class ExecutionLeg
        {
            public int legId { get; set; }
            public double quantity { get; set; }
            public double mismarkedQuantity { get; set; }
            public double price { get; set; }
            public DateTime time { get; set; }
            public int instrumentId { get; set; }
        }

        public class Instrument
        {
            public string assetType { get; set; }
            public string cusip { get; set; }
            public string symbol { get; set; }
            public string description { get; set; }
            public int instrumentId { get; set; }
            public string type { get; set; }
            public string putCall { get; set; }
            public string underlyingSymbol { get; set; }
            public List<OptionDeliverable> optionDeliverables { get; set; }

        }

        public class OptionDeliverable
        {
            public string symbol { get; set; }
            public double deliverableUnits { get; set; }
        }

        public class OrderActivityCollection
        {
            public string activityType { get; set; }
            public string executionType { get; set; }
            public double quantity { get; set; }
            public double orderRemainingQuantity { get; set; }
            public List<ExecutionLeg> executionLegs { get; set; }
        }

        public class OrderLegCollection
        {
            public string orderLegType { get; set; }
            public int legId { get; set; }
            public Instrument instrument { get; set; }
            public string instruction { get; set; }
            public string positionEffect { get; set; }
            public double quantity { get; set; }
        }

        public class GetOrdersResponse
        {
            public string session { get; set; }
            public string duration { get; set; }
            public string orderType { get; set; }
            public DateTime cancelTime { get; set; }
            public string complexOrderStrategyType { get; set; }
            public double quantity { get; set; }
            public double filledQuantity { get; set; }
            public double remainingQuantity { get; set; }
            public string requestedDestination { get; set; }
            public string destinationLinkName { get; set; }
            public double price { get; set; }
            public List<OrderLegCollection> orderLegCollection { get; set; }
            public string orderStrategyType { get; set; }
            public long orderId { get; set; }
            public bool cancelable { get; set; }
            public bool editable { get; set; }
            public string status { get; set; }
            public DateTime enteredTime { get; set; }
            public string tag { get; set; }
            public int accountNumber { get; set; }
            public DateTime? closeTime { get; set; }
            public List<OrderActivityCollection> orderActivityCollection { get; set; }
        }

        public class AuthToken
        {
            public string refresh_token { get; set; }
            public string access_token { get; set; }
            public string id_token { get; set; }
            public AuthToken()
            {
                id_token = String.Empty;
            }
        }

        public class AccountOption
        {
            public string assetType { get; set; }
            public string symbol { get; set; }
            public AccountOption()
            {

            }
        }

        public class Auth
        {
            public string grant_type { get; set; }
            public string code { get; set; }
            public string redirect_uri { get; set; }
            public Auth()
            {
                grant_type = String.Empty;
            }
        }


        public class OrderLegCollection2
        {
            public orderLegType orderLegType { get; set; }
            public AccountOption instrument { get; set; }

            public string instruction { get; set; }
            public double quantity { get; set; }

            public OrderLegCollection2()
            {

            }
        }
        #pragma warning disable
        public enum session
        {
            NORMAL, AM, PM, SEAMLESS
        }
        public enum orderLegType
        {
            EQUITY, OPTION, INDEX, MUTUAL_FUND, CASH_EQUIVALENT, FIXED_INCOME, CURRENCY, COLLECTIVE_INVESTMENT
        }
        public enum duration
        {
            DAY, GOOD_TILL_CANCEL, FILL_OR_KILL, IMMEDIATE_OR_CANCEL, END_OF_WEEK, END_OF_MONTH, NEXT_END_OF_MONTH, UNKNOWN
        }
        public enum orderType
        {
            MARKET, LIMIT, STOP, STOP_LIMIT, TRAILING_STOP, CABINET, NON_MARKETABLE, MARKET_ON_CLOSE, EXERCISE, TRAILING_STOP_LIMIT, NET_DEBIT, NET_CREDIT, NET_ZERO, LIMIT_ON_CLOSE
        }
        public enum OrderStrategyType
        {
            SINGLE, CANCEL, RECALL, PAIR, FLATTEN, TWO_DAY_SWAP, BLAST_ALL, OCO, TRIGGER
        }
        public enum complexOrderStrategyType
        {
            NONE, COVERED, VERTICAL, BACK_RATIO, CALENDAR, DIAGONAL, STRADDLE, STRANGLE, COLLAR_SYNTHETIC, BUTTERFLY, CONDOR, IRON_CONDOR, VERTICAL_ROLL, COLLAR_WITH_STOCK, DOUBLE_DIAGONAL, UNBALANCED_BUTTERFLY, UNBALANCED_CONDOR, UNBALANCED_IRON_CONDOR, UNBALANCED_VERTICAL_ROLL, MUTUAL_FUND_SWAP, CUSTOM
        }
        // Body of the OptionsAnalysis API's td/ModifyOrder (same shape as OptionsShared SuperOrderRequest), 2026-11-22.
        public class SuperOrderRequest
        {
            public OrderRequest orderRequest { get; set; }
            public string originalOrderID { get; set; } = String.Empty;
        }
        public class OrderRequest
        {
            public session session { get; set; }
            public duration duration { get; set; }
            public orderType orderType { get; set; }

            public double price { get; set; }

            public List<OrderLegCollection2> orderLegCollection { get; set; }

            public OrderStrategyType orderStrategyType { get; set; }

            public complexOrderStrategyType complexOrderStrategyType { get; set; }


            public OrderRequest()
            {
                orderLegCollection = new List<OrderLegCollection2>();
            }
        }

        public class SecurityAccountInformation
        {
            public securitiesAccount securitiesAccount { get; set; }
            public SecurityAccountInformation()
            {
                securitiesAccount = new securitiesAccount();
            }

        }

        public class securitiesAccount
        {
            public string type { get; set; }
            public string accountNumber { get; set; }
            public bool isClosingOnlyRestricted { get; set; }
            public currentBalances currentBalances { get; set; }
            public securitiesAccount()
            {
                currentBalances = new currentBalances();
            }
        }
        public class currentBalances
        {
            public double buyingPower { get; set; }
            public double cashBalance { get; set; }
            public double shortOptionMarketValue { get; set; }
            public double longOptionMarketValue { get; set; }
            public double liquidationValue { get; set; }

            public currentBalances()
            {
                cashBalance = 0;
            }
        }


        public class AccountNumber
        {
            public string accountNumber { get; set; }
            public string hashValue { get; set; }
            public AccountNumber()
            {

            }
        }

        public class AggregatedBalance
        {
            public double currentLiquidationValue { get; set; }
            public double liquidationValue { get; set; }
        }

        public class CurrentBalances
        {
            public double accruedInterest { get; set; }
            public double cashBalance { get; set; }
            public double cashReceipts { get; set; }
            public double longOptionMarketValue { get; set; }
            public double liquidationValue { get; set; }
            public double longMarketValue { get; set; }
            public double moneyMarketFund { get; set; }
            public double savings { get; set; }
            public double shortMarketValue { get; set; }
            public double pendingDeposits { get; set; }
            public double mutualFundValue { get; set; }
            public double bondValue { get; set; }
            public double shortOptionMarketValue { get; set; }
            public double availableFunds { get; set; }
            public double availableFundsNonMarginableTrade { get; set; }
            public double buyingPower { get; set; }
            public double buyingPowerNonMarginableTrade { get; set; }
            public double dayTradingBuyingPower { get; set; }
            public double equity { get; set; }
            public double equityPercentage { get; set; }
            public double longMarginValue { get; set; }
            public double maintenanceCall { get; set; }
            public double maintenanceRequirement { get; set; }
            public double marginBalance { get; set; }
            public double regTCall { get; set; }
            public double shortBalance { get; set; }
            public double shortMarginValue { get; set; }
            public double sma { get; set; }
        }

        public class InitialBalances
        {
            public double accruedInterest { get; set; }
            public double availableFundsNonMarginableTrade { get; set; }
            public double bondValue { get; set; }
            public double buyingPower { get; set; }
            public double cashBalance { get; set; }
            public double cashAvailableForTrading { get; set; }
            public double cashReceipts { get; set; }
            public double dayTradingBuyingPower { get; set; }
            public double dayTradingBuyingPowerCall { get; set; }
            public double dayTradingEquityCall { get; set; }
            public double equity { get; set; }
            public double equityPercentage { get; set; }
            public double liquidationValue { get; set; }
            public double longMarginValue { get; set; }
            public double longOptionMarketValue { get; set; }
            public double longStockValue { get; set; }
            public double maintenanceCall { get; set; }
            public double maintenanceRequirement { get; set; }
            public double margin { get; set; }
            public double marginEquity { get; set; }
            public double moneyMarketFund { get; set; }
            public double mutualFundValue { get; set; }
            public double regTCall { get; set; }
            public double shortMarginValue { get; set; }
            public double shortOptionMarketValue { get; set; }
            public double shortStockValue { get; set; }
            public double totalCash { get; set; }
            public bool isInCall { get; set; }
            public double pendingDeposits { get; set; }
            public double marginBalance { get; set; }
            public double shortBalance { get; set; }
            public double accountValue { get; set; }
        }

        public class Position
        {
            public double shortQuantity { get; set; }
            public double averagePrice { get; set; }
            public double currentDayProfitLoss { get; set; }
            public double currentDayProfitLossPercentage { get; set; }
            public double longQuantity { get; set; }
            public double settledLongQuantity { get; set; }
            public double settledShortQuantity { get; set; }
            public Instrument instrument { get; set; }
            public double marketValue { get; set; }
            public double maintenanceRequirement { get; set; }
            public double averageShortPrice { get; set; }
            public double taxLotAverageShortPrice { get; set; }
            public double shortOpenProfitLoss { get; set; }
            public double previousSessionShortQuantity { get; set; }
            public double currentDayCost { get; set; }
            public double? averageLongPrice { get; set; }
            public double? taxLotAverageLongPrice { get; set; }
            public double? longOpenProfitLoss { get; set; }
            public double? previousSessionLongQuantity { get; set; }
        }

        public class ProjectedBalances
        {
            public double availableFunds { get; set; }
            public double availableFundsNonMarginableTrade { get; set; }
            public double buyingPower { get; set; }
            public double dayTradingBuyingPower { get; set; }
            public double dayTradingBuyingPowerCall { get; set; }
            public double maintenanceCall { get; set; }
            public double regTCall { get; set; }
            public bool isInCall { get; set; }
            public double stockBuyingPower { get; set; }
        }

        public class EntireAccountPosition
        {
            public SecuritiesAccount securitiesAccount { get; set; }
            public AggregatedBalance aggregatedBalance { get; set; }
        }

        public class SecuritiesAccount
        {
            public string type { get; set; }
            public string accountNumber { get; set; }
            public int roundTrips { get; set; }
            public bool isDayTrader { get; set; }
            public bool isClosingOnlyRestricted { get; set; }
            public bool pfcbFlag { get; set; }
            public List<Position> positions { get; set; }
            public InitialBalances initialBalances { get; set; }
            public CurrentBalances currentBalances { get; set; }
            public ProjectedBalances projectedBalances { get; set; }
        }
    }
}


