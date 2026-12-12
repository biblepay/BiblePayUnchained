using bbp.core.api.Controllers;
using BBP.CORE.API.Database;
using BBP.CORE.API.Service;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using BMSShared;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;
using System.Security.Cryptography.Xml;
using System.Text;
using static BMSCommon.Common;
using static BMSCommon.Model.BitcoinSyncModel;

namespace BBP.CORE.API.Utilities
{
    public class QuorumNode
    {
        public string URL { get; set; }
        public bool Master { get; set; }
        public QuorumNode()
        {
            Master = false;
            URL = String.Empty;
        }
    }

    public static class QuorumSyncer
    {

        
        public static bool InitializeGenesisBlock()
        {
            /* Genesis Block Operations */
            
            RefreshSanctuaryList();
            return true;
        }

        public static List<MasternodeListItem> mgSanctuaries = new List<MasternodeListItem>();

        private static bool RefreshSanctuaryList()
        {
            bool fLatch = NVRAM.IsGreaterThanElapsedTime("RefreshSanctuaryList", 60 * 60 * 1);
            if (fLatch || mgSanctuaries == null || mgSanctuaries.Count == 0)
            {
                mgSanctuaries = WebRPC.GetMasternodeList(false);
                BMSCommon.Common.Log("Sanctuaries count= " + mgSanctuaries.Count.ToString());
            }
            return true;
        }

        public static List<MasternodeListItem> GetSancList()
        {
            if (mgSanctuaries.Count == 0)
            {
                mgSanctuaries = WebRPC.GetMasternodeList(false);
            }
            return mgSanctuaries;
        }


        public static async void Looper()
        {
            // Initialize the Block List and the Block View List
            
            BlockList bl = new BlockList();

            Sidechain.CreateView(bl);

            InitializeGenesisBlock();

            // Initialize the Stake table.
            Stake s00 =new Stake();
            Sidechain.CreateView(s00);

            
            System.Threading.Thread.Sleep(5000);
            while (true)
            {
                // Check for new blocks
                try
                {
                    int iNewBlocks = await SidechainBlockSync();
                    QuorumUtils.ProcessIntoViews();
                    RefreshSanctuaryList();
                    await PortfolioBuilder.ProcessStakerPriceAndAPR();
                    await BBPAPI.BridgeDeposits.ProcessAll();   // native -> BEP-20 bridge deposits (every 30 s)
                    await DB.OperationProcs.ClearStoredMFASecrets();   // one-time: blank plain-text TOTP secrets (latched)
                    await BBPAPI.StorjIO.DeleteStoredOwnerKeys();     // one-time: delete stored BBPDrive private keys (latched)
                    await PortfolioBuilder.ProcessPortfolioBuilder();
                    await PortfolioBuilder.ProcessForumNotifications();
                    await PortfolioBuilder.ProcessDailyRumbleScrape();
                    await PortfolioBuilder.ProcessDailyStockReport();
                    // Fridays after the close: Symbol2025 option quotes into dboptions (latched; runs in the background).
                    BBP.CORE.API.Brokerage.TastyTrade.WeeklyOptionsService.RunIfDue();

                    // Process another unprocessed video
                    await VideoUtils.ProcessUnprocessedVideo();
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("QuorumSyncer::" + ex.Message);
                }
                System.Threading.Thread.Sleep(15000);
            }
        }

        public static async Task<int> SidechainBlockSync()
        {
            int iBlocksProcessed = 0;
            // consolidate blocks.  Save as hash.txt.  Save hash on chain.
            // Read hashes from chain (POW consensus).  Read blocks from storj as SANC_PUB_KEY/HASH.htm.
            // Write macaroon only writes to SANC_PUB_KEY/nnn.htm.

            int nCurHeight = QuorumUtils.GetSideChainHeight();


            SidechainBlock sb = QuorumUtils.GetSideChainBlock(nCurHeight);
            if (sb.Height == 0)
            {
                // special case for Genesis block.
                sb.Height = -1;
                sb.Time = -1;
                //return 0;
            }
            // pull it from external to ensure its still empty
            SidechainBlock sbExternal = await QuorumUtils.GetBlockDataExternally(sb.GetHash());
            if (sbExternal == null)
            {
                return 0;   // our best block isn't in Storj (yet): nothing to follow
            }
            if (sb.Time==-1 && sbExternal.Height==1)
            {
                QuorumUtils.UpsertSidechainBlock(sbExternal);
            }

            if (sbExternal.NextBlockHash == String.Empty)
            {
                return 0;
            }
            //int iBestBlock = QuorumUtils.GetBestBlock();
            for (int i = 0; i < 100; i++)
            {
                if (String.IsNullOrEmpty(sbExternal.NextBlockHash))
                {
                    break;
                }
                SidechainBlock sbNew = await QuorumUtils.GetBlockDataExternally(sbExternal.NextBlockHash);
                if (sbNew == null)
                {
                    Log("Sidechain sync: block " + sbExternal.NextBlockHash + " is not in Storj; will retry.");
                    break;
                }
                if (sbNew.Transactions.Count > 0)
                {
                    QuorumUtils.UpsertSidechainBlock(sbNew); 
                    Log("GOT BLOCK " + sbNew.Height.ToString());
                    iBlocksProcessed++;
                    sbExternal.NextBlockHash = sbNew.NextBlockHash;
                }
                else
                {
                    break;   // (it used to re-fetch the same empty block up to 100 times)
                }
             }
            return iBlocksProcessed;
        }
    }


    public static class QuorumUtils
    {

        public static string TWELVE_TRIBES_OF_ISRAEL = "Reuben,Simeon,Levi,Judah,Dan,Naphtali,Gad,Asher,Issachar,Zebulun,Joseph,Benjamin";
        public static List<QuorumNode> QuorumNodes = new List<QuorumNode>();
        
        public static string GetFullyQualifiedName(object o)
        {
            #pragma warning disable
            string fullyQualifiedName = o.GetType().FullName;
            return fullyQualifiedName;
        }


        public static bool MarkBlockAsProcessed(int nBlockNumber, DateTime dtAdded)
        {
            string sql = "UPDATE SidechainBlock set ProcessedView=1,UpdatedView=getdate() where height=@height;";
            SqlCommand c = new SqlCommand(sql);

            c.Parameters.AddWithValue("@height", nBlockNumber);
            SQLDatabase0.ExecuteNonQuery(c, "");

            return true;
        }


        public static async Task<bool> PushBlockExternallyNew(SidechainBlock b, SanctuaryAuthority sa)
        {
            // GENESIS = block_0354d33c56623d03a48bb21e37d3c0beb4c22c468f1740c01a9428cd5cd5d027
            sa.PublicKey = GetPubKeyFromPrivKey(sa.SanctuaryVotingAddressPrivateKey, false);
            string sData = Newtonsoft.Json.JsonConvert.SerializeObject(b);
            string sKey = "block_" + b.GetHash().ToString();
            string sPath = sa.PublicKey + "/" + "block";
            bool f = await StorjIO.InternalStoreDatabaseData(sPath, sKey, sData);
            return f;
        }


        private static DateTime GetDateTimeFromChainObjectPack(string s)
        {
            DateTime dtCommit = DateTime.Now;

            try
            {
                string[] v = s.Split("\r\n");
                if (v.Length < 1) return dtCommit;

                string sClean = ChainObject.ReturnUnserializedWithCRLF(v[0]);
                ChainObject c = Newtonsoft.Json.JsonConvert.DeserializeObject<ChainObject>(sClean);
                dtCommit = BMSCommon.Common.FromUnixTimeStamp(c.Time);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("GetDateTimeFromChainObjectPack::" + ex.Message);
            }
            return dtCommit;

        }

        public static async Task<SidechainBlock> GetBlockDataExternally(string hash)
        {
            SanctuaryAuthority sa = GetSanctuaryAuthority();
            string sKey = "block_" + hash.ToString();
            string s = await StorjIO.UplinkGetDatabaseData(sa.PublicKey + "/" + "block", sKey);
            SidechainBlock sb = new SidechainBlock();
            if (String.IsNullOrEmpty(s))
            {
                return null;
            }
            sb = Newtonsoft.Json.JsonConvert.DeserializeObject<SidechainBlock>(s);
            DateTime dtCommit = GetDateTimeFromChainObjectPack(s);
            return sb;
        }

        public static Type GetTypeEx(string fullTypeName)
        {
            return Type.GetType(fullTypeName) ??
                   AppDomain.CurrentDomain.GetAssemblies()
                            .Select(a => a.GetType(fullTypeName))
                            .FirstOrDefault(t => t != null);
        }

        public static bool AddToMemoryPool(List<ChainObject> l)
        {
            // In this area, we append the chain objects into our memory pool file.
            string path = BMSCommon.Common.GetFolder("Database", "memorypool.dat");
            // Append text to the file
            // Note that we removed the CRLFs out of the object, so we can continue to use the OS's LF character as the file delimiter.
            using (StreamWriter sw = File.AppendText(path))
            {
                for (int i = 0; i < l.Count; i++)
                {
                    string sData = l[i].ReturnCleanSerialized();
                    sw.WriteLine(sData);
                }
            }
            return true;
        }

        public static int GetSideChainHeight()
        {
            string s = "select max(height) height from SideChainBlock;";
            SqlCommand c = new SqlCommand(s);
            int nOut = SQLDatabase0.GetScalarDouble(c, "height").ToInt32();
            return nOut;
        }

        public static SidechainBlock GetSideChainBlock(int iHeight)
        {
            string s = "Select * from SidechainBlock where (height = @height and @height > 0)"
                + " or (@height = 0 AND isnull(nextblockhash,'') = '');";
            SqlCommand c = new SqlCommand(s);
            c.Parameters.AddWithValue("@height", iHeight);
            DataTable dt = SQLDatabase0.GetDataTable(c, "");
            SidechainBlock sb = new SidechainBlock();
            if (dt.Rows.Count == 0)
            {
                return sb;
            }
            DataRow dr = dt.Rows[0];
            sb.Added = dr["Added"].ToDateTime();
            sb.Height = dr["Height"].ToInt32();
            string sData = dr["chainobject"].ToStr();
            sb.Transactions = Newtonsoft.Json.JsonConvert.DeserializeObject<List<ChainObject>>(sData);
            sb.LastBlockHash = dr["LastBlockHash"].ToStr();
            sb.NextBlockHash = dr["NextBlockHash"].ToStr();
            sb.Time = dr["Time"].ToInt32();
            return sb;
        }
        public static void UpsertSidechainBlock(SidechainBlock sb)
        {
            string s = "Delete from SidechainBlock where hash=@hash;"
                + "\r\nInsert into SidechainBlock (hash,height,added,time,chainobject,LastBlockHash,NextBlockHash,TxCount) "
                + " values (@hash,@height,@added,@time,@chainobject,@lastblockhash,@nextblockhash,@tc);";
            SqlCommand c = new SqlCommand(s);
            c.Parameters.AddWithValue("@hash", sb.GetHash());
            c.Parameters.AddWithValue("@height", sb.Height);

            DateTime dtAdded = BMSCommon.Common.FromUnixTimeStamp(sb.Transactions[0].Time);
            c.Parameters.AddWithValue("@added", dtAdded);
            c.Parameters.AddWithValue("@time", sb.Time);
            string sData = Newtonsoft.Json.JsonConvert.SerializeObject(sb.Transactions);
            c.Parameters.AddWithValue("@chainobject", sData);
            c.Parameters.AddWithValue("@lastblockhash", sb.LastBlockHash);
            c.Parameters.AddWithValue("@nextblockhash", sb.NextBlockHash);
            c.Parameters.AddWithValue("@tc", sb.Transactions.Count);
            SQLDatabase0.ExecuteNonQuery(c, "");
        }



        public async static Task<List<ChainObject>> ConvertObjectsToChainObjects<T>(List<T> l)
        {
            List<ChainObject> lObjects = new List<ChainObject>();
            for (int i = 0; i < l.Count; i++)
            {
                T obj = l[i];
                ChainObject co = new ChainObject();
                co.Data = Newtonsoft.Json.JsonConvert.SerializeObject(obj);
                co.FullyQualifiedName = QuorumUtils.GetFullyQualifiedName(obj);
                lObjects.Add(co);
            }
            return lObjects;
        }

        private async static Task<List<T>> ConvertThem<T>(List<T> myList)
        {
              List<ChainObject> co01 = await ConvertObjectsToChainObjects<T>(myList);
              await CoreController.InsertChainObjectsInternal(co01);
              List<T> u01 = QuorumUtils.GetBBPDatabaseObjects<T>();
              return u01;
        }

        internal static async Task<bool> StoreDataByType3<T>(T o)
        {
            List<T> l = new List<T>();
            l.Add(o);
            List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<T>(l);
            DACResult dOK = await CoreController.InsertChainObjectsInternal(co01);
            return dOK.Result;
        }

        internal static bool StoreDataByType(DatabaseQuery q)
        {
            Type t = GenericTypeManipulation.GetTypeEx(q.FullyQualifiedName);
            var myClassType = Assembly.GetExecutingAssembly().GetType("BBP.CORE.API.Utilities.QuorumUtils");
            if (myClassType == null) throw new Exception("NoClass");
            #pragma warning disable 8600
            #pragma warning disable 8602
            #pragma warning disable 8601

            // Users are written only through api/User/PersistUser (server-side merge), never through the generic store.
            if (t == typeof(BMSCommon.Model.User) || t == typeof(BMSCommon.Model.ExtensionObject))
            {
                // Users go through api/User/PersistUser; extensions through api/video/SaveExtension1 (PIN-checked).
                BMSCommon.Common.Log("StoreDataByType::refused generic write of " + t.Name + " records.");
                return false;
            }
            MethodInfo method = myClassType.GetMethod("StoreDataByType2");
            MethodInfo methodBuild = method.MakeGenericMethod(new Type[] { t });
            dynamic obj = Newtonsoft.Json.JsonConvert.DeserializeObject(q.BusinessObjectJson, t);
            dynamic f = methodBuild.Invoke(method, new object[] { obj });
            return f;
        }


        public static dynamic GetDatabaseObjectsByType(DatabaseQuery q)
        {
            Type t = GenericTypeManipulation.GetTypeEx(q.FullyQualifiedName);
            // The user table holds password hashes, MFA secrets and key-deriving signatures: never hand it out generically.
            if (t == typeof(BMSCommon.Model.User))
            {
                BMSCommon.Common.Log("GetDatabaseObjectsByType::refused generic read of User records.");
                return new List<BMSCommon.Model.User>();
            }
            // Extension records may hold the deploy PIN; they are served only by api/video/GetExtension(s), which strip it.
            if (t == typeof(BMSCommon.Model.ExtensionObject))
            {
                BMSCommon.Common.Log("GetDatabaseObjectsByType::refused generic read of ExtensionObject records.");
                return new List<BMSCommon.Model.ExtensionObject>();
            }
            var myClassType = Assembly.GetExecutingAssembly().GetType("BBP.CORE.API.Utilities.QuorumUtils");
            MethodInfo method = myClassType.GetMethod("GetDatabaseObjects");
            MethodInfo methodBuild = method.MakeGenericMethod(new Type[] { t });
            dynamic l = methodBuild.Invoke(method, new object[] { q.TableName });
            return l;
        }

        internal static async Task<bool> InsertObject<T>(T o)
        {
            return await StoreDataByType3<T>(o);
        }

        public static List<T> GetDatabaseObjects<T>(string sTableName) where T : new()
        {
            List<T> l = QuorumUtils.GetBBPDatabaseObjects<T>();
            return l;
        }

        internal static Type GetPropertyType1(object p)
        {
            try
            {
                Type m = p.GetType();
                return m;
            }
            catch (Exception)
            {
                return typeof(String);
            }
        }

        public static string GetPubKeyFromPrivKey(string sPrivKey, bool fTestNet)
        {
            string sPubKey = NBitcoin.Crypto.BBPTransaction.GetPubKeyFromPrivKey(fTestNet, sPrivKey);
            return sPubKey;
        }

        public static bool VerifyTemple(string sPrivKey)
        {
            int nTS = BMSCommon.Common.UnixTimestamp();
            string sSig = ERCUtilities.SignMessage(false, sPrivKey, nTS.ToStr());
            string sPubKey = GetPubKeyFromPrivKey(sPrivKey, false);
            List<MasternodeListItem> lSancs = QuorumSyncer.mgSanctuaries.Where(a => a.votingaddress.ToLower().Trim() == sPubKey.ToLower().Trim()
                    && a.collateral_amount > 40000000).ToList();
            bool bTempleSigVerified = ERCUtilities.VerifySignature(false, sPubKey, nTS.ToStr(), sSig);
            bool fOK =  (lSancs.Count > 0 && bTempleSigVerified) ;
            if (fOK)
            {
                BMSCommon.Common.Log("Temple verification succeeded for " + sPubKey);
            }
            else
            {
                BMSCommon.Common.Log("Temple verification failed for " + sPubKey);
            }
            return fOK;
        }

        // ---- Chain object signatures ----
        // Version 1 (until ChainSigV2Time): the sanctuary signed only the batch's timestamp, so a signature copied from
        // any public block could be put on an object with other content and posted again. Version 2: each object's
        // sanctuary signature covers ChainObject.SigningHash() (its data, type, sequence, time, version, address and
        // sanctuary key). Objects already in blocks are untouched: a syncing node does not re-verify them.
        public const int ChainSigV2Time = 1797120000;          // 2026-12-13 00:00 UTC: from then on only version 2 is accepted
        public const int ChainObjectMaxSkewSeconds = 300;      // an object's Time must be within 5 minutes of ours
        private static readonly TimeSpan SeenFor = TimeSpan.FromMinutes(10);
        private static readonly Dictionary<string, DateTime> _seenSigningHashes = new Dictionary<string, DateTime>();
        private static readonly object _seenLock = new object();

        // Accepting a chain object posted to InsertChainObjectsExternal. Logs the reason when it refuses one.
        public static bool VerifyChainObject(ChainObject co)
        {
            string sWhy = ChainObjectRejection(co, BMSCommon.Common.UnixTimestamp(), true);
            if (sWhy != "") BMSCommon.Common.Log("Chain object rejected (" + (co?.FullyQualifiedName ?? "") + ", " + (co?.SanctuaryPublicKey ?? "") + "): " + sWhy);
            return sWhy == "";
        }

        // "" when the object is acceptable at nNow, else why not. fRecord: remember it, so the same object is refused
        // if it comes again (the test endpoint passes false so its checks don't use up their objects).
        internal static string ChainObjectRejection(ChainObject? co, int nNow, bool fRecord)
        {
            if (co == null) return "no object";
            if (String.IsNullOrEmpty(co.SanctuaryPublicKey) || String.IsNullOrEmpty(co.SanctuarySignature)) return "unsigned";
            string sPub = co.SanctuaryPublicKey.ToLower().Trim();
            bool fSanc = QuorumSyncer.GetSancList().Any(a => (a.votingaddress ?? "").ToLower().Trim() == sPub && a.collateral_amount > 40000000);
            if (!fSanc) return "not a live sanctuary";
            if (Math.Abs(nNow - co.Time) > ChainObjectMaxSkewSeconds) return "stale or future time (" + (co.Time - nNow) + " s)";
            if (co.Version >= 2)
            {
                if (!ERCUtilities.VerifySignature(false, co.SanctuaryPublicKey, co.SigningMessageV2(), co.SanctuarySignature)) return "bad v2 signature";
            }
            else
            {
                // The server's clock decides the cutover, not the object's own Time (which the sender sets).
                if (nNow >= ChainSigV2Time) return "version 1 signatures are no longer accepted";
                if (!ERCUtilities.VerifySignature(false, co.SanctuaryPublicKey, co.Time.ToStr(), co.SanctuarySignature)) return "bad v1 signature";
            }
            string sKey = co.SigningHash();
            lock (_seenLock)
            {
                DateTime now = DateTime.UtcNow;
                foreach (string k in _seenSigningHashes.Where(kv => now - kv.Value > SeenFor).Select(kv => kv.Key).ToList()) _seenSigningHashes.Remove(k);
                if (_seenSigningHashes.ContainsKey(sKey)) return "duplicate";
                if (fRecord) _seenSigningHashes[sKey] = now;
            }
            return "";
        }

        // Test cases for the signature rules (GET api/quant/test/chainsig). Uses this node's sanctuary key; checks
        // only, nothing is added to the memory pool.
        internal static object TestChainSignatures()
        {
            string sPriv = BMSCommon.Common.GetConfigKeyValue("sancprivkey");
            if (String.IsNullOrEmpty(sPriv)) return new { error = "No sancprivkey in the config." };
            var results = new List<object>();
            int now = BMSCommon.Common.UnixTimestamp();

            ChainObject Make(string sData)
            {
                var l = new List<ChainObject> { new ChainObject { Data = sData, FullyQualifiedName = "ChainSigTest" } };
                User u = new User();
                u.Permissions.BBPPrivKey = sPriv;
                HashChainObjects(l, u, new SanctuaryAuthority { SanctuaryVotingAddressPrivateKey = sPriv });
                return l[0];
            }
            ChainObject Clone(ChainObject c) => Newtonsoft.Json.JsonConvert.DeserializeObject<ChainObject>(Newtonsoft.Json.JsonConvert.SerializeObject(c))!;
            void Check(string sName, ChainObject co, int nNow, bool fAccept, string sReason = "")
            {
                string sWhy = ChainObjectRejection(co, nNow, false);
                bool fPass = fAccept ? sWhy == "" : sWhy != "" && sWhy.Contains(sReason);
                results.Add(new { test = sName, expected = fAccept ? "accept" : "reject" + (sReason != "" ? ": " + sReason : ""), got = sWhy == "" ? "accept" : "reject: " + sWhy, pass = fPass });
            }

            ChainObject good = Make("chainsig test " + Guid.NewGuid());
            Check("fresh v2 object", good, now, true);
            ChainObject c1 = Clone(good); c1.Data += " (changed)";
            Check("v2 object, Data changed after signing", c1, now, false, "bad v2 signature");
            ChainObject c2 = Clone(good); c2.FullyQualifiedName = "BMSCommon.Model.User";
            Check("v2 object, type changed after signing", c2, now, false, "bad v2 signature");
            Check("v2 object checked 10 minutes later", good, now + 600, false, "stale");

            // The attack: a real object from the chain with its signature reused on new content.
            SidechainBlock sb = GetSideChainBlock(GetSideChainHeight());
            ChainObject? real = sb?.Transactions?.FirstOrDefault();
            if (real != null)
            {
                ChainObject f1 = Clone(real); f1.Data += " (forged)";
                Check("chain object from block " + sb!.Height + ", Data changed", f1, now, false);
                ChainObject f2 = Clone(real); f2.Data += " (forged)"; f2.Time = now;
                Check("chain object from block " + sb.Height + ", Data changed and Time set to now", f2, now, false);
            }

            // Version 1 around the cutover: signed over the time only.
            ChainObject v1 = Clone(good);
            v1.Version = 1;
            v1.Time = ChainSigV2Time - 60;
            v1.SanctuarySignature = ERCUtilities.SignMessage(false, sPriv, v1.Time.ToStr());
            Check("v1 object just before the cutover", v1, ChainSigV2Time - 1, true);
            Check("v1 object just after the cutover", v1, ChainSigV2Time + 10, false, "no longer accepted");

            ChainObject dup = Make("chainsig dup " + Guid.NewGuid());
            string s1 = ChainObjectRejection(dup, now, true), s2 = ChainObjectRejection(dup, now, true);
            results.Add(new { test = "same object posted twice", expected = "accept, then reject: duplicate",
                got = (s1 == "" ? "accept" : "reject: " + s1) + ", then " + (s2 == "" ? "accept" : "reject: " + s2), pass = s1 == "" && s2 == "duplicate" });

            return new { sanctuary = GetPubKeyFromPrivKey(sPriv, false), cutoverUtc = BMSCommon.Common.FromUnixTimeStamp(ChainSigV2Time), results };
        }

        public static ChainResponse HashChainObjects(List<ChainObject> chainObjects, User u, SanctuaryAuthority sa)
        {
            ChainResponse response = new ChainResponse();
            string sPrivKeyMainNet = String.Empty;
            int nTS = BMSCommon.Common.UnixTimestamp();

            //u.BBPAddress = GetPubKeyFromPrivKey(u.BBPPrivKeyMainNet, false);
            sa.PublicKey = GetPubKeyFromPrivKey(sa.SanctuaryVotingAddressPrivateKey, false);
            string sUserBBPAddress = sa.PublicKey;

            List<MasternodeListItem> r2 = QuorumSyncer.GetSancList();
            
            List<MasternodeListItem> lSancs = r2.Where(a => a.votingaddress.ToLower().Trim() == sa.PublicKey.ToLower().Trim()
                    && a.collateral_amount > 40000000).ToList();

            if (String.IsNullOrEmpty(u.Permissions.BBPPrivKey))
            {
                throw new Exception("Unable to hash");
            }

            string sSig = ERCUtilities.SignMessage(false, u.Permissions.BBPPrivKey, nTS.ToStr());
            for (int i = 0; i < chainObjects.Count; i++)
            {
                // Insert the sub objects first
                chainObjects[i].Time = nTS;
                chainObjects[i].Added = DateTime.Now;
                chainObjects[i].Sequence = (short)i;
                chainObjects[i].BBPAddress = sUserBBPAddress;
                chainObjects[i].Version = 2;
                chainObjects[i].SanctuaryPublicKey = sa.PublicKey;
                chainObjects[i].Hash = chainObjects[i].GetHash();
                chainObjects[i].Signature = sSig;
                // Version 2: the sanctuary signs this object's own content (see VerifyChainObject), not just the time.
                chainObjects[i].SanctuarySignature = ERCUtilities.SignMessage(false, sa.SanctuaryVotingAddressPrivateKey, chainObjects[i].SigningMessageV2());
                /* NOTE: The chain object is pre-verified in "VerifyChainObject()" so we do not need to check every individual tx at this level.
                 * I'm leaving this code in as a comment in case we need to add user based permissions on objects here.
                 * 
                bool bUserVerified = ERCUtilities.VerifySignature(false, chainObjects[i].BBPAddress, chainObjects[i].Time.ToStr(), chainObjects[i].Signature);
                bool bSancVerified = ERCUtilities.VerifySignature(false, chainObjects[i].SanctuaryPublicKey, chainObjects[i].Time.ToStr(), chainObjects[i].SanctuarySignature);
                bool bSancFullyVerified = bSancVerified && lSancs.Count > 0;
                if (!bSancFullyVerified)
                {
                    cr.ErrorMessage = "Tx #" + i.ToString() + " contains an invalid sanctuary signature.";
                    return cr;
                }
                // PLACEHOLDER to check permissions here
                // If user does not have permissions throw an error
                // Optionally: Determine if its an Insert or Edit here.
                */
            }
            SidechainBlock sb = new SidechainBlock();
            sb.Transactions = chainObjects;
            response.RootHash = sb.GetHash();
            return response;
        }

        private static dynamic? TryCreateInstance(Type t)
        {
            try
            {
                dynamic? oSample = Activator.CreateInstance(t);
                if (oSample==null)
                {
                    throw new Exception("NoObject");
                }
                return oSample;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return null;
            }
        }

        public static bool ProcessView(int nBlockNum)
        {
            try
            {
                // Anything in this block, we need to dissect the chainobjects, and append those into the individual views.
                
                SidechainBlock sb = GetSideChainBlock(nBlockNum);
                
                if (sb.Transactions.Count < 1)
                {
                    return false;
                }

                // Gather distinct view types
                List<string> lFQNames = new List<string>();
                for (int i = 0; i < sb.Transactions.Count; i++)
                {
                    ChainObject c = sb.Transactions[i];
                    if (c != null)
                    {
                        string sFQN = c.FullyQualifiedName;
                        if (!lFQNames.Contains(sFQN))
                        {
                            lFQNames.Add(sFQN);
                        }
                    }
                }
                // ENSURE VIEWS EXIST HERE.
                foreach (string sFQName in lFQNames)
                {
                    // ensure views exist.
                    Type t = GenericTypeManipulation.GetTypeEx(sFQName);
                    if (t != null)
                    {
                        dynamic oSample = TryCreateInstance(t);
                        Sidechain.CreateView(oSample);
                    }
                }

                // Now upsert the objects
                StringBuilder sbUpsert = new StringBuilder();
                sbUpsert.AppendLine("BEGIN TRANSACTION;");
                int iBatchSeq = 0;
                for (int i = 0; i < sb.Transactions.Count; i++)
                {
                    ChainObject c = sb.Transactions[i];
                    if (c != null)
                    {
                        Type t = GenericTypeManipulation.GetTypeEx(c.FullyQualifiedName);

                        if (t != null)
                        {
                            dynamic? obj = Newtonsoft.Json.JsonConvert.DeserializeObject(c.Data, t);
                            if (obj != null)
                            {
                                string sUpsert = Sidechain.ScriptUpsertObject(obj);

                                sbUpsert.AppendLine(sUpsert);
                                iBatchSeq++;
                                if (iBatchSeq > 500)
                                {
                                    sbUpsert.AppendLine("COMMIT;");
                                    bool f1 = Sidechain.ExecuteNonQuery(sbUpsert.ToString());
                                    sbUpsert.Clear();
                                    sbUpsert.AppendLine("BEGIN TRANSACTION;");
                                    iBatchSeq = 0;
                                }
                            }
                        }
                    }
                }
                sbUpsert.AppendLine("COMMIT;");
                bool f = Sidechain.ExecuteNonQuery(sbUpsert.ToString());
                //Add the block as processed
                MarkBlockAsProcessed(nBlockNum, DateTime.Now);
                return true;
            }
            catch(Exception ex)
            {
                BMSCommon.Common.Log("ProcessView::" + ex.StackTrace);
                return false;
            }
        }

        public static string GetPrimaryKeyName(Type t)
        {
            PropertyInfo[] properties = t.GetProperties();
            foreach (PropertyInfo property in properties)
            {
                Attribute[] cattrs = Attribute.GetCustomAttributes(property);
                foreach (Attribute ca in cattrs)
                {
                    var caType = ca.TypeId;
                    string sType = ca.ToString();
                    if (sType.Contains("PrimaryKey"))
                    {
                        return property.Name;
                    }
                }
            }
            return String.Empty;
        }


        public static List<T> GetBBPDatabaseObjects<T>(string sFolderName="Database")
        {
            List<T> oObjects = new List<T>();
            oObjects = Sidechain.GetViewObjects<T>();
            return oObjects;
        }


        public static bool ProcessIntoViews()
        {
            // For each block that was not processed in a view, pull it into the view.
            string sql = "Select height from sidechainblock where isnull(ProcessedView,0) = 0 order by height;";
            DataTable dt = Sidechain.GetDataTable(sql);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                int nBlockNum = dt.Rows[i]["height"].ToInt32();
                // We have not processed this view yet.
                ProcessView(nBlockNum);
            }
            return true;
        }

        public static SanctuaryAuthority GetSanctuaryAuthority()
        {
            SanctuaryAuthority sa = new SanctuaryAuthority();
            sa.SanctuaryVotingAddressPrivateKey = BMSCommon.Common.GetConfigKeyValue("sancprivkey");
            sa.PublicKey = GetPubKeyFromPrivKey(sa.SanctuaryVotingAddressPrivateKey, false);
            return sa;
        }

        private static SidechainBlock MakeBlockFromMemoryPool(SidechainBlock sbBest)
        {
            SidechainBlock sbNew = new SidechainBlock();
            string sMemPoolPath = BMSCommon.Common.GetFolder("Database", "memorypool.dat");
            if (!System.IO.File.Exists(sMemPoolPath))
            {
                return sbNew;
            }
            int iInserted = 0;
            using (StreamReader reader = new StreamReader(sMemPoolPath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string sClean = ChainObject.ReturnUnserializedWithCRLF(line);
                    ChainObject co = Newtonsoft.Json.JsonConvert.DeserializeObject<ChainObject>(sClean);
                    if (co != null)
                    {
                        if (co.Time > 1)
                        {
                            // Put basic chain object checks here that would disqualify them from being in a block.  
                            // Technically they shouldnt even be in the memory pool.
                            // At this point, it is at least a chainObject.
                            co.BlockNumber = sbBest.Height + 1;
                            sbNew.Transactions.Add(co);

                            //string sNewData = co.ReturnCleanSerialized();

                            //sb.AppendLine(sNewData);
                            //iInserted++;
                        }
                    }
                }
            }

            sbNew.LastBlockHash = sbBest.GetHash();
            sbNew.Added = DateTime.Now;
            sbNew.Time = BMSCommon.Common.UnixTimestamp();
            sbNew.Height = sbBest.Height + 1;
            return sbNew;
        }

        public static async Task<bool> MakeNewBlock()
        {
            // Anything in the memory pool can be added to the block, then we clear the memory pool.
            // We make a block according to the current unix timestamp.  Since blocks are never created more than once per 30 seconds these will be unique.
            // The block list is stored in a local file named blocks.dat, and this file is appended as new blocks are added.
            // New nodes that sync receive a block list from another node first.
            SidechainBlock bestBlock = GetSideChainBlock(0);
            if (bestBlock == null || bestBlock.Height < 50)
            {
                BMSCommon.Common.Log("Chain not synced");
                return false;
            }
            // Clear the memory pool.
            SidechainBlock sbNew = MakeBlockFromMemoryPool(bestBlock);
            if (sbNew.Transactions.Count > 0)
            {
                string sMemPoolPath = BMSCommon.Common.GetFolder("Database", "memorypool.dat");
                System.IO.File.Delete(sMemPoolPath);
                SanctuaryAuthority sa = GetSanctuaryAuthority();
                // Best plus Last
                SidechainBlock sbLast = QuorumUtils.GetSideChainBlock(sbNew.Height - 1);
                sbLast.NextBlockHash = sbNew.GetHash();
                QuorumUtils.UpsertSidechainBlock(sbLast);
                await PushBlockExternallyNew(sbLast, sa);


                QuorumUtils.UpsertSidechainBlock(sbNew);

                await PushBlockExternallyNew(sbNew, sa);
                ProcessIntoViews();
                MarkBlockAsProcessed(sbNew.Height, DateTime.Now);
                // Relay the new block to the network
                // As of now this is done by remote node polling our api for blockcount, then the remote node asks for inventory.
            }
            return true;
        }
    }
}

