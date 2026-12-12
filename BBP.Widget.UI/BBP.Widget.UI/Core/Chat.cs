
using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class ChatPage : Form
    {
        public ChatPage()
        {
            InitializeComponent();

            this.txtMsg.Options.toolbar = new object[]
            {
                new object[] { "Smiley", "Bold", "Italic", "Underline", "Strike" },
                new object[] { "NumberedList", "BulletedList", "Outdent", "Indent" },
            };
            this.txtMsg.ShowFooter = false;

            txtMsg.Text = "";
        }


        private void RenderPage()
        {
            string sRender = Render(chatSettings);
            htmlPanel1.Html = sRender;
            htmlPanel1.Call("scrollToY", int.MaxValue);
            Application.Update(this);
        }
      

        private ChatSettings chatSettings { get; set; } = new ChatSettings();


        public async Task DisplayChatPage(string sUserGuid1, string sUserGuid2)
        {
            ChatSettings cs = new ChatSettings();
            cs.ChatUserGuid1 = sUserGuid1;
            cs.ChatUserGuid2 = sUserGuid2;
            cs.ChatUserNickName1 = await Globalz.GetCachedNickName(cs.ChatUserGuid1);
            cs.ChatUserNickName2 = await Globalz.GetCachedNickName(cs.ChatUserGuid2);
            cs.ChatAvatar1 = await Globalz.GetCachedAvatar(cs.ChatUserGuid1);
            cs.ChatAvatar2 = await Globalz.GetCachedAvatar(cs.ChatUserGuid2);
            cs.RoomName = cs.ChatUserNickName1 + " and " + cs.ChatUserNickName2;
            // deterministic name.

            this.Show();
            Application.Update(this);
            chatSettings = cs;
            this.Text = "Chatting with " + cs.RoomName;
            Searcher s = new Searcher();
            s.RoomName = cs.GetDeterministicName();
            cs.chats = await BBPAPI.Interface.TicketLogic.GetChatItems2(s);
            RenderPage();
            txtMsg.Focus();
        }

        private async Task PersistNotification(string sGuid1, string sGuid2)
        {
            Notification n = new Notification();
            n.Body = "Chat Replied";
            n.Subject = "Chat Replied";
            n.Added = DateTime.Now;
            n.Link = "CHAT|" + sGuid1 + "|" + sGuid2;
            n.UserID = chatSettings.GetUserNotMe(); // this is the other user.
            // keep this temporarily to test:
            n.UserNickName = await Globalz.GetCachedNickName(AppSession.User.id);
            n.UserAvatar = await Globalz.GetCachedAvatar(AppSession.User.id);
            n.id = Guid.NewGuid().ToString();
            await BBPAPI.Interface.Core.AddNotification(n);
        }


        private string Render(ChatSettings cs)
        {
            string sCSS = "<style>.chatContainer {"
                + "            border: 2px solid #dedede;"
                + "            background-color: #f1f1f1;"
                + "            border-radius: 5px;"
                + "            padding: 10px; min-width:250px;"
                + "            margin: 10px 0;"
                + "        }</style>";

            string sAvatarCSS = "<style>.avatar {"
                + "  width: 80px;    height: 80px;  background-color:black; "
                + " object-fit: cover; "
                + " object-position: top center; "
                + " border-radius: 50%; } </style>";


            string html = String.Empty;

            html += sCSS + sAvatarCSS + "<table>";
            for (int i = 0; i < cs.chats.Count; i++)
            {
                ChatItem ci = cs.chats[i];
                bool fMine = ci.UserGuid == AppSession.User.id;

                //string sPrefix = fMine ? "<td width=25%>&nbsp;</td>" : "";
                //string sSuffix = fMine ? "" : "<td width=10%>&nbsp;</td>";
                string sRow1 = "<tr><td><small>" + Internal.HtmlSafe.Enc(ci.NickName) + "</small><td><small>" + ci.Added.ToMilitaryTime() + "</small></tr>";
                string sRow2 = "<tr><td>" + "<img class='avatar' src='" + Internal.HtmlSafe.Enc(ci.Avatar) + "'>" + "<td width=50%  class='chatContainer'>" + Internal.HtmlSafe.Rich(ci.Message) + "</tr>\r\n";

                html += sRow1 + sRow2;
            }
            html += "</table>";
            return html;
        }

        // Reads the editor's current HTML straight from the browser. txtMsg.Text only updates when the editor
        // loses focus, so a Send that arrives before that (fast clicks, automated tests) would see an empty box.
        private async Task<string> GetEditorHtmlAsync()
        {
            string sHtml = txtMsg.Text ?? String.Empty;
            try
            {
                object o = await txtMsg.EvalAsync("this.widget ? this.widget.getData() : null");
                // The result may come back as a string or as a JSON value object: take its string form either way.
                string sLive = o == null ? String.Empty : (o as string ?? Convert.ToString(o));
                BMSCommon.Common.Log("Chat.GetEditorHtmlAsync::eval result type="
                    + (o == null ? "null" : o.GetType().FullName) + " length=" + sLive.Length);
                if (!String.IsNullOrEmpty(sLive))
                {
                    sHtml = sLive;
                }
            }
            catch (Exception ex)
            {
                // fall back to the last synced Text
                BMSCommon.Common.Log("Chat.GetEditorHtmlAsync::eval failed::" + ex.GetType().Name + "::" + ex.Message);
            }
            return sHtml;
        }

        private static bool IsBlankHtml(string sHtml)
        {
            string s = System.Text.RegularExpressions.Regex.Replace(sHtml ?? String.Empty, "<[^>]*>", String.Empty);
            s = s.Replace("&nbsp;", " ");
            return String.IsNullOrWhiteSpace(s);
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            string sMessage = await GetEditorHtmlAsync();
            if (IsBlankHtml(sMessage))
            {
                return;   // never send an empty chat message
            }
            ChatItem ci = new ChatItem();
            ci.Added = DateTime.Now;
            ci.Message = sMessage;
            // sending user is the vatar user
            // 10-10-2026

            ci.UserGuid = AppSession.User.id;
            ci.NickName = await Globalz.GetCachedNickName(AppSession.User.id);
            ci.Avatar = await Globalz.GetCachedAvatar(AppSession.User.id);

            ci.RoomName = chatSettings.GetDeterministicName();
            chatSettings.chats.Add(ci);
            txtMsg.Text = String.Empty;
            // Also clear the browser-side editor (Text may already have been "" on the server, so setting it is not a change).
            txtMsg.Eval("if (this.widget) this.widget.setData('');");
            await BBPAPI.Interface.TicketLogic.InsertChatItem(ci);

            // fire and forget here:
            await PersistNotification(chatSettings.ChatUserGuid1, chatSettings.ChatUserGuid2);


            Searcher s = new Searcher();
            s.RoomName = chatSettings.GetDeterministicName();

            chatSettings.chats = await BBPAPI.Interface.TicketLogic.GetChatItems2(s);

            RenderPage();
        }

        private async void timer1_Tick(object sender, EventArgs e)
        {
            try
            {
                Searcher s = new Searcher();

                s.RoomName = chatSettings.GetDeterministicName();

                int nCt = chatSettings.chats.Count;
                chatSettings.chats = await BBPAPI.Interface.TicketLogic.GetChatItems2(s);
                if (nCt != chatSettings.chats.Count)
                {
                    RenderPage();
                }
            }catch(Exception x)
            {
                BMSCommon.Common.Log(x.Message);
            }


        }
    }
}
