using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities.BEP20;
using BBP.CORE.API.Utilities.CryptoExchange;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using NBitcoin.Crypto;
using System.Numerics;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BMSCommon.Encryption;
namespace bbp.core.api.Controllers;

[ApiController]
public class ExchangeController
{
    public ExchangeController()
    {
    }


    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetOrderBook")]
    public async Task<string> GetOrderBook([FromHeader] string body)
    {

        Order o1 = Des<Order>(body);
        if (o1.Action == "refresh")
        {
            await ExchangeBEP20.RunMatcher();
        }

        BBPKeyPair bkp = new BBPKeyPair();
        OrderBook o = await ExchangeBEP20.GetExchangeOrders();
        return SerHex(o);
    }

    private User? GetUserBySession(string sSessionID)
    {
        List<User> u = QuorumUtils.GetBBPDatabaseObjects<User>();
        u = u.Where(a => a.id == sSessionID).ToList();
        if (u.Count > 0)
        {
            return u[0];
        }
        return null;
    }

    // Retired 2026-11-22 (custody removal): PlaceExchangeTrade, CancelTrade, SendBEP20Asset, SendBEP20AssetOverBridge,
    // SendNativeAssetOverBridge, MintCoins and PayStaker signed with keys derived from the user's MetaMask signature.
    // MetaMask now signs these actions in the browser (Resources/MetaMask.cs) and the bridge uses deposit addresses.

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetERC20BalanceBSC")]
    public async Task<string> GetERC20BalanceBSC([FromHeader] string body)
    {
        Order o = Des<Order>(body);
        BBPKeyPair bkp = Sanctuary.GetUserKeyPair(o);
        if (o.UseNative == 1)
        {
            bkp.PubKey = o.Session.ERC20Address;
        }
        OrderResult or = await Ethereum.GetERC20BalanceBSC(bkp, o.Symbol);
        OrderResult orPrice = await PricingService.GetPriceQuote(o.Symbol);
        or.Price = orPrice.Price;
        return SerHex(or);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetPriceQuote")]
    public async Task<string> GetPriceQuote([FromHeader] string body)
    {
        BBP.ModelNew.Shared.PriceQuote q = Des<BBP.ModelNew.Shared.PriceQuote>(body);
        OrderResult or = await PricingService.GetPriceQuote(q.Symbol);
        return SerHex(or);
    }


    // ---- Move derived-wallet funds to MetaMask (2026-11-22) ----
    // Sends everything in the user's old server-derived BSC wallet (SHIBA, BBP, BNB) to their MetaMask address.
    // The destination is not taken on trust: it must be the address that signed the login message
    // 'unchained.biblepay.org.wallet' (the same signature the derived key comes from), so the funds can only go to
    // the MetaMask wallet that owns them.
    public const string WalletLoginMessage = "unchained.biblepay.org.wallet";
    private static readonly SemaphoreSlim mSweepLock = new SemaphoreSlim(1, 1);

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/MoveDerivedFundsToMetaMask")]
    public async Task<string> MoveDerivedFundsToMetaMask([FromHeader] string body)
    {
        Order o = Des<Order>(body);
        OrderResult or = new OrderResult();
        string sSig = o?.Session?.ERC20Signature ?? String.Empty;
        string sMetaMask = (o?.Session?.ERC20Address ?? String.Empty).Trim().ToLowerInvariant();
        if (sSig == String.Empty || sMetaMask == String.Empty)
        {
            or.Error = "Please connect MetaMask first.";
            return SerHex(or);
        }
        string sSigner = String.Empty;
        try
        {
            sSigner = new Nethereum.Signer.EthereumMessageSigner().EncodeUTF8AndEcRecover(WalletLoginMessage, sSig).ToLowerInvariant();
        }
        catch (Exception)
        {
            // not a valid signature: sSigner stays empty and the check below rejects it
        }
        if (sSigner != sMetaMask)
        {
            or.Error = "Your MetaMask session does not match its signature. Please reconnect MetaMask.";
            return SerHex(or);
        }
        BBPKeyPair bkp = Sanctuary.GetUserKeyPair(o!);
        if (String.IsNullOrEmpty(bkp.PrivKey) || bkp.PubKey.ToLowerInvariant() == sMetaMask)
        {
            or.Error = "There is no old wallet to move funds from.";
            return SerHex(or);
        }
        if (!await mSweepLock.WaitAsync(TimeSpan.FromSeconds(60)))
        {
            or.Error = "Busy, please try again in a minute.";
            return SerHex(or);
        }
        try
        {
            or = await Ethereum.SweepDerivedWalletBSC(bkp, sSigner);
        }
        finally
        {
            mSweepLock.Release();
        }
        if (!String.IsNullOrEmpty(or.Error))
        {
            BMSCommon.Common.Log("MOVE_DERIVED_FUNDS" + bkp.PubKey + " -> " + sSigner + " errors: " + or.Error);
        }
        return SerHex(or);
    }

    // ---- Bridge native -> BEP-20 with per-user deposit addresses (2026-11-22), see Service/BridgeDeposits.cs ----
    // Returns the caller's deposit address (Address) and checks it right away: TXID holds one line per deposit seen
    // (separated by newlines). The MetaMask address comes from the session without a signature; that is safe because
    // anything sent to a deposit address can only ever be paid to the MetaMask address it belongs to.
    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetBridgeDepositStatus")]
    public async Task<string> GetBridgeDepositStatus([FromHeader] string body)
    {
        Order o = Des<Order>(body);
        OrderResult or = new OrderResult();
        string sMM = (o?.Session?.ERC20Address ?? String.Empty).Trim();
        if (!BridgeDeposits.IsMetaMaskAddress(sMM))
        {
            or.Error = "Please connect MetaMask first.";
            return SerHex(or);
        }
        if (!BridgeDeposits.IsEnabled())
        {
            or.Error = "The bridge is not available on this server.";
            return SerHex(or);
        }
        or.Address = BridgeDeposits.GetDepositAddress(sMM);
        List<string> lNotes = await BridgeDeposits.ProcessOne(sMM);
        or.TXID = String.Join("\n", lNotes);
        return SerHex(or);
    }

    // ---- Bridge safety (2026-11-20) ----
    // One bridge operation at a time: both directions spend from the foundation's wallets, and running them
    // concurrently lets two requests pass the same balance checks.
    internal static readonly SemaphoreSlim mBridgeLock = new SemaphoreSlim(1, 1);   // also used by Service/BridgeDeposits
    // (BridgeLockWaitSeconds and BridgeInputError were removed 2026-11-22 with the custodial bridge endpoints that used them.)


    // ---- Non-custodial bridge BEP-20 -> native (2026-11-21) ----
    // 1. The user's MetaMask sends BBP (v2) to the foundation's BEP-20 address (Ethereum.msFoundationPubKeyERC20).
    // 2. MetaMask signs the claim text  "BBPBRIDGE|<deposit txid, lower case>|<native BBP address>".
    // 3. This endpoint verifies ON-CHAIN that the deposit succeeded, is a BBP transfer to the foundation, has at least
    //    3 confirmations, and that the claim was signed by the deposit's sender; records the txid in BridgeClaim (primary
    //    key, so it can only ever be paid once); then pays the same amount of native BBP from the foundation.
    // Nothing is trusted from the request except the txid, the native address and the signature.
    // Body: Order with TXID = deposit txid, ToAddress = native BBP address, ERC20Signature = the claim signature.
    public const string BridgeClaimPrefix = "BBPBRIDGE";
    private const int BridgeMinConfirmations = 3;
    private static bool mBridgeTableReady = false;

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/ClaimBEP20BridgeDeposit")]
    public async Task<string> ClaimBEP20BridgeDeposit([FromHeader] string body)
    {
        Order o = Des<Order>(body);
        OrderResult or = new OrderResult();
        if (o == null || !System.Text.RegularExpressions.Regex.IsMatch(o.TXID ?? "", "^0x[0-9a-fA-F]{64}$"))
        {
            or.Error = "Invalid deposit transaction id.";
            return SerHex(or);
        }
        if (String.IsNullOrWhiteSpace(o.ToAddress) || !WebRPC.ValidateBiblepayAddress(false, o.ToAddress.Trim()))
        {
            or.Error = "Invalid native BBP address.";
            return SerHex(or);
        }
        if (!await mBridgeLock.WaitAsync(TimeSpan.FromSeconds(60)))
        {
            or.Error = "The bridge is busy, please try again in a minute.";
            return SerHex(or);
        }
        try
        {
            return await ClaimBEP20BridgeDepositLocked(o.TXID.ToLowerInvariant(), o.ToAddress.Trim(), o.ERC20Signature ?? String.Empty);
        }
        finally
        {
            mBridgeLock.Release();
        }
    }

    private static async Task<string> ClaimBEP20BridgeDepositLocked(string sTxid, string sNativeAddress, string sClaimSig)
    {
        OrderResult or = new OrderResult();
        or.TXID = sTxid;
        var web3 = Ethereum.GetWeb3ConnectionBSC(Ethereum.GetFoundationERC20KeyPair());

        // 1. The deposit transaction: succeeded, deep enough.
        var rc = await web3.Eth.Transactions.GetTransactionReceipt.SendRequestAsync(sTxid);
        if (rc == null)
        {
            or.Error = "Deposit not found yet. Please wait a few seconds and try again.";
            return SerHex(or);
        }
        if (rc.Status == null || rc.Status.Value != 1)
        {
            or.Error = "The deposit transaction failed on-chain.";
            return SerHex(or);
        }
        var latest = await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
        if (latest.Value - rc.BlockNumber.Value + 1 < BridgeMinConfirmations)
        {
            or.Error = "Waiting for confirmations. Please try again in a few seconds.";
            return SerHex(or);
        }

        // 2. Find the BBP Transfer(from, foundation, amount) in it.
        string sFoundation = Ethereum.msFoundationPubKeyERC20.ToLowerInvariant();
        string sToken = Ethereum.msBBPERC20Contract.ToLowerInvariant();
        string sSender = String.Empty;
        BigInteger biAmount = 0;
        foreach (var log in rc.Logs)
        {
            var topics = log.Topics;
            if (topics == null || topics.Length < 3) continue;
            if ((log.Address ?? "").ToLowerInvariant() != sToken) continue;
            if (!topics[0].ToString()!.StartsWith("0xddf252ad", StringComparison.OrdinalIgnoreCase)) continue;   // Transfer
            string sTo = "0x" + topics[2].ToString()!.Substring(26).ToLowerInvariant();
            if (sTo != sFoundation) continue;
            sSender = "0x" + topics[1].ToString()!.Substring(26).ToLowerInvariant();
            biAmount = new Nethereum.Hex.HexTypes.HexBigInteger(log.Data).Value;
            break;
        }
        if (sSender == String.Empty || biAmount <= 0)
        {
            or.Error = "That transaction is not a BBP deposit to the bridge.";
            return SerHex(or);
        }

        // 3. The claim must be signed by the deposit's sender (so nobody else can redirect someone's deposit).
        string sMessage = BridgeClaimPrefix + "|" + sTxid + "|" + sNativeAddress;
        string sSigner = String.Empty;
        try
        {
            sSigner = new Nethereum.Signer.EthereumMessageSigner().EncodeUTF8AndEcRecover(sMessage, sClaimSig).ToLowerInvariant();
        }
        catch (Exception)
        {
            // not a valid signature: sSigner stays empty and the check below rejects it
        }
        if (sSigner != sSender)
        {
            or.Error = "The claim must be signed by the wallet that sent the deposit.";
            return SerHex(or);
        }

        // Native BBP has 8 decimals: round the 18-decimal amount down.
        BigInteger biSats = biAmount / BigInteger.Pow(10, 10);
        double nAmount = (double)biSats / 100000000.0;
        if (nAmount <= 0)
        {
            or.Error = "Deposit amount is too small.";
            return SerHex(or);
        }
        double nFoundationNative = WebRPC.QueryAddressBalanceNewMethod(false, WebRPC.GetFoundationPublicKey(false));
        if (nFoundationNative < nAmount)
        {
            or.Error = "The bridge's native BBP balance is too low right now. Your deposit is safe; please try again later or contact support with txid " + sTxid + ".";
            return SerHex(or);
        }

        // 4. Record the claim first (primary key on the txid): a second claim of the same deposit fails here.
        EnsureBridgeClaimTable();
        var ins = new System.Data.SqlClient.SqlCommand("Insert into BridgeClaim (TXID, Sender, NativeAddress, Amount, Status, Added) values (@t, @s, @n, @a, 'PENDING', getdate());");
        ins.Parameters.AddWithValue("@t", sTxid);
        ins.Parameters.AddWithValue("@s", sSender);
        ins.Parameters.AddWithValue("@n", sNativeAddress);
        ins.Parameters.AddWithValue("@a", nAmount);
        if (!BBPAPI.SQLDatabase0.ExecuteNonQuery(ins, ""))
        {
            or.Error = "This deposit has already been claimed.";
            return SerHex(or);
        }

        // 5. Pay native BBP from the foundation.
        SendMoneyRequestNative r1 = new SendMoneyRequestNative();
        r1.nAmount = nAmount;
        r1.sToAddress = sNativeAddress;
        DACResult r2 = await Sanctuary.SendMoneyPayUsingFoundationKey(r1);
        var upd = new System.Data.SqlClient.SqlCommand("Update BridgeClaim set Status=@st, NativeTXID=@nt, Note=@no where TXID=@t;");
        upd.Parameters.AddWithValue("@t", sTxid);
        upd.Parameters.AddWithValue("@st", String.IsNullOrEmpty(r2.Error) ? "PAID" : "FAILED");
        upd.Parameters.AddWithValue("@nt", r2.TXID ?? String.Empty);
        upd.Parameters.AddWithValue("@no", r2.Error ?? String.Empty);
        BBPAPI.SQLDatabase0.ExecuteNonQuery(upd, "");
        if (!String.IsNullOrEmpty(r2.Error))
        {
            BMSCommon.Common.Log("BRIDGE_CLAIM_PAYOUT_FAILED deposit=" + sTxid + " amount=" + nAmount + " to=" + sNativeAddress + " error=" + r2.Error);
            or.Error = "Your deposit was verified but the native payout failed (" + r2.Error + "). It is recorded for manual settlement; txid " + sTxid + ".";
            return SerHex(or);
        }
        or.TXID2 = r2.TXID;
        or.Balance = nAmount;
        return SerHex(or);
    }

    private static void EnsureBridgeClaimTable()
    {
        if (mBridgeTableReady) return;
        BBPAPI.SQLDatabase0.ExecuteNonQuery(new System.Data.SqlClient.SqlCommand(
            "IF OBJECT_ID('BridgeClaim','U') IS NULL CREATE TABLE BridgeClaim (TXID varchar(80) NOT NULL PRIMARY KEY, " +
            "Sender varchar(64), NativeAddress varchar(64), Amount float, Status varchar(16), NativeTXID varchar(100), " +
            "Note varchar(400), Added datetime);"), "");
        mBridgeTableReady = true;
    }






    [RequireUser]
    [HttpPost]
    [Route("api/exchange/QueryNativeBBPBalance")]
    public async Task<string> QueryNativeBBPBalance([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        // (2026-11-22) The signed-in user's per-account native wallet (Service/NativeWallet.cs), chosen by the session token.
        OrderResult or = new OrderResult();
        string sUserId = SessionTokens.CallerId(sTok);
        if (!NativeWallet.IsEnabled() || String.IsNullOrEmpty(sUserId))
        {
            or.Error = "The native wallet is not available.";
            return SerHex(or);
        }
        BBPKeyPair bkp = NativeWallet.DeriveWalletKey(sUserId);
        or.Balance = WebRPC.QueryAddressBalanceNewMethod(false, bkp.PubKey);
        or.Address = bkp.PubKey;
        return SerHex(or);
    }

    // One-time move of the user's old signature-derived native wallet into their per-account wallet (2026-11-22).
    // Keep for about 6 months (until ~2027-05-22), then retire with the signature.
    [RequireUser]
    [HttpPost]
    [Route("api/exchange/MoveLegacyNativeFunds")]
    public async Task<string> MoveLegacyNativeFunds([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Order o = Des<Order>(body);
        OrderResult or = new OrderResult();
        if (o == null || !NativeWallet.IsEnabled())
        {
            or.Error = "The native wallet is not available.";
            return SerHex(or);
        }
        DACResult r = await NativeWallet.MoveLegacyFunds(SessionTokens.CallerId(sTok), o);
        or.TXID = r.TXID ?? String.Empty;
        or.Error = r.Error ?? String.Empty;
        return SerHex(or);
    }

    // Recent activity for the wallet screen: wallet sends (by the signed-in user) and bridge transfers (by MetaMask address).
    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetWalletActivity")]
    public async Task<string> GetWalletActivity([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Order o = Des<Order>(body);
        string sMM = (o?.Session?.ERC20Address ?? String.Empty).Trim();
        List<NativeWallet.ActivityRow> l = NativeWallet.GetActivity(SessionTokens.CallerId(sTok), sMM);
        return SerHex(l);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetRandomVerse")]
    public async Task<string> GetRandomVerse([FromHeader] string body)
    {
        Order o = Des<Order>(body);
        BibleHash bh = new BibleHash();
        BibleVerse bv = new BibleVerse();
        Random r = new Random();
        int iVerse = r.Next(31102);
        string sVerse = bh.GetVerse(iVerse);
        string[] vVerse = sVerse.Split("|");
        bv.Book = bh.GetLongBook(vVerse[0]);
        bv.Chapter = vVerse[1].ToInt32();
        bv.VerseNo = vVerse[2].ToInt32();
        bv.Verse = vVerse[3].Trim().Replace("~", "");
        return SerHex(bv);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/exchange/GetStaker")]
    public async Task<string> GetStaker([FromHeader] string body)
    {
        Order o = Des<Order>(body);

        BBPKeyPair bkp = Sanctuary.GetUserKeyPair(o);
        Staker myStaker = new Staker();
        if (String.IsNullOrEmpty(o.Session.ERC20Address))
        {
            return SerHex(myStaker);
        }

        // Read-only view. BBP price and APR are pushed to the staker contract by the
        // hourly background job (PortfolioBuilder.ProcessStakerPriceAndAPR), not per request.
        List<StakerERC20> lMyStakers = await PortfolioBuilderBEP20.ListStakers(bkp);

        // Auto-enroll: only the first time, and only if the address holds BBP
        // (same rule as the daily StakeEveryoneOncePerDay job).
        bool fAlreadyStaker = lMyStakers.Any(a => a.userid.Equals(o.Session.ERC20Address, StringComparison.OrdinalIgnoreCase));
        if (!fAlreadyStaker)
        {
            BBPKeyPair bkpAddress = new BBPKeyPair();
            bkpAddress.PubKey = o.Session.ERC20Address;
            OrderResult orBal = await Ethereum.GetERC20BalanceBSC(bkpAddress, "BBP");
            if (orBal.Balance > 0)
            {
                BBPKeyPair bkpFound = Ethereum.GetFoundationERC20KeyPair();
                await PortfolioBuilderBEP20.AddStakes(bkpFound, o.Session.ERC20Address);
                lMyStakers = await PortfolioBuilderBEP20.ListStakers(bkp);
            }
        }
        myStaker.stakes = await PortfolioBuilderBEP20.ListUserStakes(bkp, o.Session.ERC20Address);
        StakerERC20? myUserStaker = lMyStakers.Where(a=> a.userid == o.Session.ERC20Address).FirstOrDefault();
        if (myUserStaker != null)
        {
            myStaker.FirstStakeTime = myUserStaker.FirstStakeTime;
            myStaker.LastStakeTime = myUserStaker.LastStakeTime;
        }

        BigInteger nextStakeAmount = await PortfolioBuilderBEP20.GetNextStakeAmount(bkp, o.Session.ERC20Address);
        myStaker.NextReward = nextStakeAmount.ToDouble18(2);
        BigInteger nAPR = await PortfolioBuilderBEP20.GetStakeAPR(bkp, o.Session.ERC20Address);
        myStaker.CurrentAPR = (double)nAPR / 10000;



        return SerHex(myStaker);

    }


    // api/exchange/GetKeypair2 was removed (2026-11-21): it returned a user's derived PRIVATE keys to anyone who sent
    // their ERC20 signature, and nothing called it.

}

