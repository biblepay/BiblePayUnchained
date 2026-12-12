using BBP.CORE.API;
using BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities.BEP20;
using BBP.CORE.API.Utilities.CryptoExchange;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Numerics;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;
using static BBP.CORE.API.Internal.Utils;
using BBP.CORE.API.Internal;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;


namespace bbp.core.api.Controllers;




[ApiController]
public class WebRPCController
{
    public WebRPCController()
    {
    }
    

    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/SendMoney")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<DACResult> SendMoney([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        // (2026-11-22) Sends from the signed-in user's per-account wallet (Service/NativeWallet.cs). The wallet is chosen
        // by the verified session token, never by the body; only the destination and amount come from the request.
        SendMoneyRequestNative r1 = Deserialize<SendMoneyRequestNative>(body);
        if (!NativeWallet.IsEnabled())
        {
            DACResult rNo = new DACResult();
            rNo.Error = "The native wallet is not available on this server.";
            return rNo;
        }
        DACResult r2 = await NativeWallet.Send(SessionTokens.CallerId(sTok), r1?.sToAddress ?? String.Empty, r1?.nAmount ?? 0);
        return r2;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/SendRawTx")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> SendRawTx([FromHeader] string body)
    {
        BBPNetHex r1 = Deserialize<BBPNetHex>(body);
        DACResult r2 = await WebRPC.SendRawTx(r1.TestNet, r1.Hex, String.Empty);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r2);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GObjectSubmit")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> GObjectSubmit([FromHeader] string body)
    {
        Proposal r1 = Deserialize<Proposal>(body);
        bool r3 = await GovernanceProposal.gobject_submit(r1);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r3);
        return sResp;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GObjectPrepare")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> GObjectPrepare([FromHeader] string body)
    {
        Proposal r1 = Deserialize<Proposal>(body);
        bool r3 = await GovernanceProposal.gobject_prepare(r1);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r3);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GetMasternodeList")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetMasternodeList([FromHeader] string body)
    {
        bool r1 = Deserialize<bool>(body);
        List<MasternodeListItem> r2 = WebRPC.GetMasternodeList(r1);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r2);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GetAddressUTXOs")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetAddressUTXOs([FromHeader] string body)
    {
        BBPNetAddress r1 = Deserialize<BBPNetAddress>(body);
        string r2 = WebRPC.GetAddressUTXOs(r1.TestNet, r1.Address);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r2);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GetSupply")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetSupply([FromHeader] string body)
    {
        bool fTestnet = Deserialize<bool>(body);
        SupplyType r2 = Sanctuary.GetSupply(fTestnet);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(r2);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/ValidateBBPAddress")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string ValidateBBPAddress([FromHeader] string body)
    {
        BBPNetAddress f1 = Deserialize<BBPNetAddress>(body);
        bool fValid = Sanctuary.ValidateBiblePayAddress(f1.TestNet, f1.Address);
        string sResp = Newtonsoft.Json.JsonConvert.SerializeObject(fValid);
        return sResp;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/webrpc/GetBlock")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public BitcoinSyncBlock GetBlock([FromHeader] string body)
    {
        BBPNetHeight f1 = Deserialize<BBPNetHeight>(body);
        BitcoinSyncBlock f = WebRPC.GetBlock(f1.TestNet, "");
        return f;
    }


    // Removed test endpoints (2026-11-16): TestPriceQuote, NewNFT, TestSendEthToSelf.
    // NewNFT and TestSendEthToSelf spent from the foundation ERC20 key; nothing calls them.

    // Not an HTTP endpoint: called only by the background job PortfolioBuilder.ProcessForumNotifications().
    // (The public api/webrpc/NotifySMFUsers route and its hardcoded password were removed.)
    internal static string NotifySMFUsers()
    {
        // Get highest notification so far.
        string sql = "select value from smf_settings where variable='lognotifyid';";
        int nLastNotification = MySQLDatabase.GetScalarValue(sql, "value").ToInt32();
        int nFirstNotification = nLastNotification;
        //https://forum.biblepay.org/index.php?topic=979.msg80722#msg80722

        string sTopics = "979,517";
        string[] vTopics = sTopics.Split(",");
        for (int i = 0; i < vTopics.Length; i++)
        {
            string sMyTopic = vTopics[i];
            string sql0 = "Select id_member,member_name,email_address from smf_members"
                + " Where id_member in (select id_member from smf_log_notify where id_topic in (" + sMyTopic + "))  "
                + " AND  smf_members.last_login > 1762610941 and smf_members.email_address <> '';";
            DataTable dtUsers = MySQLDatabase.GetDataTable(sql0);
            // Thread itself.
            string sql1 = "Select id_msg,id_topic,subject from smf_messages "
                + " where smf_messages.id_msg > " + nFirstNotification.ToStr() + " and smf_messages.approved=1 and id_topic in (" + sMyTopic + ") "
                + " order by id_msg desc;";
            DataTable dtThread = MySQLDatabase.GetDataTable(sql1);
            List<string> lBodies = new List<string>();
            for (int j = 0; j < dtThread.Rows.Count; j++)
            {
                DataRow dr = dtThread.Rows[j];
                string sURL = "https://forum.biblepay.org/index.php?topic=" + dr["id_topic"].ToStr() + ".msg" + dr["id_msg"].ToStr() + "#msg" + dr["id_msg"].ToStr();
                string subj = dr["Subject"].ToStr();
                string sRow = "Navigate to <a href='" + sURL + "'>" + subj + "</a> to read the post.<br>";
                lBodies.Add(sRow);
                int nHiMsg = dr["id_msg"].ToInt32();
                if (nHiMsg > nLastNotification)
                {
                    nLastNotification = nHiMsg;
                }
            }

            // Send the email for this topic.
            BBPOutboundEmail be1 = new BBPOutboundEmail();
            be1.Subject = "New Posts on BiblePay Forum";
            be1.Body = "Dear BBP Forum User,<br><br>A new message has been posted on a topic you are watching: <br><br>";
            foreach (string sBody in lBodies)
            {
                be1.Body += sBody + "<br>";
            }
            be1.Body += "<br><br>The BiblePay Team";

            be1.To.Add("contact@biblepay.org");
            for (int k = 0; k < dtUsers.Rows.Count; k++)
            {
                DataRow drUser = dtUsers.Rows[k];
                string sEmail = drUser["email_address"].ToStr();
                be1.BCC.Add(sEmail);
            }
            be1.IsBodyHTML = true;
            if (lBodies.Count > 0 && dtUsers.Rows.Count > 0)
            {
                DACResult r2 = Email.SendMail(be1);
            }
        }

        //update with highest message.
        if (nLastNotification > nFirstNotification)
        {
            string sql3 = "Update smf_settings set value ='" + nLastNotification.ToStr() + "' where variable='lognotifyid';";
            MySQLDatabase.ExecuteNonQuery(sql3);
        }
        
        return "1";
    }



}
