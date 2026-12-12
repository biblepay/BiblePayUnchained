using BBP.ModelNew.Shared;
using BMSCommon;
using BMSCommon.Model;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Web3;
using System.Numerics;
using static BBP.CORE.API.Utilities.Ethereum;
using static BMSCommon.Encryption;

namespace BBP.CORE.API.Utilities.CryptoExchange
{
    public class StakerERC20
    {
        public string userid { get; set; } = String.Empty;
        public int LastStakeTime { get; set; } = 0;
        public int FirstStakeTime { get; set; } = 0;
        public int Count { get; set; } = 0;

    }


    [Function("ListStakers", "string[]")]
    public class ListStakersFunction : FunctionMessage
    {
        [Parameter("uint256", "offset", 1)]
        public BigInteger offset { get; set; }

    }


    [FunctionOutput]
    public class ListStakersOutputDTO : IFunctionOutputDTO
    {
        [Parameter("string[]", 1)]
        public List<string> Stakas { get; set; } = new List<String>();
    }


    public class PortfolioBuilderBEP20
    {
        private static List<StakerERC20> ConvertToListOfStakers(List<string> v)
        {
            List<StakerERC20> l = new List<StakerERC20>();
            for (int i = 0; i < v.Count; i++)
            {
                string s = v[i];
                string[] vData = s.Split(",", StringSplitOptions.None);
                if (vData.Length >= 2)
                {
                    StakerERC20 k = new StakerERC20();
                    k.userid = vData[1].ToString();
                    k.LastStakeTime = vData[2].ToInt32();
                    k.FirstStakeTime = vData[3].ToInt32();
                    l.Add(k);
                }
            }

            return l;
        }

        public static async Task<List<StakerERC20>> ListStakers(BBPKeyPair ercbp)
        {
            List<StakerERC20> l = new List<StakerERC20>();
            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var tListStakers = new ListStakersFunction()
                {
                    offset = 0
                };
                var myStakerReader = contract.GetFunction("ListStakers");
                var handlerStakeReader = web3.Eth.GetContractQueryHandler<ListStakersFunction>();
                // Call the function (read-only)
                var vStakers = await handlerStakeReader.QueryDeserializingToObjectAsync<ListStakersOutputDTO>(tListStakers, Ethereum.msBBPStakerContract);
                l = ConvertToListOfStakers(vStakers.Stakas);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return l;
        }


        private static List<UserStake> ConvertToListOfUserStakes(List<string> v)
        {
            List<UserStake> l = new List<UserStake>();
            for (int i = 0; i < v.Count; i++)
            {
                string s = v[i];
                string[] vData = s.Split(",", StringSplitOptions.None);
                if (vData.Length >= 2)
                {


                    UserStake k = new UserStake();
                    k.Symbol = vData[1].ToString();
                    k.AvgPrice = vData[2].ToBigInt();
                    k.AvgQty = vData[3].ToBigInt();
                    k.LastPrice = vData[4].ToBigInt();
                    k.LastQty = vData[5].ToBigInt();
                    k.time = vData[6].ToBigInt();
                    k.Count = vData[7].ToBigInt();
                    if (vData.Length > 8)
                    {
                        k.CoverageRatio = vData[8].ToBigInt();

                    }
                    l.Add(k);
                }
            }
            return l;
        }

        [Function("GetStakes", "string[]")]
        public class GetStakesFunction : FunctionMessage
        {
            [Parameter("address", "address", 1)]
            public string address { get; set; } = String.Empty;
        }


        [FunctionOutput]
        public class ListUserStakesOutputDTO : IFunctionOutputDTO
        {
            [Parameter("string[]", 1)]
            public List<string> Stakas { get; set; } = new List<String>();
        }


        public static async Task<List<UserStake>> ListUserStakes(BBPKeyPair ercbp, string Address)
        {
            List<UserStake> l = new List<UserStake>();

            try
            {
                Web3 web3 = Ethereum.GetWeb3ConnectionBSC(ercbp);
                var contract = Ethereum.GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var tListStakers = new GetStakesFunction()
                {
                    address = Address
                };
                var myStakerReader = contract.GetFunction("GetStakes");

                var handlerStakeReader = web3.Eth.GetContractQueryHandler<GetStakesFunction>();
                // Call the function (read-only)
                var vUserStakes = await handlerStakeReader.QueryDeserializingToObjectAsync<ListUserStakesOutputDTO>(tListStakers, Ethereum.msBBPStakerContract);
                l = ConvertToListOfUserStakes(vUserStakes.Stakas);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return l;
        }





        [Function("AddStakableAsset", "uint256")]
        public class AddStakableAssetFunction : FunctionMessage
        {
            [Parameter("address", "ERC20Token", 0)]
            public string ERC20Token { get; set; } = String.Empty;

            [Parameter("address", "ChainLinkOracle", 1)]
            public string ChainLinkOracle { get; set; } = String.Empty;

            [Parameter("string", "Symbol", 2)]
            public string Symbol { get; set; } = String.Empty;

        }
        public static async Task<OrderResult> AddStakableAsset(BBPKeyPair ercbp, string ERC20Token, string ChainLinkOracle, string Symbol)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var transferHandler = web3.Eth.GetContractTransactionHandler<AddStakableAssetFunction>();
                var transfer = new AddStakableAssetFunction()
                {
                    ERC20Token = ERC20Token, ChainLinkOracle = ChainLinkOracle, Symbol = Symbol
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPStakerContract, transfer, cts);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Staker transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }



        [Function("SetBBPPrice", "uint256")]
        public class SetBBPPriceFunction : FunctionMessage
        {
            [Parameter("uint256", "price", 0)]
            public BigInteger price { get; set; }

        }
        public static async Task<OrderResult> SetBBPPrice(BBPKeyPair ercbp, BigInteger price)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var transferHandler = web3.Eth.GetContractTransactionHandler<SetBBPPriceFunction>();
                var transfer = new SetBBPPriceFunction()
                {
                    price = price
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPStakerContract, transfer, cts);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Staker transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }


        public static async Task<BigInteger> GetNextStakeAmount(BBPKeyPair ercbp, string staker)
        {
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var GetNextStakeAmountFunc = contract.GetFunction("GetNextStakeAmount");
                BigInteger nNextAmount = await GetNextStakeAmountFunc.CallAsync<BigInteger>(staker);
                return nNextAmount;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static async Task<BigInteger> GetStakeAPR(BBPKeyPair ercbp, string staker)
        {
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var GetAprFunc = contract.GetFunction("GetAPR");
                BigInteger nAPR = await GetAprFunc.CallAsync<BigInteger>();
                return nAPR;
            }
            catch (Exception)
            {
                return 0;
            }
        }



        [Function("SetAPR", "uint256")]
        public class SetAPRFunction : FunctionMessage
        {
            [Parameter("uint256", "apr", 0)]
            public BigInteger apr { get; set; }

        }
        public static async Task<OrderResult> SetAPR(BBPKeyPair ercbp, BigInteger apr)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var transferHandler = web3.Eth.GetContractTransactionHandler<SetAPRFunction>();
                var transfer = new SetAPRFunction()
                {
                    apr = apr
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPStakerContract, transfer, cts);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Staker transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }



        [Function("AddStakes", "uint256")]
        public class AddStakesFunction : FunctionMessage
        {
            [Parameter("address", "mystaker", 0)]
            public string mystaker { get; set; } = String.Empty;
        }
        public static async Task<OrderResult> AddStakes(BBPKeyPair ercbp, string address)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var transferHandler = web3.Eth.GetContractTransactionHandler<AddStakesFunction>();
                var transfer = new AddStakesFunction()
                {
                    mystaker = address
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPStakerContract, transfer, cts);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Staker transaction");   // a reverted tx is a failure (2026-11-21)
                or.TXID = transactionReceipt.TransactionHash.ToString();
                return or;
            }
            catch (Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }

        public static async Task<bool> StakeEveryoneOncePerDay()
        {
            try
            {
                BBPKeyPair bfd = Ethereum.GetFoundationERC20KeyPair();
                List<StakerERC20> l = await ListStakers(bfd);
                foreach (StakerERC20 s in l)
                {
                    try
                    {
                        BBPKeyPair fakie = new BBPKeyPair();
                        fakie.PubKey = s.userid;
                        OrderResult or = await Ethereum.GetERC20BalanceBSC(fakie, "BBP");
                        if (or.Balance > 0)
                        {
                            await AddStakes(bfd, s.userid);
                        }
                    }
                    catch(Exception ex2)
                    {
                        BMSCommon.Common.Log(ex2.Message);
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }


        [Function("PayStake", "uint256")]
        public class PayStakeFunction : FunctionMessage
        {
            [Parameter("address", "staker", 0)]
            public string staker { get; set; } = String.Empty;

        }
        public static async Task<OrderResult> PayStake(BBPKeyPair ercbp, string address)
        {
            OrderResult or = new OrderResult();
            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, Ethereum.msBBPStakerContract);
                var transferHandler = web3.Eth.GetContractTransactionHandler<PayStakeFunction>();
                var transfer = new PayStakeFunction()
                {
                    staker = address
                };

                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPStakerContract, transfer, cts);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "Staker transaction");   // a reverted tx is a failure (2026-11-21)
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
