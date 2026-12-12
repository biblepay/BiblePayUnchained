using BMSCommon;
using BMSCommon.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BBPAPI.Service;
using static BMSCommon.Model.BitcoinSyncModel;
using static BBPAPI.Interface.Core;
using BBP.ModelNew.Shared;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
	public static class WebRPC
	{
		public static string GetFDPubKey(bool fTestNet)
		{
			string sPubKey = fTestNet ? "yTrEKf8XQ7y7tychC2gWuGw1hsLqBybnEN" : "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM";
			return sPubKey;
		}

		public async static Task<bool> GObjectPrepare(Proposal p)
		{
			bool f = await core.ReturnObject<bool>("webrpc/GObjectPrepare", p);
			return f;
		}

		public async static Task<bool> GObjectSubmit(Proposal p)
		{
			bool f = await core.ReturnObject<bool>("webrpc/GObjectSubmit", p);
			return f;
		}

		public async static Task<string> GetAddressUTXOs(BBPNetAddress a)
		{
			string s = await core.ReturnObject<string>("webrpc/GetAddressUTXOs", a);
			return s;
		}
		public async static Task<SupplyType> GetSupply(bool fTestNet)
		{
			SupplyType r = await core.ReturnObject<SupplyType>("webrpc/GetSupply", fTestNet);
			return r;
		}

		public async static Task<BitcoinSyncBlock> GetBlock(BBPNetHeight h)
		{
			BitcoinSyncBlock r = await core.ReturnObject<BitcoinSyncBlock>("webrpc/GetBlock", h);
			return r;
		}


		public async static Task<bool> ValidateBBPAddress(BBPNetAddress a)
		{
			bool r = await core.ReturnObject<bool>("webrpc/ValidateBBPAddress", a);
			return r;
		}

		public static async Task<bool> SubmitProposals(User u)
		{
			string sChain = u.Permissions.TestNet ? "test" : "main";
			List<Proposal> dt = await BBPAPI.Interface.Repository.GetDatabaseObjectsAsync<Proposal>("proposal");
			dt = dt.Where(s => s.Chain == sChain && String.IsNullOrEmpty(s.SubmitTXID) && s.PrepareTXID.Length > 0
					&& s.Added > DateTime.Now.AddDays(-30)).ToList();
			for (int y = 0; y < dt.Count; y++)
			{
				Proposal p = dt[y];
				p.TestNet = u.Permissions.TestNet;
				p.User = u;
				if (p.Added > DateTime.Now.AddDays(-30))
				{
					bool fSubmitted = await BBPAPI.Interface.WebRPC.GObjectSubmit(p);
				}
			}
			return true;
		}

		public async static Task<DACResult> SendRawTx(BBPNetHex h)
		{
			DACResult r = await core.ReturnObject<DACResult>("webrpc/SendRawTx", h);
			return r;
		}
		public async static Task<List<MasternodeListItem>> GetMasternodeList(bool fTestnet)
		{
			List<MasternodeListItem> r = await core.ReturnObject<List<MasternodeListItem>>("webrpc/GetMasternodeList", fTestnet);
			return r;
		}
		internal static async Task<double> QueryAddressBalanceCached(bool fTestNet, string sAddress, int nMaxAgeInSeconds)
		{
			BBPNetAddress b = new BBPNetAddress();
			b.TestNet = fTestNet;
			b.Address = sAddress;

			string sCached = BMSCommon.MemoryCache.GetKeyValue("utxo_" + sAddress, nMaxAgeInSeconds);
			if (String.IsNullOrEmpty(sCached))
			{
				sCached = await BBPAPI.Interface.WebRPC.GetAddressUTXOs(b);
				BMSCommon.MemoryCache.SetKeyValue("utxo_" + sAddress, sCached);
			}
			double nBal = await QueryAddressBalanceNewMethod(b);
			return nBal;
		}


		internal static async Task<double> QueryAddressBalanceNewMethod(BBPNetAddress bn)
		{
			string sUTXOData = await BBPAPI.Interface.WebRPC.GetAddressUTXOs(bn);
			double nBal = CalculateAddressBalance(sUTXOData);
			return nBal;
		}
		internal static double CalculateAddressBalance(string sData)
		{
			try
			{
				dynamic oJson = JsonConvert.DeserializeObject<dynamic>(sData);
				double nTotal = 0;
				foreach (var j in oJson)
				{
					BalanceUTXO u = new BalanceUTXO();
					u.Amount = j["satoshis"] / 10000000000000;
					u.index = Convert.ToInt32(j["outputIndex"].Value);
					u.TXID = (string)j["txid"];
					u.Height = (int)j["height"].Value;
					u.Address = j["address"].Value;
					nTotal += u.Amount;
				}
				return nTotal;
			}
			catch (Exception)
			{
				// Wrong chain?
				return -1;
			}
		}

        public async static Task<DACResult> SendMoney(SendMoneyRequestNative m)
        {
            DACResult r = await core.ReturnObject<DACResult>("webrpc/SendMoney", m);
            return r;
        }


    }
}

