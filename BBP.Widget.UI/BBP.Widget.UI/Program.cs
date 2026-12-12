using BBP.ModelNew.Shared;
using BBPModelShared;
using BMSCommon;
using BMSCommon.Model;
using System;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
	static class Program
	{
		//public static WebSession Session { get; set; } = new WebSession();

		//public static User myUser { get; set; } = null;

		/// <summary>
		/// The main entry point for the application.
		/// </summary>
		/// 
		public static string GetQS(string sArg)
		{
			string sValue = String.Empty;
			try
			{
				if (Application.QueryString != null)
				{
					if (!Application.QueryString.HasKeys())
						return String.Empty;
					sValue = Application.QueryString[sArg].ToString() ?? String.Empty;
				}
				return sValue;
			}
			catch(Exception)
			{
				return String.Empty;
			}
		}

        public static void SetSession()
		{
			AppSession.BBP = new WebSession();
			// ?sessionid= must now be a signed session token issued by the API at login (a user id no longer works).
			AppSession.BBP.SessionID = GetQS("sessionid");
			// WIDGET.UI always runs on a temple: every API request is signed with this temple's sanctuary voting key
			// (bms.conf "sancprivkey"). The API accepts it if the signer is a registered sanctuary.
			// (Replaced the fixed "apiclientkey" secret on 2026-11-19; TempleID is no longer sent.)
			AppSession.BBP.TempleID = String.Empty;
			BBPAPI.Interface.CoreGlobals.TempleSigningKey = BMSCommon.Common.GetConfigKeyValue("sancprivkey");

			BBPAPI.Interface.CoreGlobals.Init(AppSession.BBP);
			// Every user runs in this one process: make each API call use the CURRENT user's session,
			// not whichever visitor called Init() last.
			BBPAPI.Interface.CoreGlobals.SessionProvider = () => AppSession.BBP;
			BBPAPI.Interface.CoreGlobals.OnUnauthorized = OnSessionExpired;

			if (AppSession.BBP.SessionID == String.Empty)
			{
				if (System.Diagnostics.Debugger.IsAttached)
				{
					// USER IS DEBUGGING LOCALLY
					BearerToken b = new BearerToken();
					b.EmailAddress = BBPAPI.Utilities.Comm.GetConfigKeyValue("adminuser");
					// Password V2: P = SHA256("BBPV2" + password). Until the admin account has reset to a V2 password,
					// this returns null and the debugger session simply starts at the login page.
					b.PasswordHash = Internal.PasswordHashing.ClientHash(BBPAPI.Utilities.Comm.GetConfigKeyValue("adminpassword"));
					User u = BBPAPI.Interface.Repository.AuthenticateUser(b).Result;
					if (u != null && u.LoggedIn)
					{
						AppSession.BBP.SessionID = u.Permissions.SessionID;
						AppSession.User = u;
					}
				}
				else
				{
					bool fTestPoint = false;

					//MessageBox.Show("You must log in first.");
				}
			}
			else
			{

				// USER IS COMING IN FROM AN IFRAME WIDGET
                BearerToken b = new BearerToken();
				b.SessionID = AppSession.BBP.SessionID;
				User u = BBPAPI.Interface.Repository.GetUserBySession(b);
				if (u == null || u.LoggedIn == false)
				{
					// Invalid or expired token: start at the login page.
					AppSession.BBP.SessionID = String.Empty;
				}
				else
				{
					AppSession.User = u;
				}
            }

        }

		// The API rejected our session token (expired after 12 hours, or invalid): go back to the login page.
		private static void OnSessionExpired()
		{
			try
			{
				if (Application.Session == null || AppSession.BBP == null) return;
				if (String.IsNullOrEmpty(AppSession.BBP.SessionID)) return;
				SignOut();
			}
			catch (Exception ex)
			{
				BMSCommon.Common.Log("OnSessionExpired: " + ex.Message);
			}
		}

		// ---- MetaMask callbacks (2026-11-22) ----
		// Public static [WebMethod]s in Program are exposed to JavaScript as App.<Method> (see docs.wisej.com, WebMethod).
		// They used to be instance methods on MainMenu, called as App.MainMenu.<Method>; after a log out + log in that
		// browser-side handle still pointed at the first, disposed MainMenu ("is not a function"). Static methods have no
		// page instance to go stale, and Application.Session is still the calling user's session.

		// After MetaMask signs the login message: remember the address + signature, turn this user's Connect buttons green.
		[Wisej.Core.WebMethod]
		public static void ERC20Authenticate(dynamic oInfo)
		{
			AppSession.BBP.ERC20Address = Convert.ToString(oInfo.Address) ?? String.Empty;
			AppSession.BBP.ERC20Signature = Convert.ToString(oInfo.Sig) ?? String.Empty;
			// Never log the signature: it derives the user's legacy keys.
			foreach (Control c in OpenControls<UserControlConnectToMetaMask>())
			{
				((UserControlConnectToMetaMask)c).Refresh2();
			}
		}

		// After the BEP-20 deposit is mined and the claim is signed: the API verifies the deposit on-chain and pays native
		// BBP; it may ask us to wait for confirmations, so retry briefly. (2026-11-21)
		[Wisej.Core.WebMethod]
		public static void BridgeClaimBEP20(dynamic txid, dynamic nativeAddress, dynamic signature)
		{
			string sTxid = Convert.ToString(txid) ?? String.Empty;
			OrderResult or = new OrderResult();
			try
			{
				Order o = new Order();
				o.Session = AppSession.BBP;
				o.TXID = sTxid;
				o.ToAddress = Convert.ToString(nativeAddress) ?? String.Empty;
				o.ERC20Signature = Convert.ToString(signature) ?? String.Empty;   // the claim signature (not the login one)
				for (int i = 0; i < 10; i++)
				{
					or = BBPAPI.Interface.Core.ClaimBEP20BridgeDeposit(o).GetAwaiter().GetResult();
					bool fWait = !String.IsNullOrEmpty(or.Error)
						&& (or.Error.StartsWith("Waiting for confirmations") || or.Error.StartsWith("Deposit not found yet"));
					if (!fWait) break;
					System.Threading.Thread.Sleep(3000);
				}
			}
			catch (Exception ex)
			{
				or.Error = ex.Message;
			}
			if (String.IsNullOrEmpty(or.Error) && !String.IsNullOrEmpty(or.TXID2))
			{
				MessageBox.Show("Bridged " + or.Balance + " BBP to your native wallet. Deposit TX: " + sTxid + "  Native TX: " + or.TXID2, "Bridge");
			}
			else
			{
				MessageBox.Show("Failed.  [" + Internal.HtmlSafe.Enc(or.Error ?? String.Empty) + "]  Your deposit TX is " + sTxid + " - keep it for support.", "Bridge");
			}
		}

		// After an NFT buy / edit succeeds on-chain: the API copies the NFT's on-chain state into the NFT table, then this
		// user's open NFT lists refresh. (Was MyGlobals.activeNFTList, a static shared by every user of the server.)
		[Wisej.Core.WebMethod]
		public static void NFTChainUpdated(dynamic tokenId)
		{
			try
			{
				string sTokenID = Convert.ToString(tokenId) ?? String.Empty;
				BBPAPI.Interface.NFTLogic.SyncNFT(sTokenID).GetAwaiter().GetResult();
				foreach (Control c in OpenControls<NFTList>())
				{
					((NFTList)c).Init("REFRESH").GetAwaiter().GetResult();
				}
			}
			catch (Exception ex)
			{
				BMSCommon.Common.Log("NFTChainUpdated::" + ex.Message);
			}
		}

		[Wisej.Core.WebMethod]
		public static void Contract1BalanceCallback(string sBalance)
		{
			// Nothing to do: the page reports the balance here, and we don't keep users' balances in the server log.
		}

		// Every control of type T inside the CURRENT user's open windows (Application.OpenForms is per session).
		private static System.Collections.Generic.List<Control> OpenControls<T>() where T : Control
		{
			System.Collections.Generic.List<Control> l = new System.Collections.Generic.List<Control>();
			void Walk(Control c)
			{
				if (c is T) { l.Add(c); return; }
				foreach (Control child in c.Controls) Walk(child);
			}
			foreach (Form f in Application.OpenForms) Walk(f);
			return l;
		}

		// Full sign-out (2026-11-22), used by Log Out and by session expiry. Before this, Log Out only cleared the
		// session id, so the next person to log in on the same browser kept the previous user's open windows and
		// MetaMask address + signature (which also derives that user's legacy wallet keys).
		public static void SignOut()
		{
			// Close every open window (copy first: closing changes the collection).
			System.Collections.Generic.List<Form> lOpen = new System.Collections.Generic.List<Form>();
			foreach (Form f in Application.OpenForms) lOpen.Add(f);
			foreach (Form f in lOpen)
			{
				try { f.Close(); f.Dispose(); } catch (Exception) { /* already closing */ }
			}
			// A brand-new API session: no session token, no MetaMask address or signature. The API client reads
			// AppSession.BBP on every call (CoreGlobals.SessionProvider), so replacing it is enough.
			AppSession.BBP = new WebSession();
			AppSession.BBP.TempleID = String.Empty;
			AppSession.User = null;
			Application.MainPage = new BBP.WIDGET.UI.UserLogin();
		}
        static void Main()
		{

            // https://unchained.biblepay.org/?module=wells

            string module = GetQS("module");

            BMSCommon.Common.Log("module=" + module);
            // Set up the API session first (the public wells page also calls the API and needs the client secret).
            SetSession();

            if (module.ToLower() == "wells")
            {
                Application.MainPage = new BBP.WIDGET.UI.ExternalMainMenu();
                WellsList wl = new WellsList();
                wl.Show();
				return;
            }
            
            

			if (AppSession.BBP.SessionID == String.Empty)
			{
				Application.MainPage = new BBP.WIDGET.UI.UserLogin();
			}
            else
			{
				Application.MainPage = new BBP.WIDGET.UI.MainMenu();
			}

        }

        //
        // You can use the entry method below
        // to receive the parameters from the URL in the args collection.
        //
        //static void Main(NameValueCollection args)
        //{
        //}
    }
}