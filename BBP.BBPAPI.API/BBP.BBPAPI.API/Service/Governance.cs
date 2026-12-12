using BBP.CORE.API.Utilities;
using BBPAPI;
using BMSCommon;
using uplink.NET.Models;
using static BMSCommon.Model.BitcoinSyncModel;

namespace BBP.CORE.API.Service
{
    // TODO - This voting for master should prob be replaced with storing Expense + Wells on BEP20.
    // Then removing the need for a master storage node altogether (to receive ChainObject blocks).


    public static class Governance
    {
        public static async Task<string> GetMyExternalIp()
        {
            using (HttpClient client = new HttpClient())
            {
                string publicIp = await client.GetStringAsync("https://api.ipify.org");
                return publicIp;
            }
        }
        private static void CustomMetadataAdd(CustomMetadata cm, string sKey, string sValue)
        {
            CustomMetadataEntry cme = new CustomMetadataEntry();
            cme.Key = sKey;
            cme.Value = sValue;
            cm.Entries.Add(cme);
        }
        // Voting for master
        public static async Task<bool> Vote()
        {
            // get the total block, top block, temple pubkey, ip address, version of software.
            // post once per minute.
            // we get the status of the node in the last 5 mins, the timestamp of the post, the version, the blocks.
            // The winner is the one who is synced up to the minute, and with highest block count.
            // Store the active master in another file like master.txt.
            // If the master has changed, upload the master and make the switch in cloudflare.
            try
            {
                SidechainBlock sb = QuorumUtils.GetSideChainBlock(0);
                //int nBestBlock = QuorumUtils.GetBestBlock();
                string sMyIP = await GetMyExternalIp();
                double nVersion = BiblePay.BMS.StartupConfig.LOCAL_VERSION;
                double nMinute = DateTime.Now.Minute;
                //string sFN = sMyIP + ".dat";
                string sData = "BLOCKS=" + sb.Height.ToStr() + "\r\nHASH=" + sb.GetHash() + "\r\nIP=" 
                    + sMyIP + "\r\nVERSION=" + nVersion.ToStr() + "\r\n";
                //StorjIO.Write

                //string sKey = "block_" + nBlockNumber.ToString();
                CustomMetadata cm = new CustomMetadata();
                CustomMetadataAdd(cm, "IP", sMyIP);
                CustomMetadataAdd(cm, "BLOCKS", sb.Height.ToStr());
                CustomMetadataAdd(cm, "HASH", sb.GetHash());
                CustomMetadataAdd(cm, "VERSION", nVersion.ToString());
                /*
                CustomMetadataEntry cme = new CustomMetadataEntry();
                cme.Key = "IP";
                cme.Value = sMyIP;
                cm.Entries.Add(cme);
                CustomMetadataEntry cme2 = new CustomMetadataEntry();
                cme2.Key = "BLOCKS";
                cme2.Value = nBestBlock.ToStr();
                cm.Entries.Add(cme2);
                CustomMetadataEntry cme3 = new CustomMetadataEntry();
                cme3.Key = "VERSION";
                cme3.Value = nVersion.ToString();
                cm.Entries.Add(cme3);
                */

                bool f = await StorjIO.InternalStoreDatabaseData("governance_master", sMyIP, sData, cm);
                bool f2 = await StorjIO.InternalStoreDatabaseData("governance_master", sMyIP + "_2", sData, cm);
                bool f3 = await StorjIO.InternalStoreDatabaseData("governance_master", sMyIP + "_3", sData, cm);

                List<GovernanceMaster> lgm = await GetParticipants();
                GovernanceMaster gm = GetCalculatedMaster(lgm);

                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return false;
            }
        }

        public class GovernanceMaster
        {
            public DateTime LastSeen { get; set; }
            public int Blocks { get; set; } = 0;
            public double Version { get; set; } = 0;
            public string IP { get; set; } = String.Empty;
            public string Key { get; set; } = String.Empty;
            public bool Valid { get; set; } = false;
        }
        private static string GetCustomMetadataValue(CustomMetadata cm, string sKey)
        {
            for (int i = 0; i < cm.Entries.Count; i++)
            {
                CustomMetadataEntry cme = cm.Entries[i];
                if (cme.Key == sKey) return cme.Value;
            }
            return "";
        }
        public static async Task<List<GovernanceMaster>> GetParticipants()
        {
            List<GovernanceMaster> lgm = new List<GovernanceMaster>();
            var o = await StorjIO.StorjGetObjects("bbp0", "database/governance_master/", false);
            for (int i = 0; i < o.Items.Count; i++)
            {
                var item = o.Items[i];
                GovernanceMaster gm = new GovernanceMaster();
                gm.LastSeen = item.SystemMetadata.Created;
                gm.Blocks = GetCustomMetadataValue(item.CustomMetadata, "BLOCKS").ToInt32();
                gm.Version = GetCustomMetadataValue(item.CustomMetadata, "VERSION").ToDouble();
                gm.IP = GetCustomMetadataValue(item.CustomMetadata, "IP").ToString();
                gm.Key = item.Key;
                lgm.Add(gm);
            }
            return lgm;
        }

        public static GovernanceMaster GetCalculatedMaster(List<GovernanceMaster> lgm)
        {
            // need to know best version and best block 
            // and if they are synced up to the minute.

            for (int i = 0; i < lgm.Count; i++)
            {
                GovernanceMaster gm = lgm[i];
                TimeSpan tsElapsed = DateTime.Now - gm.LastSeen;
                gm.Valid = true;
                if (tsElapsed.TotalSeconds > (60 * 10))
                {
                    gm.Valid = false;
                }
                if (gm.Version < 1.0)
                {
                    gm.Valid = false;
                }
                if (gm.Blocks < 100)
                {
                    gm.Valid = false;
                }
            }
            List<GovernanceMaster> lgmWithPreferred = lgm.Where(a => a.Valid == true && a.IP.Contains("47.19")).ToList();
            if (lgmWithPreferred.Count > 0)
            {
                return lgmWithPreferred[0];
            }

            // Otherwise
            List<GovernanceMaster> lgmShortList = lgm.Where(a => a.Valid == true).ToList();
            if (lgmShortList.Count > 0)
            {
                return lgmShortList[0];
            }
            #pragma warning disable
            return null;
        }

    }
}
