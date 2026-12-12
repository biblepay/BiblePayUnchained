//using static OptionsShared.Model.Schwab;
using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using static BBPAPI.Interface.Core;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Encryption;


namespace BBPAPI.Interface
{
	public static class Finance
	{

		private static bool fDebugging = System.Diagnostics.Debugger.IsAttached;

		private static string GetBaseURL()
		{
			string BaseURL = String.Empty;


			//fDebugging = false;


			if (fDebugging)
			{
				BaseURL = "http://127.0.0.1:9001/api/";
			}
			else
			{
				BaseURL = "https://optionsapi.biblepay.org/api/";
			}
			return BaseURL;
		}
		private static string MakeURL(string sSuffix)
		{
			string sFullURL = GetBaseURL() + sSuffix;
			return sFullURL;
		}
		internal static async Task<T> ReturnObj<T>(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			HeaderPack h = new HeaderPack();
			h.listKeys.Add("body");
			h.listValues.Add(sBody);
			string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			object oOut = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(sResp2);
			return (T)oOut;
		}

        public static string FromHexStringToUTF8(string hexString)
        {
            var bytes = new byte[hexString.Length / 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                bytes[i] = Convert.ToByte(hexString.Substring(i * 2, 2), 16);
            }

            return Encoding.UTF8.GetString(bytes); // returns: "Hello world" for "48656C6C6F20776F726C64
        }


        internal static async Task<T> ReturnObjFromHex<T>(string sEndPoint, object m)
        {
            string EP = MakeURL(sEndPoint);
            string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
            HeaderPack h = new HeaderPack();
            h.listKeys.Add("body");
            h.listValues.Add(sBody);
            string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			string sUnpacked = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(sResp2);

			string sOrig = FromHexStringToUTF8(sUnpacked);
            object oOut = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(sOrig);
            return (T)oOut;
        }


        internal static async Task<DataTable> ReturnDataTableFromXML(string sEndPoint, object m)
        {
            string EP = MakeURL(sEndPoint);
            string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
            HeaderPack h = new HeaderPack();
            h.listKeys.Add("body");
            h.listValues.Add(sBody);
            string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			// Deserialize this as XML
			string sOrigData = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(sResp2);

            DataTable dataTable = new DataTable();
            
            using (System.IO.StringReader stringReader = new System.IO.StringReader(sOrigData))
            {
                dataTable.ReadXml(stringReader);
            }
			return dataTable;
        }



		public async static Task<BBPModelShared.BBPChart> GenerateChart2(BBPChart b0)
		{
			BBPModelShared.BBPChart c = await ReturnObj<BBPModelShared.BBPChart>("options/generatechart2", b0);
			return c;
		}

		/*
		public async static Task<UnchainedReply> AuthenticateWithOAuth(SchwabAuth a)
		{
			UnchainedReply r = await ReturnObj<UnchainedReply>("td/authenticateOAuth", a);
			return r;
		}
		*/

		public async static Task<DataTable> GetDataTable(DataSearch ds)
		{
			DataTable dt = await ReturnDataTableFromXML("options/getdatatable", ds);
			return dt;
		}

        public async static Task<List<TradeIdea>> GetTradeIdeas(DataSearch ds)
        {
            List<TradeIdea> l = await Finance.ReturnObjFromHex<List<TradeIdea>>("options/GetTradeIdeas", ds);
            return l;
        }

		public async static Task<EntireAccountPosition> GetPositions(SymbolRequest sr)
		{
			EntireAccountPosition r = await ReturnObj<EntireAccountPosition>("td/GetPositions", sr);
			return r;
		}

		
        public async static Task<DACResult> ExecCommand(DataSearch s)
        {
            DACResult r = await ReturnObj<DACResult>("options/ExecCommand", s);
            return r;
        }


        public async static Task<List<SchwabPrice>> GetOptionChain(SymbolRequest sr)
        {
            List<SchwabPrice> r = await ReturnObj<List<SchwabPrice>>("td/GetOptionChain", sr);
            return r;
        }
        public async static Task<List<SchwabSpread>> GetOrderHistory(SymbolRequest s)
        {
            List<SchwabSpread> r = await ReturnObj<List<SchwabSpread>>("td/RetrieveOrderHistorySpreads", s);
            return r;
        }

        public async static Task<string> SubmitOrder(OrderRequest o)
        {
            string r = await ReturnObj<string>("td/SubmitOrder", o);
            return r;
        }


        // Replace a working Schwab order (OptionsAnalysis API td/ModifyOrder); returns the new order id.
        // (2026-11-22: copied from the retired BBP.STDCLIENTAPI.API.)
        public async static Task<string> ModifyOrder(SuperOrderRequest o)
        {
            string r = await ReturnObj<string>("td/ModifyOrder", o);
            return r;
        }

        public async static Task<bool> CancelOrder(long nOrderID)
        {
            bool r = await ReturnObj<bool>("td/CancelOrder", nOrderID);
            return r;
        }

        public async static Task<TastyPositionData> GetTastyPositions()
        {
            TastyPositionData r = await ReturnObjFromHex<TastyPositionData>("tastytrade/GetPositions", null);
            return r;
        }

        public async static Task<TastyChain> GetTastyChain(OptionRequest or)
        {
            TastyChain r = await ReturnObjFromHex<TastyChain>("tastytrade/GetChain", or);
            return r;
        }

        public async static Task<TastyMarketData> GetMarketData(List<OptionRequest> or)
        {
            TastyMarketData r = await ReturnObjFromHex<TastyMarketData>("tastytrade/GetMarketData", or);
            return r;
        }

        public async static Task<BBPResult> SaveAnalysisSpread(AnalysisPosition a)
        {
            BBPResult r = await ReturnObj<BBPResult>("tastytrade/SaveAnalysisSpread", a);
            return r;
        }

        public async static Task<BBPResult> SaveOrderSpread(AnalysisPosition a)
        {
            BBPResult r = await ReturnObj<BBPResult>("tastytrade/SaveOrderSpread", a);
            return r;
        }


        public async static Task<List<AnalysisPosition>> RetrieveAnalysisPosition(OptionRequest a)
        {
            List<AnalysisPosition> r = await ReturnObj<List<AnalysisPosition>>("tastytrade/RetrieveAnalysisPosition", a);
            return r;
        }


    }
}
