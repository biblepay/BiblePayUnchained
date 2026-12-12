using BBP.CORE.API.Database;
using BBP.CORE.API.Internal;
using BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities.BEP20;
using BBP.ModelNew.Shared;
using BBPAPI;
using BBPModelShared;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using Nethereum.Contracts;
using System.Reflection;
using static bbp.core.api.Controllers.CoreController;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BBPAPI.DB;
using static BMSCommon.Encryption;
namespace bbp.core.api.Controllers;

[ApiController]
public class TicketController
{



    public TicketController()
    {
    }


    [RequireUser]
    [HttpPost]
    [Route("api/ticket/AddTicket")]
    public async Task<string> AddTicket([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Ticket2 t = Des<Ticket2>(body);
        t.AddedBy = SessionTokens.CallerId(sTok);   // author is the signed-in user, not the body
        TicketProcs.InsertTicket(t);
        return SerHex("200");
    }

    [RequireUser]
    [HttpPost]
    [Route("api/ticket/AddTicketHistory")]
    public async Task<string> AddTicketHistory([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        TicketHistory2 t = Des<TicketHistory2>(body);
        t.AddedBy = SessionTokens.CallerId(sTok);   // author is the signed-in user, not the body
        TicketProcs.InsertTicketHistory(t);
        return SerHex("200");
    }

    [RequireUser]
    [HttpPost]
    [Route("api/notification/AddNotification")]
    public async Task<string> AddNotification([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        // Today the only notification WIDGET.UI sends is "Chat Replied" (Core/Chat.cs PersistNotification):
        // Link = "CHAT|<id1>|<id2>", UserID = the OTHER member (the recipient).
        // The sender must be in that chat and may only notify the other member; the sender's name is filled in here.
        Notification t = Des<Notification>(body);
        string sCaller = SessionTokens.CallerId(sTok);
        string[] vLink = (t.Link ?? String.Empty).Split('|');
        if (vLink.Length != 3 || vLink[0] != "CHAT")
        {
            throw new Exception("401");   // unknown notification type
        }
        string sOther;
        if (vLink[1] == sCaller) sOther = vLink[2];
        else if (vLink[2] == sCaller) sOther = vLink[1];
        else throw new Exception("401");   // link points at a chat you are not in
        if (String.IsNullOrEmpty(sOther) || sOther == sCaller || t.UserID != sOther)
        {
            throw new Exception("401");   // recipient must be the other member of the chat
        }
        t.UserNickName = CallerNickName(sCaller);
        t.UserAvatar = SafeAvatarUrl(t.UserAvatar);
        t.Subject = System.Net.WebUtility.HtmlEncode(t.Subject ?? String.Empty);
        t.Body = System.Net.WebUtility.HtmlEncode(t.Body ?? String.Empty);
        TicketProcs.InsertNotification(t);
        return SerHex(true);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/notification/GetNotifications")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetNotifications([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Searcher f = Des<Searcher>(body);
        f.id = SessionTokens.CallerId(sTok);   // only your own notifications
        List<Notification> l = TicketProcs.GetNotifications(f);
        return SerHex(l);
    }



    [RequireUser]
    [HttpPost]
    [Route("api/ticket/GetTickets")]
    public async Task<string> GetTickets([FromHeader] string body)
    {
        Searcher s = Des<Searcher>(body);
        List<Ticket2> l = TicketProcs.GetTickets(s);
        return SerHex(l);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/chat/GetChats")]
    public async Task<string> GetChats([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Searcher s = Des<Searcher>(body);
        if (!IsRoomMember(s.RoomName, SessionTokens.CallerId(sTok)))
        {
            throw new Exception("401");   // you can only read rooms you are in
        }
        List<ChatItem> l = TicketProcs.GetChats(s);
        return SerHex(l);
    }

    // ---- Chat / notification helpers (2026-11-19) ----

    // A DM room name is the two members' user ids, sorted and joined with "|" (WIDGET.UI ChatSettings.GetDeterministicName),
    // e.g. "id1|id2|". The caller must be one of exactly two members.
    private static bool IsRoomMember(string? sRoomName, string sCallerId)
    {
        if (String.IsNullOrEmpty(sRoomName) || String.IsNullOrEmpty(sCallerId)) return false;
        string[] vMembers = sRoomName.Split('|', StringSplitOptions.RemoveEmptyEntries);
        return vMembers.Length == 2 && vMembers.Contains(sCallerId);
    }

    // The caller's nickname from their stored user record (never from the request body).
    private static string CallerNickName(string sCallerId)
    {
        User? u = QuorumUtils.GetBBPDatabaseObjects<User>().FirstOrDefault(a => a.id == sCallerId);
        return u?.NickName ?? String.Empty;
    }

    // Avatar URLs are written into an <img src='...'> by WIDGET.UI, so refuse anything that could break out of
    // the attribute or run script. A legit avatar (resource.wx/... or an https image URL) passes unchanged.
    private static string SafeAvatarUrl(string? sUrl)
    {
        if (String.IsNullOrEmpty(sUrl)) return String.Empty;
        if (sUrl.IndexOfAny(new[] { '"', '\'', '<', '>', '`', ' ', '\r', '\n', '\t' }) >= 0) return String.Empty;
        string sLower = sUrl.ToLowerInvariant();
        if (sLower.StartsWith("javascript:") || sLower.StartsWith("data:") || sLower.StartsWith("vbscript:")) return String.Empty;
        return sUrl;
    }


    [RequireUser]
    [HttpPost]
    [Route("api/prayer/GetPrayers")]
    public async Task<string> GetPrayers([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Searcher s = Des<Searcher>(body);
        s.UserID = SessionTokens.CallerId(sTok);   // "my likes / my prayed" counts are the signed-in user's
        List<Prayer> l = TicketProcs.GetPrayers(s);
        return SerHex(l);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/prayer/AddPrayer")]
    public async Task<string> AddPrayer([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Prayer p = Des<Prayer>(body);
        p.UserId = SessionTokens.CallerId(sTok);   // author is the signed-in user, not the body
        bool fOut = TicketProcs.AddPrayer(p);
        return SerHex(fOut);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/like/AddLike")]
    public async Task<string> AddLike([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Like k = Des<Like>(body);
        k.userid = SessionTokens.CallerId(sTok);   // a like always belongs to the signed-in user
        bool fOut = TicketProcs.UpsertLike(k);
        return SerHex(fOut);
    }




    [RequireUser]
    [HttpPost]
    [Route("api/ticket/GetTicketHistory")]
    public async Task<string> GetTicketHistory([FromHeader] string body)
    {
        Searcher s = Des<Searcher>(body);
        List<TicketHistory2> l = TicketProcs.GetTicketHistory(s);
        return SerHex(l);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/ticket/GetHighestTicketNumber")]
    public async Task<string> GetHighestTicketNumber([FromHeader] string body)
    {
        Ticket2 t = TicketProcs.GetHighestTicketNum();
        return SerHex(t);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/chat/InsertChatItem")]
    public async Task<string> InsertChatItem([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        ChatItem t = Des<ChatItem>(body);
        t.UserGuid = SessionTokens.CallerId(sTok);   // sender is the signed-in user, not the body
        if (!IsRoomMember(t.RoomName, t.UserGuid))
        {
            throw new Exception("401");   // you can only post in rooms you are in
        }
        t.NickName = CallerNickName(t.UserGuid);     // shown name comes from your own record
        t.Avatar = SafeAvatarUrl(t.Avatar);
        bool f = TicketProcs.InsertChatItem(t);
        return SerHex(f);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/governance/getgobjectinfo")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public string GetGObjectList([FromHeader] string body)
    {
        List<GObject> r2 = WebRPC.GetGObjectList(false);
        return SerHex(r2);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/governance/getgovernanceinfo")]
    public async Task<string> GetGovernanceInfo([FromHeader] string body)
    {
        // 11-14-2026
        GovernanceInfo gi = WebRPC.GetGovInfo(false);
        gi.height = WebRPC.GetHeight(false);

        // figure date here.
        int nBlockDelta = gi.nextsuperblock - gi.height;
        int nTimeDelta = nBlockDelta * 7 * 60;
        gi.NextSuperblockTime = DateTime.Now.AddSeconds(nTimeDelta);


        return SerHex(gi);
    }




}
