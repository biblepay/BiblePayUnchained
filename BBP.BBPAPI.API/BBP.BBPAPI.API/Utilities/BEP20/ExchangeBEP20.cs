using BBP.ModelNew.Shared;
using BMSCommon;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Web3;
using System.Numerics;
using static BMSCommon.Encryption;

namespace BBP.CORE.API.Utilities.BEP20
{
    public class ExchangeBEP20
    {

        public static async Task<bool> RunMatcher()
        {
            BBPKeyPair bkp = Ethereum.GetFoundationERC20KeyPair();
            await MatchOrders(bkp);
            return true;
        }


        public static async Task<OrderResult> DepositAndPlaceBuyOrderOnExchange(BBPKeyPair ercbp, decimal bidAmount, decimal Qty)
        {
            BigInteger bigBidAmount = (bidAmount * 10000).ToBigInt0();
            BigInteger BigQtyBBP = (Qty * 10000).ToBigInt0();
            BigInteger TotalToSend = BigInteger.Multiply(bigBidAmount, BigQtyBBP);
            BigInteger TotalShiba = BigInteger.Multiply(TotalToSend, 1000000000);
            BigInteger TotalShibaToSendFromPool = BigInteger.Multiply(TotalToSend, 10000000000);
            // buying BBP for Shiba
            OrderResult orExchange = await PlaceBuyOrderOnERC20Exchange(ercbp, Ethereum.msBBPRouterContract, bigBidAmount, BigQtyBBP, TotalShibaToSendFromPool);
            return orExchange;
        }


        public static async Task<OrderResult> DepositAndPlaceSellOrderOnExchange(BBPKeyPair ercbp, decimal bidAmount, decimal Qty)
        {
            BigInteger bigBidAmount = (bidAmount * 10000).ToBigInt0();
            BigInteger bigQtyBBP = (Qty * 10000).ToBigInt0();
            BigInteger BigSub = BigInteger.Multiply(bigQtyBBP, 10000);
            BigInteger BigTotal = BigInteger.Multiply(BigSub, 10000000000);
            OrderResult oSell = await PlaceSellOrderOnERC20Exchange(ercbp, Ethereum.msBBPRouterContract, bigBidAmount, bigQtyBBP, BigTotal);
            return oSell;
        }


        [Function("ListSells", "string[]")]
        public class ListSellsFunction : FunctionMessage
        {
            [Parameter("uint256", "offset", 1)]
            public BigInteger offset { get; set; }

        }



        [Function("ListBuys", "string[]")]
        public class ListBuysFunction : FunctionMessage
        {
            [Parameter("uint256", "offset", 1)]
            public BigInteger offset { get; set; }
        }


        [FunctionOutput]
        public class ListSellsOutputDTO : IFunctionOutputDTO
        {
            [Parameter("string[]", 1)]
            public List<string> Sells { get; set; } = new List<string>();   
        }

        [FunctionOutput]
        public class ListBuyOutputDTO : IFunctionOutputDTO
        {
            [Parameter("string[]", 1)]
            public List<string> Buys { get; set; } = new List<string>();
        }



        private static OrderBookSmall ConvertToOrders(List<string> v, int nBuySellFlag)
        {
            OrderBookSmall obs = new OrderBookSmall();
            List<Order> l = new List<Order>();
            double nBestOffer = 0;
            double nWorstOffer = 9999999;
            double nTotalAmount = 0;

            for (int i = 0; i < v.Count; i++)
            {
                string s = v[i];
                string[] vData = s.Split(",", StringSplitOptions.None);
                if (vData.Length > 2)
                {
                    Order m = new Order();
                    m.Action = vData[0];
                    m.UserID = vData[1];
                    m.Quantity = BigInteger.Parse(vData[2]);
                    m.BidAmount = BigInteger.Parse(vData[3]);
                    m.Time = BigInteger.Parse(vData[4]);
                    double nTxAmt = m.GetQuantity * m.GetBid;
                    if (nBuySellFlag == 2)
                    {
                        nTxAmt = m.GetQuantity;
                    }
                    nTotalAmount += nTxAmt;


                    m.Ptr = i;
                    l.Add(m);
                    double nBid = m.GetBid;
                    if (m.Quantity != 0)
                    {
                        if (nBid > nBestOffer)
                        {
                            nBestOffer = nBid;
                        }
                        if (nBid < nWorstOffer)
                        {
                            nWorstOffer = nBid;
                        }
                    }
                }
            }
            obs.orders = l;
            obs.BestOffer = nBestOffer;
            obs.WorstOffer = nWorstOffer;
            obs.TotalAmount = nTotalAmount;
            return obs;
        }
        public static async Task<OrderBook> GetExchangeOrders()
        {
            OrderBook o = new OrderBook();

            try
            {

                BBPKeyPair ercbp = Ethereum.GetFoundationERC20KeyPair();
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPRouterContract);
                var tSell = new ListSellsFunction()
                {
                    offset = 0
                };
                var tBuy = new ListBuysFunction()
                {
                    offset = 0
                };

                var mySellReader = contract.GetFunction("ListSells");
                var myBuyReader = contract.GetFunction("ListBuys");

                var handlerSell = web3.Eth.GetContractQueryHandler<ListSellsFunction>();
                var handlerBuy = web3.Eth.GetContractQueryHandler<ListBuysFunction>();

                // Call the function (read-only)
                var vSells = await handlerSell.QueryDeserializingToObjectAsync<ListSellsOutputDTO>(tSell, Ethereum.msBBPRouterContract);
                var vBuys = await handlerBuy.QueryDeserializingToObjectAsync<ListBuyOutputDTO>(tBuy, Ethereum.msBBPRouterContract);
                OrderBookSmall obBuys = ConvertToOrders(vBuys.Buys, 1);
                OrderBookSmall obSells = ConvertToOrders(vSells.Sells, 2);
                o.Buys = obBuys.orders;
                o.Sells = obSells.orders;
                if (obBuys.orders.Count > 1 && obSells.orders.Count > 1)
                {
                    o.Mid = (obBuys.BestOffer + obSells.WorstOffer) / 2;
                }
                // contract health; need to pull the global contract balance for the shiba (coin2), and for the bbp (coin1) and reconcile this here.

                //var tHandlerContractPrice = web3.Eth.GetContractQueryHandler<GetToken1ContractBalanceFunction>();
                var gt2b = contract.GetFunction("GetToken2ContractBalance");
                BigInteger biC2B = await gt2b.CallAsync<BigInteger>();
                var gt1b = contract.GetFunction("GetToken1ContractBalance");
                BigInteger biC1B = await gt1b.CallAsync<BigInteger>();

                double token1 = (double)(biC1B / 10000000000) / 100000000;  //bbp, 203K
                double token2 = (double)(biC2B / 10000000000) / 100000000; //shib 2k

                o.SquarenessSell = (double)(token1 - obSells.TotalAmount);
                o.SquarenessBuy = (double)(token2 - obBuys.TotalAmount);


            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return o;
        }

        public class OrderPair
        {
            public int SellSide { get; set; } = 0;
            public int BuySide { get; set; } = 0;
        }
        public static async Task<bool> MatchOrders(BBPKeyPair ercbp)
        {
            try
            {
                OrderBook o = await GetExchangeOrders();
                for (int i = 0; i < o.Buys.Count; i++)
                {
                    Order oBuy = o.Buys[i];
                    for (int j = 0; j < o.Sells.Count; j++)
                    {
                        Order oSell = o.Sells[j];
                        if (oBuy.BidAmount >= oSell.BidAmount && oBuy.GetQuantity > 0 && oSell.GetQuantity > 0)
                        {
                            // matched.
                            await ExchangeBEP20.ExecuteBuyTrade(ercbp, i, j);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return true;
        }


        [Function("placeBuyOrder", "uint256")]
        public class PlaceBuyOrderFunction : FunctionMessage
        {
            [Parameter("uint256", "bidAmount", 1)]
            public BigInteger bidAmount { get; set; }

            [Parameter("uint256", "Qty", 2)]
            public BigInteger Qty { get; set; }
        }


        public static async Task<OrderResult> PlaceBuyOrderOnERC20Exchange(BBPKeyPair ercbp, string sContractAddress, BigInteger bigBidAmount, BigInteger bigQty, BigInteger totalShibaToSend)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, sContractAddress);
                string sShibaContract = "0x2859e4544C4bB03966803b044A93563Bd2D0DD4D";
                var contractShiba = Ethereum.GetERC20BSCGenericContract(web3, sShibaContract);
                var erc20Service = web3.Eth.ERC20.GetContractService(sShibaContract);
                var transactionReceiptApprove = await erc20Service.ApproveRequestAndWaitForReceiptAsync(
                    sContractAddress, totalShibaToSend);
                Ethereum.EnsureReceiptSucceeded(transactionReceiptApprove, "SHIBA approve");
                // end of approve
                var thandler = web3.Eth.GetContractTransactionHandler<PlaceBuyOrderFunction>();
                var trans = new PlaceBuyOrderFunction()
                {
                    bidAmount = bigBidAmount,
                    Qty = bigQty
                };
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await thandler.SendRequestAndWaitForReceiptAsync(sContractAddress, trans);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Exchange transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }


        [Function("placeSellOrder", "uint256")]
        public class PlaceSellOrderFunction : FunctionMessage
        {

            [Parameter("uint256", "bidAmount", 1)]
            public BigInteger bidAmount { get; set; }


            [Parameter("uint256", "Qty", 2)]
            public BigInteger Qty { get; set; }

        }

        public static async Task<OrderResult> PlaceSellOrderOnERC20Exchange(BBPKeyPair ercbp, string sContractAddress,
            BigInteger bigBidAmount1, BigInteger bigQty, BigInteger bigTotal)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, sContractAddress);

                // approve coins to transfer.
                var contractBBPERC20 = Ethereum.GetERC20BSCGenericContract(web3, Ethereum.msBBPERC20Contract);
                var erc20Service = web3.Eth.ERC20.GetContractService(Ethereum.msBBPERC20Contract);
                var transactionReceiptApprove = await erc20Service.ApproveRequestAndWaitForReceiptAsync(
                    sContractAddress, bigTotal);
                Ethereum.EnsureReceiptSucceeded(transactionReceiptApprove, "BBP approve");
                // end of approve


                var thandler = web3.Eth.GetContractTransactionHandler<PlaceSellOrderFunction>();
                var trans = new PlaceSellOrderFunction()
                {
                    bidAmount = bigBidAmount1,
                    Qty = bigQty
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await thandler.SendRequestAndWaitForReceiptAsync(sContractAddress, trans);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Exchange transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }







        [Function("ExecuteCancelBuyTrade", "uint256")]
        public class ExecuteCancelBuyTradeFunction : FunctionMessage
        {

            [Parameter("uint256", "ptr", 1)]
            public BigInteger ptr { get; set; }
        }

        public static async Task<OrderResult> ExecuteCancelBuyTradeOnERC20Exchange(BBPKeyPair ercbp, BigInteger ptr0)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 =     Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPRouterContract);
                var thandler = web3.Eth.GetContractTransactionHandler<ExecuteCancelBuyTradeFunction>();
                var trans = new ExecuteCancelBuyTradeFunction()
                {
                    ptr = ptr0
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await thandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPRouterContract, trans);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Exchange transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }




        [Function("ExecuteCancelSellTrade", "uint256")]
        public class ExecuteCancelSellTradeFunction : FunctionMessage
        {

            [Parameter("uint256", "ptr", 1)]
            public BigInteger ptr { get; set; }
        }

        public static async Task<OrderResult> ExecuteCancelSellTradeOnERC20Exchange(BBPKeyPair ercbp, BigInteger ptr0)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPRouterContract);
                var thandler = web3.Eth.GetContractTransactionHandler<ExecuteCancelSellTradeFunction>();
                var trans = new ExecuteCancelSellTradeFunction()
                {
                    ptr = ptr0
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await thandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPRouterContract, trans);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Exchange transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }







        [Function("ExecuteBuyTrade", "uint256")]
        public class ExecuteBuyTradeFunction : FunctionMessage
        {

            [Parameter("uint256", "ptrBuy", 1)]
            public BigInteger ptrBuy { get; set; }


            [Parameter("uint256", "ptrSell", 2)]
            public BigInteger ptrSell { get; set; }

        }

        public static async Task<OrderResult> ExecuteBuyTrade(BBPKeyPair ercbp, int ptrBuy, int ptrSell)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPRouterContract);
                var thandler = web3.Eth.GetContractTransactionHandler<ExecuteBuyTradeFunction>();
                var trans = new ExecuteBuyTradeFunction()
                {
                    ptrBuy = ptrBuy,
                    ptrSell = ptrSell
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await thandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPRouterContract, trans);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Exchange transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }




    }
}
