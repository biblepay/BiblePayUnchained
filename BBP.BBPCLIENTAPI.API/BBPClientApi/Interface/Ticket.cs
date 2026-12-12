using BBP.ModelNew.Shared;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BBPAPI.Interface.Core;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
	public static class TicketLogic
	{

        public async static Task<string> AddTicket(Ticket2 t)
        {
            string s = await core.ReturnObjectFromHex<string>("ticket/AddTicket", t);
            return s;
        }

        public async static Task<string> AddTicketHistory(TicketHistory2 t)
        {
            string s = await core.ReturnObjectFromHex<string>("ticket/AddTicketHistory", t);
            return s;
        }

        public async static Task<List<TicketHistory2>> GetTicketHistory(Searcher s)
        {
            List<TicketHistory2> l = await core.ReturnObjectFromHex<List<TicketHistory2>>("ticket/GetTicketHistory", s);
            return l;
        }


        public async static Task<List<Ticket2>> GetTickets(Searcher s)
        {
            List<Ticket2> l = await core.ReturnObjectFromHex<List<Ticket2>>("ticket/GetTickets", s);
            return l;
        }

        public async static Task<List<BBP.ModelNew.Shared.ChatItem>> GetChatItems2(Searcher s)
        {
            List<BBP.ModelNew.Shared.ChatItem> l = await core.ReturnObjectFromHex<List<BBP.ModelNew.Shared.ChatItem>>("chat/GetChats", s);
            return l;
        }

        public async static Task<bool> InsertChatItem(BBP.ModelNew.Shared.ChatItem ci)
        {
            bool f = await core.ReturnObjectFromHex<bool>("chat/InsertChatItem", ci);
            return f;
        }

        public async static Task<Ticket2> GetHighestTicketNum()
        {
            Ticket2 t = await core.ReturnObjectFromHex<Ticket2>("ticket/GetHighestTicketNumber", null);
            return t;
        }

        public async static Task<bool> AddPrayer(Prayer p)
        {
            bool f = await core.ReturnObjectFromHex<bool>("prayer/AddPrayer", p);
            return f;
        }

        public async static Task<List<Prayer>> GetPrayers(Searcher s)
        {
            List<Prayer> l = await core.ReturnObjectFromHex<List<Prayer>>("prayer/GetPrayers", s);
            return l;
        }

        public async static Task<bool> AddLike(Like p)
        {
            bool f = await core.ReturnObjectFromHex<bool>("like/AddLike", p);
            return f;
        }

        public async static Task<GovernanceInfo> GetGovInfo()
        {
            GovernanceInfo g = await core.ReturnObjectFromHex<GovernanceInfo>("governance/getgovernanceinfo", null);
            return g;
        }
        public async static Task<List<GObject>> GetGObjectInfo()
        {
            List<GObject> g = await core.ReturnObjectFromHex<List<GObject>>("governance/getgobjectinfo", null);
            return g;
        }

    }
}
