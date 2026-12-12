using bbp.core.api.Controllers;
using BBP.CORE.API.Utilities;
using BiblePay.BMS;
using BMSCommon.Model;
using Npgsql;
using System.Data;
using System.Data.SqlClient;
using static BMSCommon.Common;
using static BMSCommon.Model.BitcoinSyncModel;


namespace BBPAPI
{
    public static partial class DB
    {

        public static class BaseProcs
        {
            public static string GetConfigKeyValue(string sKeyName)
            {
                string sql = "Select keyvalue from bbp.dbo.configkey where keyname='" + sKeyName + "';";
                string sOut = SQLDatabase0.GetScalarString(sql, "keyvalue");
                return sOut;
            }

            public static bool SetStockReport(string sTicker, string sHTML)
            {
                string sql = "Update dboptions.dbo.symbol2025 set HTML=@html where symbol=@ticker";
                SqlCommand s = new SqlCommand(sql);
                s.Parameters.AddWithValue("@html", sHTML);
                s.Parameters.AddWithValue("@ticker", sTicker);
                SQLDatabase0.ExecuteNonQueryThrowError(s, "");
                return true;
            }


        }

        public static class EthereumProcs
        {
            public static string GetContractConfig(string sChain, string sContractName)
            {
                List<ChainLink> lcl = QuorumUtils.GetBBPDatabaseObjects<ChainLink>();
                lcl = lcl.Where(a => a.chain == sChain && a.symbol.ToUpper() == sContractName.ToUpper()).ToList();
                string sContract = lcl[0].contract;
                return sContract;
            }
            public static string GetContractABI(string sContractName)
            {

                try
                {
                    string sFullPath = Path.Combine(StartupConfig.WebRootPath, sContractName + ".json");
                    BMSCommon.Common.Log("web root Path " + sFullPath);
                    string sData = System.IO.File.ReadAllText(sFullPath);
                    return sData;
                }catch(Exception ex)
                {
                    BMSCommon.Common.Log(ex.Message);
                    return "";
                }
            }
        }

        public static class OperationProcs
        {
            public async static Task<bool> SaveTimeline(Timeline t)
			{
				t.Time = UnixTimestamp();
				t.Version = 1;
				t.id = Guid.NewGuid().ToString();
				return await QuorumUtils.InsertObject<Timeline>(t);
			}

			public static List<Timeline> GetTimeline(bool fTestNet, string sParentID)
			{
                List<Timeline> t = QuorumUtils.GetBBPDatabaseObjects<Timeline>();
                t = t.Where(a => a.ParentID == sParentID).ToList();
                t = t.OrderByDescending(s => Convert.ToDateTime(s.Added)).ToList();
                return t;
			}

			public static async Task<bool> SaveVideo(Video3 n)
			{
                n.Added = DateTime.Now;
                List<Video3> lVideo = new List<Video3>();
                lVideo.Add(n);
                List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<Video3>(lVideo);
                await CoreController.InsertChainObjectsInternal(co01);
                return true;
            }

            public static List<Video3> GetVideos(bool fTestNet, string id)
			{
				List<Video3> l = QuorumUtils.GetDatabaseObjects<Video3>("video3");
				if (id != String.Empty)
				{
					l = l.Where(s => s.id == id).ToList();
				}
				return l;
			}

            public static List<YouTubeVideoEmbed> GetVideosExt(bool fTestNet, string id)
            {
                List<YouTubeVideoEmbed> l = QuorumUtils.GetDatabaseObjects<YouTubeVideoEmbed>("YouTubeVideoEmbed");
                if (id != String.Empty)
                {
                    l = l.Where(s => s.id == id).ToList();
                }
                return l;
            }

            public static List<VerseMemorizer> GetVerseMemorizers()
            {
                return QuorumUtils.GetBBPDatabaseObjects<VerseMemorizer>();
            }

			public static List<BBPMenu> GetMenu()
			{
                return QuorumUtils.GetBBPDatabaseObjects<BBPMenu>();
			}

			public static async Task<bool> StoreAttachment(BMSCommon.Model.Attachment a)
            {
                List<Attachment> l = new List<Attachment>();
                l.Add(a);
                List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<Attachment>(l);
                await CoreController.InsertChainObjectsInternal(co01);
                return true;
            }




            public static List<ChatNotification> GetNotifications(bool fTestNet, string sUserID)
            {
                List<ChatNotification> lcn = QuorumUtils.GetBBPDatabaseObjects<ChatNotification>();
                lcn = lcn.Where(a => a.UID == sUserID).ToList();
                return lcn;
            }
            public static List<Article> GetArticles(string type)
            {
                List<Article> l = QuorumUtils.GetBBPDatabaseObjects<Article>();
                return l;
            }

            
            /*
            public static bool ProvisionNewEmailUser( string sEmailAddress, string sNewPassword, string sFirstName, string sLastName)
            {
                string sql = "Insert into hm_accounts(accountdomainid, accountadminlevel, accountaddress, accountpassword, accountactive, accountisAd, accountAdDomain, accountAdUsername, "
                       + "AccountMaxSize, accountvacationMessageon, accountvacationmessage, accountvacationsubject, accountPwEncryption, accountForwardEnabled, AccountForwardAddress,"
                       + "AccountForwardKeeporiginal, AccountEnableSignature, AccountSignaturePlainText, AccountSignatureHtml, AccountLastLogonTime, AccountVacationExpires, AccountVacationExpireDate,"
                       + "AccountPersonFirstName, Accountpersonlastname) Values (2, 0, "
                       + "@NewEmailAddress, lower(CONVERT(VARCHAR(32),HashBytes('MD5', '" + sNewPassword + "'),2)),"
                       + "1, 0, '', '', 0, 0, '', '', 2, 0, '', 0, 0, '', '', getdate(), 0, getdate(), @FirstName, @LastName);";

                SqlCommand s = new SqlCommand(sql);
                s.Parameters.AddWithValue("@NewEmailAddress", sEmailAddress);
                s.Parameters.AddWithValue("@NewPassword", sNewPassword);
                s.Parameters.AddWithValue("@FirstName", sFirstName);
                s.Parameters.AddWithValue("@LastName", sLastName);
                //SQLDatabaseBBPAPI.ExecuteNonQuery(s, "seven");
                return true;
            }
            */



			public static async Task<bool> UpdateUserEmailAddressVerified(string sUserID)
            {
                List<User> users = QuorumUtils.GetBBPDatabaseObjects<User>();
                users = users.Where(a => a.id == sUserID).ToList();
                if (users.Count > 0)
                {
                    users[0].EmailAddressVerified = 1;
                    List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<User>(users);
                    await CoreController.InsertChainObjectsInternal(co01);
                }
                return true;
            }

            public static async Task<bool> PersistUser(User u)
            {
                /*
                User? uDummy = GetUserByEmail(u.Email2);
                if (u.Email2.Length > 0 && uDummy != null && u.PasswordHash == String.Empty)
                {
                    u.PasswordHash = 
                }
                */

                u.ERC20Address = u.BBPAddress;
                u.Updated = DateTime.Now;
                // (2026-11-22) The TOTP secret was stored in plain text in the public user record, so any temple could
                // generate any user's 2FA codes. Never store it again; 2FA will come back with an encrypted design.
                u.MFA = String.Empty;
                bool fSaved = await QuorumUtils.InsertObject<User>(u);
                return fSaved;
            }

            // One-time cleanup (2026-11-22): rewrite every user record that still carries a TOTP secret with the secret
            // blanked. Older versions stay in the sidechain history, so these secrets must never be trusted again
            // (users re-enroll when 2FA returns). Latched in NVRAM; only latches after it has actually seen the user list.
            private const string MFAClearedLatchKey = "MFASecretsCleared";
            public static async Task ClearStoredMFASecrets()
            {
                try
                {
                    if (NVRAM.GetNVRamValue(MFAClearedLatchKey) == "1") return;
                    List<User> lAll = QuorumUtils.GetBBPDatabaseObjects<User>();
                    if (lAll.Count == 0) return;   // views not loaded yet: try again next loop
                    int nCleared = 0;
                    int nFailed = 0;
                    foreach (User u in lAll.Where(a => !String.IsNullOrEmpty(a.MFA)))
                    {
                        if (await PersistUser(u)) nCleared++; else nFailed++;
                    }
                    BMSCommon.Common.Log("ClearStoredMFASecrets::cleared=" + nCleared + " failed=" + nFailed + " users=" + lAll.Count);
                    if (nFailed == 0) NVRAM.SetNVRamValue(MFAClearedLatchKey, "1");
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("ClearStoredMFASecrets::" + ex.Message);
                }
            }

            private static User? GetUserByEmail(string sEmail)
            {
                List<User> l = QuorumUtils.GetBBPDatabaseObjects<User>();
                User? u = l.Where(a => (a.Email2.ToLower() == sEmail.ToLower())).FirstOrDefault();
                return u;
            }

            public static List<ExtensionObject> RetrieveExtensions()
            {
                List<ExtensionObject> l = QuorumUtils.GetBBPDatabaseObjects<ExtensionObject>();
                return l;
            }
            public static double GetUserCountByEmail(string sEmail)
            {
                List<User> u0 = QuorumUtils.GetBBPDatabaseObjects<User>();
                u0 = u0.Where(a => a.Email2 == sEmail).ToList();
                return u0.Count;
            }

            public static List<Well> GetWellsReport()
            {
                List<Well> l = QuorumUtils.GetDatabaseObjects<Well>("Well");
                return l;
            }

            public static List<Pin> GetWellsPinsReport()
            {
                List<Pin> pins = QuorumUtils.GetDatabaseObjects<Pin>("Pin");
                pins = pins.Where(a => a.URL.Contains("well")).ToList();
                return pins;
            }
        }
    }
}
