using BBP.ModelNew.Shared;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static BBPAPI.Interface.CoreGlobals;
using static BMSCommon.Encryption;

namespace BBPAPI.Interface
{

	public static class CoreGlobals
	{
		public static Core core { get; set; }
		public static void Init(WebSession ws)
		{
			core = new Core(ws);
		}

		// Multi-user hosts (BBP.WIDGET.UI runs every user in one process) must set this so each API call
		// uses the CURRENT user's session. Without it, the last session passed to Init() is used for everyone.
		public static Func<WebSession> SessionProvider { get; set; }

		// Called when the API answers 401 (session expired / invalid). The host can send the user to the login page.
		public static Action OnUnauthorized { get; set; }

		// Desktop tools without a WIDGET.UI session (e.g. BBPDrive) set this to their BBP private key: every API
		// request is then signed with it locally (x-bbp-* headers). The key itself is not sent by the signing.
		// Never set this in a multi-user host such as WIDGET.UI.
		public static string SigningKey { get; set; } = String.Empty;

		// WIDGET.UI (which always runs on a temple) sets this to its bms.conf "sancprivkey": every API request is
		// then signed as coming from this temple (x-temple-* headers). Replaces the old fixed "apiclientkey".
		// The same key serves every user of the host, so a process-wide value is correct here.
		public static string TempleSigningKey { get; set; } = String.Empty;

		internal static void AddSigning(HeaderPack h, string sURL, string sBodyHeader)
		{
			string sPath = KeySigner.PathOf(sURL);
			if (!String.IsNullOrEmpty(TempleSigningKey))
			{
				KeySigner.AddTempleSignatureHeaders(h, TempleSigningKey, sPath, sBodyHeader);
			}
			if (!String.IsNullOrEmpty(SigningKey))
			{
				KeySigner.AddSignatureHeaders(h, SigningKey, sPath, sBodyHeader);
			}
		}
	}

	public class Core
	{
		public Core(WebSession ws)
		{
			_fallbackSession = ws;
		}

		private readonly WebSession _fallbackSession;

		private WebSession UserWebSession
		{
			get
			{
				WebSession ws = null;
				try
				{
					ws = CoreGlobals.SessionProvider?.Invoke();
				}
				catch (Exception)
				{
					ws = null;
				}
				return ws ?? _fallbackSession;
			}
		}
		public static bool fDebugging = System.Diagnostics.Debugger.IsAttached;
		public static string GetBaseURL()
		{
			string BaseURL = String.Empty;
			//fDebugging = true;

			if (fDebugging)
			{
				BaseURL = "http://127.0.0.1:9000/api/";
			}
			else
			{
				BaseURL = "https://api.biblepay.org/api/";
			}
			return BaseURL;
		}
		private static string MakeURL(string sSuffix)
		{
			string sFullURL = GetBaseURL() + sSuffix;
			return sFullURL;
		}

		public async static Task<UnchainedReply> UploadFileToSanc(string sCDN, string sAPIKey, string sFilePath, string sURL)
		{
			UnchainedReply ur = new UnchainedReply();
			try
			{
				string sEP = sCDN + "pin/bbpingress";
				if (String.IsNullOrEmpty(sAPIKey))
				{
					sAPIKey = "123";
				}
				HttpContent bytesContent = new ByteArrayContent(System.IO.File.ReadAllBytes(sFilePath));
				using (var httpClient = new System.Net.Http.HttpClient())
				{
					using (var request = new HttpRequestMessage(new HttpMethod("POST"), sEP))
					{
						httpClient.Timeout = new System.TimeSpan(0, 60, 00);
						httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
						httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Key", sAPIKey);
						// put the usual headers here.
						httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-temple-id", core.UserWebSession.TempleID);
						httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-user-id", core.UserWebSession.SessionID);
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("x-erc20-address", core.UserWebSession.ERC20Address);


                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("url", sURL);
						// Sign with the same key the file is uploaded under, so the API can check the uploader owns it.
						HeaderPack hSig = new HeaderPack();
						KeySigner.AddSignatureHeaders(hSig, sAPIKey, KeySigner.PathOf(sEP), String.Empty);
						// And as the temple, when running inside WIDGET.UI (its uploads use a session, not the key path).
						if (!String.IsNullOrEmpty(CoreGlobals.TempleSigningKey))
						{
							KeySigner.AddTempleSignatureHeaders(hSig, CoreGlobals.TempleSigningKey, KeySigner.PathOf(sEP), String.Empty);
						}
						for (int i = 0; i < hSig.listKeys.Count; i++)
						{
							httpClient.DefaultRequestHeaders.TryAddWithoutValidation(hSig.listKeys[i], hSig.listValues[i]);
						}
						var multipartContent = new MultipartFormDataContent("Upload----" + DateTime.Now.ToString(System.Globalization.CultureInfo.InvariantCulture));
						multipartContent.Add(bytesContent, "file", System.IO.Path.GetFileName(sFilePath));
						request.Content = multipartContent;
						// the following line is not good, but OK for debugging:
						var oInitialResponse = await httpClient.PostAsync(sEP, multipartContent);
						string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();
						string sOut = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(sJsonResponse);
						ur = Newtonsoft.Json.JsonConvert.DeserializeObject<UnchainedReply>(sOut);
						return ur;
					}
				}
			}
			catch (Exception ex)
			{
				ur.Error = ex.Message;
				return ur;
			}
		}

		private static string RemoveNonAscii(string s)
		{
			s = Regex.Replace(s, @"[^\u0000-\u007F]+", string.Empty);
			return s;
		}

		internal async Task<T> ReturnObject<T>(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			if (sEndPoint.Contains("video"))
			{
				sBody = RemoveNonAscii(sBody);
			}
			HeaderPack h = new HeaderPack();
			h.listKeys.Add("body");
			h.listValues.Add(sBody);
			h.listKeys.Add("x-temple-id");
			h.listValues.Add(UserWebSession.TempleID);
            h.listKeys.Add("x-user-id");
            h.listValues.Add(UserWebSession.SessionID);
            h.listKeys.Add("x-erc20-address");
			h.listValues.Add(UserWebSession.ERC20Address);
			CoreGlobals.AddSigning(h, EP, sBody);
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

        internal async Task<T> ReturnObjectFromHex<T>(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			if (sEndPoint.Contains("video"))
			{
				sBody = RemoveNonAscii(sBody);
			}
			HeaderPack h = new HeaderPack();
			h.listKeys.Add("body");
			h.listValues.Add(sBody);

            h.listKeys.Add("x-temple-id");
            h.listValues.Add(UserWebSession.TempleID);
            h.listKeys.Add("x-user-id");
            h.listValues.Add(UserWebSession.SessionID);
            h.listKeys.Add("x-erc20-address");
            h.listValues.Add(UserWebSession.ERC20Address);

			// (Session token and client secret are deliberately not logged.)
			CoreGlobals.AddSigning(h, EP, sBody);

            string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			// remove the first and last "
			if (sResp2.Length > 2)
			{
				sResp2 = sResp2.Substring(1, sResp2.Length - 1);
			}

			string sOrigString = FromHexStringToUTF8(sResp2);
			object oOut = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(sOrigString);
			return (T)oOut;
		}

		internal async Task<T> ReturnObjectFromXML<T>(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			HeaderPack h = new HeaderPack();
			h.listKeys.Add("body");
			h.listValues.Add(sBody);
			string sResp2 = await HTTPUtilities.PostToWebAPIEndpointXML(EP, "", h, "POST");
			var sr = new System.IO.StringReader(sResp2);
			var xs = new System.Xml.Serialization.XmlSerializer(typeof(T));
			dynamic o = xs.Deserialize(sr);
			return (T)o;
		}


		internal async Task<T> ReturnObject<T>(string sEndPoint, string sHeaderName, string sHeaderValue)
		{
			string EP = MakeURL(sEndPoint);
			//string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			HeaderPack h = new HeaderPack();
			h.listKeys.Add(sHeaderName);
			h.listValues.Add(sHeaderValue);
			string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			object oOut = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(sResp2);
			return (T)oOut;
		}



		internal async Task<T> ReturnObjectUsingBodyPost<T>(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			HeaderPack h = new HeaderPack();
			string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, sBody, h, "POST");
			object oOut = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(sResp2);
			return (T)oOut;
		}

		internal async Task<string> ReturnObjectAsString(string sEndPoint, object m)
		{
			string EP = MakeURL(sEndPoint);
			string sBody = Newtonsoft.Json.JsonConvert.SerializeObject(m);
			HeaderPack h = new HeaderPack();
			h.listKeys.Add("body");
			h.listValues.Add(sBody);
			string sResp2 = await HTTPUtilities.PostToWebAPIEndpoint(EP, "", h, "POST");
			return sResp2;
		}

		public static async Task<DACResult> SendEmail(BBPOutboundEmail m)
		{
			DACResult r = await core.ReturnObject<DACResult>("core/SendEmail", m);
			return r;
		}

		/*
		public static async Task<DACResult> RegisterPortfolioBuilder(PortfolioBuilderUser2 pbu)
		{
			DACResult r = await core.ReturnObject<DACResult>("AtomicTrading/RegisterPortfolioBuilder", pbu);
			return r;
		}

		public static async Task<List<PortfolioBuilderUser2>> GetPortfolioBuilderUsers()
		{
			PortfolioBuilderUser2 pbu = new PortfolioBuilderUser2();
			List<PortfolioBuilderUser2> l = await core.ReturnObject<List<PortfolioBuilderUser2>>("AtomicTrading/GetPortfolioBuilder", pbu);
			return l;
		}
		*/


        public static async Task<List<Notification>> GetNotifications(Searcher s)
        {
            List<Notification> l = await core.ReturnObjectFromHex<List<Notification>>("notification/GetNotifications", s);
            return l;
        }

        public static async Task<bool> AddNotification(Notification n)
        {
			await core.ReturnObjectFromHex<bool>("notification/AddNotification", n);
			return true;
        }

        public static async Task<PortfolioBuilderAssessmentReport> GetPortfolioBuilderAssessmentReport(PortfolioBuilderUser2 pbu)
		{
			PortfolioBuilderAssessmentReport a = await core.ReturnObject<PortfolioBuilderAssessmentReport>("AtomicTrading/GetPortfolioBuilderAssessmentReport", pbu);
			return a;
		}

		public static async Task<string> SendAltcoinMoney(SigSigner s)
		{
			string r = await core.ReturnObject<string>("core/SendAltcoinMoney", s);
			return r;
		}

		public static async Task<BBPKeyPair> GetAltcoinKeyPair(SigSigner s)
		{
			BBPKeyPair r = await core.ReturnObject<BBPKeyPair>("core/GetAltcoinKeyPair", s);
			return r;
		}
		// GetAltcoinBalance removed 2026-11-22 with api/core/GetAltcoinBalance (it sent a private key to the server).

		public static double GetPriceQuote(string sTicker)
		{
			double n = core.ReturnObject<double>("core/GetPriceQuote", sTicker).Result;
			return n;
		}

		public static async Task<OrderBook> GetOrderBook(Order o)
		{
			OrderBook ob = await core.ReturnObjectFromHex<OrderBook>("exchange/GetOrderBook", o);
			return ob;
		}

		// Retired 2026-11-22 (custody removal, API endpoints deleted): PlaceExchangeTrade, CancelTrade, SendBEP20Asset, MintCoins,
		// SendNativeAssetOverBridge, SendBBP20AssetOverBridge, PayStaker; NFTLogic.EditNFT and BuyItNow. MetaMask signs these now.
		public static async Task<OrderResult> GetERC20BalanceBSC(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/GetERC20BalanceBSC", o);
			return o9;
		}

		public static async Task<OrderResult> GetPriceQuote(BBP.ModelNew.Shared.PriceQuote p)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/GetPriceQuote", p);
			return o9;
		}

		public static async Task<OrderResult> QueryNativeBBPBalance(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/QueryNativeBBPBalance", o);
			return o9;
		}

		// Non-custodial bridge BEP-20 -> native (2026-11-21): claim native BBP for a BBP deposit the user already sent to
		// the foundation from MetaMask. o.TXID = deposit txid, o.ToAddress = native address, o.ERC20Signature = claim signature.
		public static async Task<OrderResult> ClaimBEP20BridgeDeposit(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/ClaimBEP20BridgeDeposit", o);
			return o9;
		}

		// Moves everything in the old server-derived BSC wallet to the session's MetaMask address (2026-11-22).
		public static async Task<OrderResult> MoveDerivedFundsToMetaMask(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/MoveDerivedFundsToMetaMask", o);
			return o9;
		}

		// Bridge native -> BEP-20 (2026-11-22): the caller's own deposit address (Address) and a check of it right now
		// (TXID: one line per deposit seen, newline separated).
		public static async Task<OrderResult> GetBridgeDepositStatus(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/GetBridgeDepositStatus", o);
			return o9;
		}

		// Per-account native wallet (2026-11-22): move the old signature-derived wallet's coins into it (TXID or Error).
		public static async Task<OrderResult> MoveLegacyNativeFunds(Order o)
		{
			OrderResult o9 = await core.ReturnObjectFromHex<OrderResult>("exchange/MoveLegacyNativeFunds", o);
			return o9;
		}

		// Recent wallet sends and bridge transfers, newest first (same shape as the API's NativeWallet.ActivityRow).
		public class WalletActivityRow
		{
			public DateTime Date { get; set; }
			public string Type { get; set; } = String.Empty;
			public double Amount { get; set; }
			public string Status { get; set; } = String.Empty;
			public string TXID { get; set; } = String.Empty;
		}

		public static async Task<List<WalletActivityRow>> GetWalletActivity(Order o)
		{
			List<WalletActivityRow> l = await core.ReturnObjectFromHex<List<WalletActivityRow>>("exchange/GetWalletActivity", o);
			return l ?? new List<WalletActivityRow>();
		}

		public static async Task<BibleVerse> GetRandomVerse(Order o)
		{
			BibleVerse bv = await core.ReturnObjectFromHex<BibleVerse>("exchange/GetRandomVerse", o);
			return bv;
        }
        public static async Task<Staker> GetStaker(Order o)
        {
            Staker s = await core.ReturnObjectFromHex<Staker>("exchange/GetStaker", o);
			return s;
        }

        // GetKeyPair2 removed (2026-11-21) along with the API endpoint that returned derived private keys.



    }
}
