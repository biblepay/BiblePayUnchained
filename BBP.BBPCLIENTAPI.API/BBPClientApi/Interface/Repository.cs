using BBP.ModelNew.Shared;
using BMSCommon.Model;
using Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using static BBPAPI.Interface.Core;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
	public static class Repository
	{

		public static async Task<bool> SetPresence(Presence p)
		{
			bool f = await core.ReturnObject<bool>("user/SetPresence", p);
			return f;
		}

		public static async Task<List<BBPMenu>> GetMenu()
		{
			List<BBPMenu> r = await core.ReturnObject<List<BBPMenu>>("Repository/GetMenu", null);
			return r;
		}

		public static async Task<List<VideoNew>> GetVideoNew()
		{
			List<VideoNew> r = await core.ReturnObject<List<VideoNew>>("Repository/GetVideoNew", null);
			return r;
		}
		public static Type GetTypeEx(string fullTypeName)
		{
			return Type.GetType(fullTypeName) ??
				   AppDomain.CurrentDomain.GetAssemblies()
							.Select(a => a.GetType(fullTypeName))
							.FirstOrDefault(t => t != null);
		}

		// Public keys are now derived locally (2026-11-18): the private key is no longer sent to the API for this.
		public static string GetPublicKeyFromPrivateKey(bool fTestNet, string sPrivKey)
		{
			return KeySigner.PubKeyFromPrivKey(sPrivKey, fTestNet);
		}

		public static Task<string> GetPublicKeyFromPrivateKeyAsync(bool fTestNet, string sPrivKey)
		{
			return Task.FromResult(KeySigner.PubKeyFromPrivKey(sPrivKey, fTestNet));
		}
		public static Task<string> GETPUBKEY(bool fTestNet, string sPrivKey)
		{
			return Task.FromResult(KeySigner.PubKeyFromPrivKey(sPrivKey, fTestNet));
		}

		public static async Task<double> QueryAddressBalance(bool fTestNet, string sPubKey)
		{
			SigSigner s = new SigSigner();
			s.PubKey = sPubKey;
			s.TestNet = fTestNet;
			double n1 = await core.ReturnObject<double>("Nbitcoin/QueryAddressBalance", s);
			return n1;
		}

		/*
		public static AtomicReply InitiateAtomicTrade(AtomicTrade a)
		{
			AtomicReply n1 = core.ReturnObject<AtomicReply>("AtomicTrade/InsertAtomicTrade", a).Result;
			return n1;
		}
		public static AtomicReply InitiateAtomicTradeFromAltcoinToBBP(AtomicTrade a)
		{
			AtomicReply n1 = core.ReturnObject<AtomicReply>("AtomicTrade/InsertAtomicTradeFromAltcoinToBBP", a).Result;
			return n1;
		}
		*/

		public static async Task<string> SignMessage(bool fTestNet, string sPrivKey, string sMessage)
		{
			SigSigner s = new SigSigner();
			s.PrivKey = sPrivKey;
			s.TestNet = fTestNet;
			s.Message = sMessage;
			SigSigner s2 = await core.ReturnObject<SigSigner>("Nbitcoin/SignMessage", s);
			return s2.Message;
		}

		public static async Task<BBPKeyPair> DeriveKey(bool fTestNet, string sMessage)
		{
			SigSigner s = new SigSigner();
			s.TestNet = fTestNet;
			s.Message = sMessage;
			BBPKeyPair s2 = await core.ReturnObject<BBPKeyPair>("Nbitcoin/DeriveKey", s);
			return s2;
		}

		public static async Task<bool> VerifySignature(bool fTestNet, string sAddress, string sMessage, string sSignature)
		{
			SigSigner s = new SigSigner();
			s.PubKey = sAddress;
			s.TestNet = fTestNet;
			s.Message = sMessage;
			s.Signature = sSignature;
			SigSigner s2 = await core.ReturnObject<SigSigner>("Nbitcoin/VerifySignature", s);
			return s2.Valid;
		}

		public static async Task<string> DeserializeOptionsObject(DatabaseQuery dq)
		{
			string r = await core.ReturnObject<string>("repository/DeserializeOptionsObject", dq);
			return r;
		}
		public static async Task<List<T>> GetDatabaseObjectsAsync<T>(DatabaseQuery m)
		{
			return await core.ReturnObject<List<T>>("repository/GetDatabaseObjects", m);
		}

		public static List<T> GetDatabaseObjects<T>(DatabaseQuery m)
		{
			List<T> r = core.ReturnObject<List<T>>("repository/GetDatabaseObjects", m).Result;
			return r;
		}

		public static List<T> GetDatabaseObjects<T>(string sTableName, string sOrderBy = "")
		{
			DatabaseQuery m = new DatabaseQuery();
			m.TableName = sTableName;
			m.OrderBy = sOrderBy;
			m.FullyQualifiedName = typeof(T).FullName;
			List<T> r = core.ReturnObject<List<T>>("repository/GetDatabaseObjects", m).Result;
			return r;
		}

		public static async Task<bool> ApplySchemaChange<T>(BBPSchema bs)
		{
			bs.FullyQualifiedName = typeof(T).FullName;
			bool f = await core.ReturnObject<bool>("repository/ApplySchemaChange", bs);
			return f;
		}


		public static async Task<List<T>> GetDatabaseObjectsAsync<T>(string sTableName, string sOrderBy = "")
		{
			DatabaseQuery m = new DatabaseQuery();
			m.TableName = sTableName;
			m.OrderBy = sOrderBy;
			m.FullyQualifiedName = typeof(T).FullName;
			List<T> r = await core.ReturnObject<List<T>>("repository/GetDatabaseObjects", m);
			return r;
		}

		public static async Task<List<T>> GetBusinessObject<T>(string sTableName, string sColName, string sColValue, string sOrderBy = "")
		{
			DatabaseQuery m = new DatabaseQuery();
			m.TableName = sTableName;
			m.OrderBy = sOrderBy;
			if (sColValue != String.Empty && sColName != String.Empty)
			{
				m.Where = sColName + "='" + sColValue + "'";
			}
			m.FullyQualifiedName = typeof(T).FullName;
			List<T> r = await core.ReturnObject<List<T>>("repository/GetDatabaseObjects", m);
			return r;
		}

		public static List<T> GetChainBusinessObjects<T>(User u)
		{
			DatabaseQuery m = new DatabaseQuery();
			m.FullyQualifiedName = typeof(T).FullName;
			m.User = u;
			m.TableName = m.FullyQualifiedName.Replace("BMSCommon.Model.", "");
			List<T> r = core.ReturnObject<List<T>>("repository/GetChainDatabaseObjects", m).Result;
			return r;
		}


		public static bool StoreData<T>(string sTable, Object o, string sKey)
		{
			DatabaseQuery m = new DatabaseQuery();
			m.TableName = sTable;
			m.BusinessObject = o;
			m.BusinessObjectJson = Newtonsoft.Json.JsonConvert.SerializeObject(o);
			m.Key = sKey;
			m.FullyQualifiedName = typeof(T).FullName;
			bool f = core.ReturnObject<bool>("repository/StoreData", m).Result;
			return f;
		}

		/*
		public static ChainResponse StoreChainListData<T>(User u, Object o)
		{
			DatabaseQuery m = new DatabaseQuery();
			m.BusinessObject = o;
			m.FullyQualifiedName = typeof(T).FullName;
			m.BBPPrivKey = u.BBPPriKeyMaiNet;
			m.User = u;
			m.SanctuaryPublicKey = BMSCommon.Common.GetConfigKeyValue("sanctuarypubkey");
			m.SanctuaryPrivateKey = BMSCommon.Common.GetConfigKeyValue("sanctuaryprivkey");

			ChainResponse cr = core.ReturnObject<ChainResponse>("repository/StoreChainListData", m).Result;
			return cr;
		}

		public static ChainResponse StoreChainData<T>(User u, object o)
		{
			List<T> l = new List<T>();
			l.Add((T)o);
			ChainResponse cr = StoreChainListData<T>(u, l);
			return cr;
		}
		*/


		public static async Task<HeaderPack> GetHmailHeaders(User u)
		{
			HeaderPack h = await core.ReturnObject<HeaderPack>("EMail/GetHmailHeaders", u);
			return h;
		}

		public static async Task<List<ChainObject>> GetChainObjects(string u)
		{
			List<ChainObject> l = await core.ReturnObject<List<ChainObject>>("core/GetSidechainObjects", u);
			return l;
		}

		public static async Task<List<Well>> GetWellsReport()
		{
			List<Well> l = await core.ReturnObject<List<Well>>("repository/GetWellsReport", null);
			return l;
		}

		public static async Task<bool> SaveTimeLine(Timeline t)
		{
			bool b = await core.ReturnObject<bool>("repository/SaveTimeLine", t);
			return b;
		}

		public static async Task<List<Timeline>> GetTimeLine(GetBusinessObject bo)
		{
			List<Timeline> l = await core.ReturnObject<List<Timeline>>("repository/GetTimeLine", bo);
			return l;
		}

		public static async Task<List<Pin>> GetWellsPinsReport()
		{
			List<Pin> dt = await core.ReturnObject<List<Pin>>("repository/GetWellsPinsReport", null);
			return dt;
		}

		public static async Task<List<Video3>> GetVideos(GetBusinessObject s)
		{
			List<Video3> l = await core.ReturnObject<List<Video3>>("video/GetVideos", s);
			return l;
		}

		public static async Task<List<YouTubeVideoEmbed>> GetVideosExt(GetBusinessObject s)
		{
			List<YouTubeVideoEmbed> l = await core.ReturnObject<List<YouTubeVideoEmbed>>("video/GetVideosExt", s);
			return l;
		}


		public static async Task<bool> PersistChatItem(ChatItem ci)
		{
			bool f = await core.ReturnObject<bool>("repository/PersistChatItem", ci);
			return f;
		}
		public static async Task<List<VerseMemorizer>> GetVerseMemorizers()
		{
			List<VerseMemorizer> f = await core.ReturnObject<List<VerseMemorizer>>("repository/GetVerseMemorizers", null);
			return f;
		}

		// Asks the API to email the signed in user a verification link (the API finds the user from the session header).
		public static async Task<bool> SendVerificationEmail()
		{
			bool f = await core.ReturnObject<bool>("user/SendVerificationEmail", null);
			return f;
		}

		public static async Task<bool> InsertEmailAccount(EmailAccount e)
		{
			return await core.ReturnObject<bool>("repository/InsertEmailAccount", e);
		}
		public static async Task<bool> StoreAttachment(Attachment e)
		{
			return await core.ReturnObject<bool>("repository/StoreAttachment", e);
		}
		public static async Task<List<Article>> GetArticles(string sType)
		{
			return await core.ReturnObject<List<Article>>("repository/GetArticles", sType);
		}

		public static async Task<List<EmailAccount>> GetEmailAccounts(string s)
		{
			List<EmailAccount> e = await core.ReturnObject<List<EmailAccount>>("repository/GetEmailAccounts", s);
			return e;
		}

		public static async Task<bool> SaveVideo(Video3 v)
		{
			bool f = await core.ReturnObject<bool>("video/SaveVideo", v);
			return f;
		}

		public async static Task<bool> PersistUser(User p)
		{
			bool f = await core.ReturnObject<bool>("user/PersistUser", p);
			return f;
		}
		public async static Task<DACResult> GobjectSerialize(Proposal p)
		{
			DACResult r = await core.ReturnObjectFromHex<DACResult>("Proposal/gobject_serialize", p);
			return r;
		}

		public static async Task<List<Pin>> GetPinsByUserID(string p)
		{
			List<Pin> p1 = await core.ReturnObject<List<Pin>>("pin/GetPinsByUserID", p);
			return p1;
		}

        public static async Task<User> AuthenticateUser(BearerToken b)
        {
            User u = await core.ReturnObject<User>("user/AuthenticateUser", b);
            return u;
        }

        public static async Task<User> AuthenticateUser2(BearerToken b)
        {
            User u = await core.ReturnObjectFromHex<User>("user/AuthenticateUser2", b);
            return u;
        }

        public static User GetUserBySession(BearerToken b)
		{
            User u = core.ReturnObject<User>("user/GetUserBySession", b).Result;
            return u;
        }

        public static async Task<List<User>> GetActiveUsers()
        {
			List<User> u = await core.ReturnObjectFromHex<List<User>>("user/GetActiveUsers", null);
            return u;
        }
        // Replaces GetCachedUsers (removed from the API): asks the server whether an email / nickname is already registered.
        public static async Task<RegistrationCheck> CheckRegistration(string sEmail, string sNickName)
        {
            BearerToken b = new BearerToken();
            b.EmailAddress = sEmail;
            b.NickName = sNickName;
            RegistrationCheck r = await core.ReturnObjectFromHex<RegistrationCheck>("user/CheckRegistration", b);
            return r ?? new RegistrationCheck();
        }

        // The server looks up the account and emails the temporary password; the client never sees user records.
        public static async Task<bool> RequestPasswordReset(string sEmail)
        {
            BearerToken b = new BearerToken();
            b.EmailAddress = sEmail;
            bool f = await core.ReturnObject<bool>("user/RequestPasswordReset", b);
            return f;
        }

        public class RegistrationCheck
        {
            public bool EmailTaken { get; set; }
            public bool NickTaken { get; set; }
        }


        public async static Task<DataTable> GetDataTable(GetBusinessObject gbo)
        {
            DataTable dt = await core.ReturnObjectFromXML<DataTable>("repository/GetDataTable", gbo);
            return dt;
        }

        public async static Task<List<RumbleVideo>> GetRumbleVideos(Searcher s)
        {
            List<RumbleVideo> l = await core.ReturnObjectFromHex<List<RumbleVideo>>("video/GetRumbleVideos", s);
            return l;
        }

    }
}
