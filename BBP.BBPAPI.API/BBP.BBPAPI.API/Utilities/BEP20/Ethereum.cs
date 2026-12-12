using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.JsonRpc.Client;
using Nethereum.Util;
using Nethereum.Web3;
using System.Numerics;
using static BBPAPI.DB;
using static BMSCommon.Encryption;


namespace BBP.CORE.API.Utilities
{

	public class Ethereum
	{

		// V2 contracts (deployed 2026-11-20, verified on Sourcify; sources in this repo's Contracts folder).
		// V1 addresses, for reference: token 0xF103aEEc556412087747f0B3079088aDCB28137c, router 0x64c8F28B2f4a5cfA2c141B406F10CF7fCa816d5b,
		// staker 0x43aDaF0C971714A039320aA5eD3a6b2B675b4fa6, NFT 0x735b120795c59524e2c7A63a07e7db670803F0dd.
		public static string msBBPERC20Contract = "0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B";   // BBP token V2 (symbol BBP)
		public static string msShibaContract = "0x2859e4544C4bB03966803b044A93563Bd2D0DD4D";
		public static string msBBPRouterContract = "0xF4D7A0C6d97960A5A28ef4A4A1F511e978A76e90"; //ROUTER_CONTRACT V2

		public static string msFoundationPubKeyERC20 = "0xaFe8C2709541E72F245e0DA0035f52DE5bdF3ee5";
		public static string msBBPStakerContract = "0x4DFA8D7B81A90c7E594d6B3e7CEa8643063C7C1d"; //STAKER_CONTRACT V2
		public static string msBBPNFTContract = "0x72fd61f96bAa377681AF5bF1557D96E02a3B638c";    //NFT_CONTRACT V2

		public static async Task<double> GetAltcoinBalance(string sNetwork, string sAddress)
		{
			// (DOGE via BlockCypher removed 2026-11-22 with the rest of exchange design 1.0.)
			if (sNetwork.ToLower() == "stellar")
			{
				double nBal = 0;// await Stellar.GetAccountBalance(sAddress);
				return nBal;
			}
			else
			{
				throw new Exception("Unknown network");
			}
		}
		public static BBPKeyPair DeriveAltcoinKey(string sNetwork, string sSha)
		{
			if (sNetwork.ToLower() == "stellar")
			{
				BBPKeyPair bbpkp = new BBPKeyPair();
				/*
				var stellarPair; // BBP.CORE.API.Utilities.Stellar.DeriveStellarKeypair(sSha);
				bbpkp.PubKey = stellarPair.AccountId;
				bbpkp.PrivKey = stellarPair.SecretSeed;
				*/
				return bbpkp;
			}
			else if (sNetwork.ToLower() == "doge")
			{
				NBitcoin.Mnemonic m = new NBitcoin.Mnemonic(sSha);
				NBitcoin.ExtKey k = m.DeriveExtKey();
				NBitcoin.Network? n = NBitcoin.Network.GetNetwork("dogenet");
				if (n == null) throw new Exception("network");
				BBPKeyPair k1 = new BBPKeyPair
				{
					PrivKey = k.PrivateKey.GetWif(n).ToWif().ToString(),
					PubKey = k.ScriptPubKey.GetDestinationAddress(n).ToString()
				};
				return k1;
			}
			else if (sNetwork.ToLower() == "exp")
			{
				NBitcoin.Mnemonic m = new NBitcoin.Mnemonic(sSha);
				NBitcoin.ExtKey k = m.DeriveExtKey2();
				NBitcoin.Network? n = NBitcoin.Network.GetNetwork("dogenet");
				if (n == null) throw new Exception("network");
				BBPKeyPair k1 = new BBPKeyPair
				{
					PrivKey = k.PrivateKey.GetWif(n).ToWif().ToString(),
					PubKey = k.ScriptPubKey.GetDestinationAddress(n).ToString()
				};
				return k1;
			}
			else if (sNetwork.ToLower() == "biblepay")
			{
				NBitcoin.Mnemonic m = new NBitcoin.Mnemonic(sSha);
				NBitcoin.ExtKey k = m.DeriveExtKey();
				NBitcoin.Network n = NBitcoin.Network.Main;
				BBPKeyPair k1 = new BBPKeyPair
				{
					PrivKey = k.PrivateKey.GetWif(n).ToWif().ToString(),
					PubKey = k.ScriptPubKey.GetDestinationAddress(n).ToString()
				};
				return k1;
			}
			else if (sNetwork.ToLower().StartsWith("bbp"))
			{
				BBPKeyPair k1 = new BBPKeyPair();
				k1.PrivKey = sSha;
				k1.PubKey = ERCUtilities.GetPubKeyFromPrivKey(false, k1.PrivKey);
				return k1;
			}
			else
			{
				return new BBPKeyPair();
			}
		}

        [FunctionOutput]
		public class PriceOut : IFunctionOutputDTO
		{
			[Parameter("uint80", "roundId", 1)]
			public BigInteger roundId { get; set; }

			[Parameter("int256", "answer", 1)]

			public BigInteger answer { get; set; }
			[Parameter("uint256", "startedAt", 1)]

			public BigInteger startedAt { get; set; }
			[Parameter("uint256", "startedAt", 1)]

			public BigInteger updatedAt { get; set; }
			[Parameter("uint80", "startedAt", 1)]

			public BigInteger answeredInRound { get; set; }

		}

		private static string ARB_RPC_ADDRESS = "https://arb1.arbitrum.io/rpc";
		//private static string PUB_BNB_KEY = "0xaFe8C2709541E72F245e0DA0035f52DE5bdF3ee5";
		//private static string FOUNDATION_ETHER_ADDRESS = "0xaFe8C2709541E72F245e0DA0035f52DE5bdF3ee5";

		public static BBPKeyPair DeriveEthereumKeyBSCFromSignature(string sERC20Signature)
		{
			string sSigHash = GetSha256HashI(sERC20Signature);
			BBPKeyPair b = Ethereum.DeriveAltcoinKey("biblepay", sSigHash);
			BBPKeyPair erc = DeriveEthereumKeyBSC(b.PrivKey);
			return erc; 
		}

		public static BBPKeyPair DeriveNativeBBPKeyFromSignature(string sERC20Signature)
		{
			string sSigHash = GetSha256HashI(sERC20Signature);
			BBPKeyPair b = Ethereum.DeriveAltcoinKey("biblepay", sSigHash);
			return b;
		}

		public static BBPKeyPair DeriveEthereumKeyBSC(string sBBPPrivKey)
		{
			BBPKeyPair b = new BBPKeyPair();
			string s1 = HexadecimalEncoding.StringToHex(sBBPPrivKey);
			string s2 = "0x" + s1.Substring(0, 64);
			var account = new Nethereum.Web3.Accounts.Account(s2, Nethereum.Signer.Chain.Binance);
			b.PrivKey = account.PrivateKey;
			b.PubKey = account.Address;
			return b;
		}

		public static async Task<double> GetChainlinkPrice(BBPKeyPair b, string sSymbol)
		{
			try
			{
				Web3 web3 = GetWeb3ConnectionBSC(b);
				var c = GetChainLinkContractBSC(web3, sSymbol);
				var aggFunction = c.GetFunction("latestRoundData");
				PriceOut myPrice = await aggFunction.CallDeserializingToObjectAsync<PriceOut>();
				decimal mySmallPrice = (decimal)((double)myPrice.answer / (double)100000000);
				return (double)mySmallPrice;
			}
			catch (Exception)
			{
				return -1;
			}
		}

		private static Web3 GetWeb3ConnectionARB(BBPKeyPair ethKeyPair)
		{
			var account = new Nethereum.Web3.Accounts.Account(ethKeyPair.PrivKey, Nethereum.Signer.Chain.Arbitrum);
			var web3 = new Web3(account, ARB_RPC_ADDRESS);
			return web3;
		}
		// BSC RPC endpoint (2026-11-22): bms.conf "bscrpc" if set (e.g. a private Infura URL), otherwise Binance's public
		// node. (Was an Infura URL with the project id hardcoded in source; it was never used because the public node
		// always overrode it.)
		private static string BscRpcAddress()
		{
			string s = BMSCommon.Common.GetConfigKeyValue("bscrpc");
			return String.IsNullOrEmpty(s) ? "https://bsc-dataseed.binance.org" : s;
		}

		public static Web3 GetWeb3ConnectionBSC(BBPKeyPair ekp)
		{
			var account = new Nethereum.Web3.Accounts.Account(ekp.PrivKey, Nethereum.Signer.Chain.Binance);
			var client = new RpcClient(new Uri(BscRpcAddress()));
			var web3 = new Web3(account, client);
			return web3;
		}


		public static async Task<OrderResult> GetBSCNativeBalance(BBPKeyPair ebp)
		{
			OrderResult or = new OrderResult();
			try
			{
				if (ebp.PrivKey == String.Empty)
				{
					return or;
				}
				BBPKeyPair kpFound = GetFoundationERC20KeyPair();
				Web3 web3 = GetWeb3ConnectionBSC(kpFound);
				var myBalance = await web3.Eth.GetBalance.SendRequestAsync(ebp.PubKey);
				var amountInEther = Web3.Convert.FromWei(myBalance.Value);
				or.Balance = (double)amountInEther;
				return or;
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
				return or;
			}
		}
		private static string GetContractAddressFromSymbolBSC(string sSymbol)
		{
			if (sSymbol == "BBP")
			{
				return msBBPERC20Contract;
			}
			else if (sSymbol == "SHIBA")
			{
				return msShibaContract;
			}
			return "";
		}
		public static async Task<OrderResult> GetERC20BalanceBSC(BBPKeyPair ebp, string sSymbol)
		{

			if (sSymbol == "BSC" || sSymbol == "BNB")
			{
				return await GetBSCNativeBalance(ebp);
			}
			OrderResult or = new OrderResult();
			try
			{
				string sContract = GetContractAddressFromSymbolBSC(sSymbol);
				BBPKeyPair bkpFD = GetFoundationERC20KeyPair();
				Web3 web3 = GetWeb3ConnectionBSC(bkpFD);
				Contract c = GetERC20BSCGenericContract(web3, sContract);
				var balanceFunction = c.GetFunction("balanceOf");
				var mybal = await balanceFunction.CallAsync<BigInteger>(ebp.PubKey);
				var amt = Web3.Convert.FromWei(mybal);
				or.Balance = (double)amt;
				or.Address = ebp.PubKey;
				return or;
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
				return or;
			}
		}


		/*
		public static async Task<double> GetEthereumArbBalance(string sAddress)
		{
			Web3 web3 = await GetWeb3ConnectionARB(GetFoundationERC20KeyPair());
			var myBalance = await web3.Eth.GetBalance.SendRequestAsync(sAddress);
			var amountInEther = Web3.Convert.FromWei(myBalance.Value);
			return (double)amountInEther;
		}
		*/

		/*
		private static async Task<Contract> GetERC20ARBContract(Web3 web, string sSymbol)
		{
			string contractAddress = EthereumProcs.GetContractConfig("ARB", sSymbol);
			string sJson = EthereumProcs.GetContractABI("ARB-ERC20");//The ARB contract erc-20
			var contract = web.Eth.GetContract(sJson, contractAddress);
			return contract;
		}
		*/


		public static Contract GetERC20BSCGenericContract(Web3 web, string sContract)
		{
			string sJson = EthereumProcs.GetContractABI("ARB-ERC20");
			var contract = web.Eth.GetContract(sJson, sContract);
			return contract;
		}


		public static Contract GetERC20Contract2(Web3 web, string sContractAddress)
		{
			string sJson = EthereumProcs.GetContractABI(sContractAddress);
			var contract = web.Eth.GetContract(sJson, sContractAddress);
			return contract;
		}


		private static Contract GetChainLinkContractBSC(Web3 web3, string sSymbol)
		{
			string sAddress = "";
			if (sSymbol == "SHIB/USD")
			{
				sAddress = "0xA615Be6cb0f3F36A641858dB6F30B9242d0ABeD8";

			}
			else if (sSymbol == "BTC/USD")
			{
				sAddress = "0x264990fbd0A4796A3E3d8E37C4d5F87a3aCa5Ebf";

			}
			else if (sSymbol == "BNB/USD")
			{
				sAddress = "0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE";

			}
			//string contractAddress = EthereumProcs.GetContractConfig("ARB", sSymbol);
			string sJson = EthereumProcs.GetContractABI("CHAINLINK-ORACLE");
			var contract = web3.Eth.GetContract(sJson, sAddress);
			return contract;
		}

		public static async Task<double> GetNativeEthereumBalanceARB(string sAddress)
		{
			Web3 web3 = GetWeb3ConnectionARB(GetFoundationERC20KeyPair());
			var balance = await web3.Eth.GetBalance.SendRequestAsync(sAddress);
			double etherAmount = (double)Web3.Convert.FromWei(balance.Value);
			return etherAmount;
		}

		public static async Task<double> GetNativeEthereumBalanceBSC(BBPKeyPair bkp)
		{
			Web3 web3 = GetWeb3ConnectionBSC(bkp);
			var balance = await web3.Eth.GetBalance.SendRequestAsync(bkp.PubKey);
			double etherAmount = (double)Web3.Convert.FromWei(balance.Value);
			return etherAmount;
		}


		/*
		public static async Task<double> GetERC20BalanceARB(string sSymbol, string sAddress)
		{
			Web3 web3 = await GetWeb3ConnectionARB(GetFoundationERC20KeyPair());
			Contract c = await GetERC20ARBContract(web3, sSymbol);
			var balanceFunction = c.GetFunction("balanceOf");
			var mybal = await balanceFunction.CallAsync<BigInteger>(sAddress);
			var amt = Web3.Convert.FromWei(mybal);
			return (double)amt;
		}
		*/

		/*

		public static async Task<string> SendERC20TokensARB(string sFromERCAddress, string sERCPrivateKey,
			string sSymbol, string sToAddress, double nAmount)
		{
			try
			{
				BBPKeyPair b = new BBPKeyPair();
				b.PrivKey = sERCPrivateKey;
				Web3 web3 = await GetWeb3ConnectionARB(b);
				var contract = await GetERC20ARBContract(web3, sSymbol);
				var transferFunction = contract.GetFunction("transfer");
				BigInteger amountToSend = ToWei(nAmount);
				var gasPrice2 = await transferFunction.EstimateGasAsync(sFromERCAddress, null, null, sToAddress, amountToSend);
				var receipt = await transferFunction.SendTransactionAndWaitForReceiptAsync(sFromERCAddress, gasPrice2, null, null, sToAddress, amountToSend);
				string stxid = receipt.TransactionHash.ToString();
				return stxid;
			}
			catch (Exception ex)
			{
				return String.Empty;
			}
		}
		*/



		// Nethereum's ...AndWaitForReceiptAsync returns a receipt even when the transaction REVERTED (status 0); it does
		// not throw. Anything that treats "we got a txid" as "it happened" (the bridge pays the other leg on it) must
		// call this first. Throws, so the callers' existing catch blocks turn it into OrderResult.Error. (2026-11-20)
		public static void EnsureReceiptSucceeded(Nethereum.RPC.Eth.DTOs.TransactionReceipt? r, string sWhat)
		{
			if (r == null || r.Status == null || r.Status.Value != 1)
			{
				string sTxid = r?.TransactionHash ?? "?";
				throw new Exception(sWhat + " failed on-chain (transaction reverted), txid " + sTxid);
			}
		}

		public static async Task<OrderResult> SendERC20TokensBSCBigInt(string sFromERCAddress, string sERCPrivateKey,
				string sERC20Contract, string sToAddress, BigInteger nAmount)
		{
			OrderResult or = new OrderResult();
			try
			{
				BBPKeyPair b = new BBPKeyPair();
				b.PrivKey = sERCPrivateKey;
				Web3 web3 = GetWeb3ConnectionBSC(b);
				web3.TransactionManager.UseLegacyAsDefault = true;
				var contract = GetERC20BSCGenericContract(web3, sERC20Contract);
				var transferFunction = contract.GetFunction("transfer");
				var gasPrice2 = await transferFunction.EstimateGasAsync(sFromERCAddress, null, null, sToAddress, nAmount);
				var receipt = await transferFunction.SendTransactionAndWaitForReceiptAsync(sFromERCAddress, gasPrice2,
					null, null, sToAddress, nAmount);
				EnsureReceiptSucceeded(receipt, "Token transfer");
				or.TXID = receipt.TransactionHash.ToString();
				return or;
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
				return or;
			}
		}


		/*


		public static async Task<string> SendNativeEthereumGasARB(string sToEtherPubKey)
		{
			try
			{
				double nCurBal = await GetNativeEthereumBalanceARB(sToEtherPubKey);
				double nThresh = .00050;
				if (nCurBal > nThresh * .90)
				{
					return "";
				}
				Web3 web3 = await GetWeb3ConnectionARB(GetFoundationERC20KeyPair());
				double nAmount = nThresh;
				BigInteger amountToSend = new BigInteger(nAmount * (1000000000000000000));
				var contract = await GetERC20ARBContract(web3, "ARB");
				var transferFunction = contract.GetFunction("transfer");
				var gas = await transferFunction.EstimateGasAsync(FOUNDATION_ETHER_ADDRESS, null, null, sToEtherPubKey, amountToSend);
				var transaction = await web3.Eth.GetEtherTransferService()
				.TransferEtherAndWaitForReceiptAsync(sToEtherPubKey, (decimal)nAmount, null, gas);
				string stxid = transaction.TransactionHash.ToString();
				return stxid;
			}
			catch (Exception ex)
			{
				return String.Empty;
			}
		}
		*/



		public static async Task<OrderResult> SendNativeEthereumGasBSC(BBPKeyPair bkp, string sToEtherPubKey, double nAmt)
		{
			OrderResult or = new OrderResult();
			try
			{
				Web3 web3 = GetWeb3ConnectionBSC(bkp);
				BigInteger amountToSend = new BigInteger(nAmt * (1000000000000000000));
				var contract = GetERC20BSCGenericContract(web3, Ethereum.msBBPERC20Contract);
				var transferFunction = contract.GetFunction("transfer");
				var gas = await transferFunction.EstimateGasAsync(bkp.PubKey, null, null, sToEtherPubKey, amountToSend);
				var transaction = await web3.Eth.GetEtherTransferService()
				.TransferEtherAndWaitForReceiptAsync(sToEtherPubKey, (decimal)nAmt, null, gas);
				EnsureReceiptSucceeded(transaction, "BNB gas transfer");
				or.TXID = transaction.TransactionHash.ToString();
				return or;
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
				return or;
			}
		}


		// Note, in the main BBP BEP-20 contract (ERC-20), this allows them to withdraw the original staked SHIBA used that minted the coins.
		[Function("RequestFullyVestedRewards", "uint256")]
		public class RequestFullyVestedRewardsFunction : FunctionMessage
		{
			[Parameter("uint256", "amount", 1)]
			public BigInteger amount { get; set; }
		}



		// 18-decimal token units -> whole tokens. (Fixed 2026-11-21: divided by 10^17 (one zero short), so every value
		// read back from the chain was 10x too big - e.g. NFT Buy It Now prices - while ToWei below correctly uses 10^18.)
		public static double FromWei(BigInteger b)
		{
			return (double)b / 1e18;
		}
		public static BigInteger ToWei(double n)
		{
			double e1 = n * 1000000000000000000;
			BigInteger e2 = (BigInteger)e1;
			return e2;
		}

		
		public static async Task<string> WithdrawSHIBAFromERCContract(BBPKeyPair ercbp, int nAmount)
		{
			try
			{
				Web3 web3 = GetWeb3ConnectionBSC(ercbp);
				var contract = GetERC20Contract2(web3, Ethereum.msBBPERC20Contract);
				var transferHandler = web3.Eth.GetContractTransactionHandler<RequestFullyVestedRewardsFunction>();
				var transfer = new RequestFullyVestedRewardsFunction()
				{
					amount = nAmount
				};

				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
				var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPERC20Contract, transfer, cts);
				return transactionReceipt.TransactionHash.ToString();
			}
			catch (Exception)
			{
				return "";
			}
		}

		// Main ERC20 contract - Mine coins that you have SHIBA deposited on.
		[Function("MineCoins", "uint256")]
		public class MineNewCoinsFunction : FunctionMessage
		{
			[Parameter("uint256", "mint_amount", 2)]
			public BigInteger mint_amount { get; set; }

		}
		public static async Task<OrderResult> MintCoinsFromERCContract(BBPKeyPair ercbp, decimal nAmount)
		{
			OrderResult or = new OrderResult();
			try
			{
				Web3 web3 = GetWeb3ConnectionBSC(ercbp);
				var contract = GetERC20Contract2(web3, Ethereum.msBBPERC20Contract);
				var transferHandler = web3.Eth.GetContractTransactionHandler<MineNewCoinsFunction>();
				var transfer = new MineNewCoinsFunction()
				{
					mint_amount = nAmount.ToBigInt18()
				};

				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
				var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPERC20Contract, transfer, cts);
				EnsureReceiptSucceeded(transactionReceipt, "Mint");
				or.TXID = transactionReceipt.TransactionHash.ToString();
				return or;
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
				return or;
			}
		}

		// BBP token V2: SHIBA is locked with approve + DepositShiba (the contract pulls it with transferFrom).
		// Replaces V1's "transfer SHIBA, then AckDeposit", which let anyone claim SHIBA they hadn't deposited. (2026-11-20)
		[Function("DepositShiba")]
		public class DepositShibaFunction : FunctionMessage
		{
			[Parameter("uint256", "amount", 1)]
			public BigInteger amount { get; set; }
		}

		public static async Task<OrderResult> DepositShibaToERCContract(BBPKeyPair ercbp, int nAmount)
		{
			OrderResult or0 = new OrderResult();
			try
			{
				BigInteger nWei = ((decimal)nAmount).ToBigIntPower(18);
				Web3 web3 = GetWeb3ConnectionBSC(ercbp);

				// 1. Allow the BBP contract to pull exactly this much SHIBA.
				var shibaService = web3.Eth.ERC20.GetContractService(Ethereum.msShibaContract);
				var approveReceipt = await shibaService.ApproveRequestAndWaitForReceiptAsync(Ethereum.msBBPERC20Contract, nWei);
				EnsureReceiptSucceeded(approveReceipt, "SHIBA approve");

				// 2. Lock it in the BBP contract (credited to this caller only).
				var depositHandler = web3.Eth.GetContractTransactionHandler<DepositShibaFunction>();
				var deposit = new DepositShibaFunction() { amount = nWei };
				using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
				var transactionReceipt = await depositHandler.SendRequestAndWaitForReceiptAsync(Ethereum.msBBPERC20Contract, deposit, cts);
				EnsureReceiptSucceeded(transactionReceipt, "SHIBA deposit");
				or0.TXID = transactionReceipt.TransactionHash.ToString();
				return or0;
			}
			catch (SmartContractCustomErrorRevertException ex)
			{
				or0.Error = ex.Message;
				return or0;
			}
			catch (Exception ex)
			{
				or0.Error = ex.Message;
				return or0;
			}
		}


		public static BBPKeyPair GetFoundationERC20KeyPair()
		{
			BBPKeyPair bkp = new BBPKeyPair();
			bkp.PubKey = BMSCommon.Common.GetConfigKeyValue("ERC20PubKey");
			bkp.PrivKey = BMSCommon.Common.GetConfigKeyValue("ERC20PrivKey");
			return bkp;
		}
		// ---- Move derived-wallet funds to MetaMask (2026-11-22) ----
		// The last use of a server-derived BSC key: sends ALL SHIBA, BBP (v2) and BNB (minus the gas for that transfer) from
		// the derived wallet to sToAddress. The caller must make sure sToAddress is the user's own MetaMask address.
		// Tokens go first because they need BNB for gas; BNB goes last.
		public static async Task<OrderResult> SweepDerivedWalletBSC(BBPKeyPair bkpFrom, string sToAddress)
		{
			OrderResult or = new OrderResult();
			List<string> lDone = new List<string>();
			List<string> lErrors = new List<string>();
			try
			{
				Web3 web3 = GetWeb3ConnectionBSC(bkpFrom);
				web3.TransactionManager.UseLegacyAsDefault = true;

				BigInteger nShiba = await GetERC20BSCGenericContract(web3, msShibaContract).GetFunction("balanceOf").CallAsync<BigInteger>(bkpFrom.PubKey);
				BigInteger nBBP = await GetERC20BSCGenericContract(web3, msBBPERC20Contract).GetFunction("balanceOf").CallAsync<BigInteger>(bkpFrom.PubKey);
				BigInteger nBNB = (await web3.Eth.GetBalance.SendRequestAsync(bkpFrom.PubKey)).Value;

				if (nShiba == 0 && nBBP == 0 && nBNB == 0)
				{
					or.Error = "Your old wallet " + bkpFrom.PubKey + " is already empty.";
					return or;
				}
				if ((nShiba > 0 || nBBP > 0) && nBNB == 0)
				{
					or.Error = "Your old wallet " + bkpFrom.PubKey + " holds tokens but has no BNB to pay gas. "
						+ "Send about 0.0005 BNB to it, then try again.";
					return or;
				}

				foreach (var (sSymbol, sContract, nAmt) in new[] { ("SHIBA", msShibaContract, nShiba), ("BBP", msBBPERC20Contract, nBBP) })
				{
					if (nAmt <= 0) continue;
					OrderResult orT = await SendERC20TokensBSCBigInt(bkpFrom.PubKey, bkpFrom.PrivKey, sContract, sToAddress, nAmt);
					if (String.IsNullOrEmpty(orT.Error))
						lDone.Add(FromWei(nAmt).ToString("0.########") + " " + sSymbol + " (TX " + orT.TXID + ")");
					else
						lErrors.Add(sSymbol + ": " + orT.Error);
				}

				// BNB: whatever is left after the token transfers, minus the gas for this transfer. The gas is estimated, not
				// fixed at 21000: a MetaMask "smart account" (EIP-7702 delegated) runs code when it receives BNB and needs more.
				nBNB = (await web3.Eth.GetBalance.SendRequestAsync(bkpFrom.PubKey)).Value;
				BigInteger nGasPrice = (await web3.Eth.GasPrice.SendRequestAsync()).Value;
				var tiEst = new Nethereum.RPC.Eth.DTOs.CallInput { From = bkpFrom.PubKey, To = sToAddress, Value = new Nethereum.Hex.HexTypes.HexBigInteger(1) };
				BigInteger nGas = (await web3.Eth.Transactions.EstimateGas.SendRequestAsync(tiEst)).Value;
				nGas = nGas * 12 / 10;   // 20% headroom; unused gas is not charged
				BigInteger nSend = nBNB - nGas * nGasPrice;
				if (nSend > 0)
				{
					var ti = new Nethereum.RPC.Eth.DTOs.TransactionInput
					{
						From = bkpFrom.PubKey,
						To = sToAddress,
						Value = new Nethereum.Hex.HexTypes.HexBigInteger(nSend),
						Gas = new Nethereum.Hex.HexTypes.HexBigInteger(nGas),
						GasPrice = new Nethereum.Hex.HexTypes.HexBigInteger(nGasPrice)
					};
					try
					{
						var r = await web3.Eth.TransactionManager.SendTransactionAndWaitForReceiptAsync(ti);
						EnsureReceiptSucceeded(r, "BNB transfer");
						lDone.Add(FromWei(nSend).ToString("0.##########") + " BNB (TX " + r.TransactionHash + ")");
					}
					catch (Exception exB)
					{
						lErrors.Add("BNB: " + exB.Message);
					}
				}
			}
			catch (Exception ex)
			{
				lErrors.Add(ex.Message);
			}
			or.Address = bkpFrom.PubKey;
			or.TXID = String.Join("; ", lDone);
			or.Error = String.Join("; ", lErrors);
			return or;
		}

		public static async Task<OrderResult> SendShiba(BBPKeyPair ercbp, BigInteger ShibaAmount, string sToAddress)
		{
			string sShibaContract = "0x2859e4544C4bB03966803b044A93563Bd2D0DD4D";
			OrderResult or = await Ethereum.SendERC20TokensBSCBigInt(ercbp.PubKey, ercbp.PrivKey, sShibaContract, sToAddress, ShibaAmount);
			return or;
		}


		/*
		private static async Task<OrderResult> SendERC20BBPToRouter(BBPKeyPair ercbp, BigInteger nTotal)
		{
			OrderResult or1 = await Ethereum.SendERC20TokensBSCBigInt(ercbp.PubKey, ercbp.PrivKey, Ethereum.msBBPERC20Contract, Ethereum.msBBPRouterContract,
				nTotal);
			return or1;
		}
		*/


		/* END OF EXCHANGE FUNCTIONS */





	}
}