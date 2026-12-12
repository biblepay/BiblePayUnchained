using BBP.ModelNew.Shared;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BBPAPI.Interface.Core;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
	public static class NFTLogic
	{

        public async static Task<OrderResult> MintNFT(RetiredNFT n)
		{
            OrderResult o = await core.ReturnObjectFromHex<OrderResult>("nft/MintNFT", n);
			return o;
        }

        public async static Task<List<RetiredNFT>> GetAllNFTs(Searcher s)
        {
            List<RetiredNFT> l = await core.ReturnObjectFromHex<List<RetiredNFT>>("nft/GetAllNFTs", s);
            return l;
        }

        // Copy an NFT's on-chain state (owner, price, marketable, deleted) into the NFT table after a MetaMask action.
        public async static Task<OrderResult> SyncNFT(string sTokenID)
        {
            RetiredNFT n = new RetiredNFT();
            n.TokenID = sTokenID;
            OrderResult o = await core.ReturnObjectFromHex<OrderResult>("nft/SyncNFT", n);
            return o;
        }
    }
}
