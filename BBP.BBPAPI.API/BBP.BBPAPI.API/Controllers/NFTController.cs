using BBP.CORE.API.Database;
using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities.BEP20;
using BBP.ModelNew.Shared;
using BBPAPI;
using BBPModelShared;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using Nethereum.Contracts;
using System.Reflection;
using static bbp.core.api.Controllers.CoreController;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BBPAPI.DB;
using static BMSCommon.Encryption;
namespace bbp.core.api.Controllers;

[ApiController]
public class NFTController
{



    public NFTController()
    {
    }

    // First token id minted on NFT v2 (0x72fd...). Everything below came from the retired v1 contract.
    public const int FirstV2TokenId = 1001;

    [RequireUser]
    [HttpPost]
    [Route("api/nft/GetNFT")]
    public async Task<string> GetNFT([FromHeader] string body)
    {
        Searcher ds = Des<DataSearch>(body);
        RetiredNFT nft = await NFTBEP20.GetBNBNFT(Ethereum.msBBPNFTContract, ds.TokenID);
        return SerHex(nft);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/nft/GetALLNFTs")]
    public async Task<string> GetALLNFTs([FromHeader] string body)
    {
        Searcher ds = Des<Searcher>(body);
        // Only NFT v2 tokens (2026-11-21): v1 tokens (#1000 and below, all Rob's) don't exist on the v2 contract,
        // so they can't be bought or edited; their old rows stay in the table but aren't listed.
        List<RetiredNFT> l = NFTProcs.GetNFTs2().Where(a => a.TokenID.ToInt32() >= FirstV2TokenId).ToList();
        return SerHex(l);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/nft/MintNFT")]
    public async Task<string> MintNFT([FromHeader] string body)
    {
        // Non-custodial (2026-11-21): the foundation still signs the mint (it is the NFT contract's minter), but the NFT
        // goes to the user's own MetaMask address (OwnerERC20Address from the page), not a key derived from their
        // signature. The user then manages and sells it from MetaMask. The login signature comes along only to prove
        // the caller owns that address (see the anti-spam check below); it is cleared before anything is stored.
        RetiredNFT n = Des<RetiredNFT>(body);
        OrderResult or = new OrderResult();
        if (n == null || !IsEvmAddress(n.OwnerERC20Address))
        {
            or.Error = "Please connect MetaMask first (no valid owner address).";
            return SerHex(or);
        }
        BBPKeyPair owner = new BBPKeyPair();
        owner.PubKey = n.OwnerERC20Address;

        // Anti-spam (2026-12-12): the foundation pays the gas for every mint, so only a wallet holding more than
        // MinBBPToMintNFT BBP (the BEP-20 token) may mint, and the caller must prove it is that wallet: ERC20Signature
        // is the MetaMask login signature over WalletLoginMessage, and its signer must be the owner address.
        // Nothing is charged; the balance is only checked.
        string sSigner = String.Empty;
        try
        {
            if (!String.IsNullOrEmpty(n.ERC20Signature))
                sSigner = new Nethereum.Signer.EthereumMessageSigner().EncodeUTF8AndEcRecover(ExchangeController.WalletLoginMessage, n.ERC20Signature);
        }
        catch (Exception)
        {
            // not a valid signature: sSigner stays empty and the check below rejects it
        }
        n.ERC20Signature = String.Empty;   // it also derives the user's legacy keys: never store or log it
        if (!sSigner.Equals(n.OwnerERC20Address, StringComparison.OrdinalIgnoreCase))
        {
            or.Error = "Your MetaMask session does not match its signature. Please reconnect MetaMask.";
            return SerHex(or);
        }
        OrderResult orBal = await Ethereum.GetERC20BalanceBSC(owner, "BBP");
        if (!String.IsNullOrEmpty(orBal.Error))
        {
            BMSCommon.Common.Log("MintNFT: balance check failed for " + n.OwnerERC20Address + ": " + orBal.Error);
            or.Error = "Unable to read your BBP balance right now. Please try again.";
            return SerHex(or);
        }
        if (orBal.Balance <= MinBBPToMintNFT)
        {
            or.Error = "You need more than " + MinBBPToMintNFT + " BBP in your MetaMask wallet to create an NFT (you have "
                + Math.Round(orBal.Balance, 2) + ").";
            return SerHex(or);
        }

        or = await NFTBEP20.MintNFT(owner, n);
        return SerHex(or);
    }

    // A wallet must hold more than this much BBP (BEP-20) to mint an NFT. Shown to users in NFTAdd too.
    public const double MinBBPToMintNFT = 10;

    private static bool IsEvmAddress(string? s)
    {
        return !String.IsNullOrEmpty(s) && System.Text.RegularExpressions.Regex.IsMatch(s, "^0x[0-9a-fA-F]{40}$");
    }

    // After the user changes an NFT from MetaMask (buy, list/price, delete), copy the ON-CHAIN state into the NFT table:
    // owner (ownerOf), Buy It Now price, marketable, deleted. Nothing is taken from the request except the token id,
    // so anyone may call it; it can only make the database agree with the chain. (2026-11-21)
    [RequireUser]
    [HttpPost]
    [Route("api/nft/SyncNFT")]
    public async Task<string> SyncNFT([FromHeader] string body)
    {
        RetiredNFT nIn = Des<RetiredNFT>(body);
        OrderResult or = new OrderResult();
        if (nIn == null || String.IsNullOrEmpty(nIn.TokenID))
        {
            or.Error = "Token id required.";
            return SerHex(or);
        }
        RetiredNFT? n = NFTProcs.GetNFTs2().FirstOrDefault(a => a.TokenID == nIn.TokenID);
        if (n == null)
        {
            or.Error = "NFT not found.";
            return SerHex(or);
        }
        string sOwner = await NFTBEP20.GetNFTOwner(Ethereum.msBBPNFTContract, nIn.TokenID.ToInt32());
        if (!IsEvmAddress(sOwner))
        {
            or.Error = "Could not read the NFT's owner from the chain.";
            return SerHex(or);
        }
        RetiredNFT chain = await NFTBEP20.GetBNBNFT(Ethereum.msBBPNFTContract, new System.Numerics.BigInteger(nIn.TokenID.ToInt32()));
        n.OwnerERC20Address = sOwner;
        n.BuyItNowAmount = chain.BuyItNowAmount;
        n.Marketable = chain.Marketable;
        n.Deleted = chain.Deleted;
        n.SoulBound = chain.SoulBound;
        NFTProcs.UpsertNFT(n);
        or.TXID = "synced";
        return SerHex(or);
    }


    // Retired 2026-11-22 (custody removal): EditNFT and BuyItNow signed with keys derived from the user's MetaMask signature.
    // MetaMask now edits and buys on-chain (MetaMask.NFT_Edit / NFT_BuyItNow) and api/nft/SyncNFT copies the result.

}
