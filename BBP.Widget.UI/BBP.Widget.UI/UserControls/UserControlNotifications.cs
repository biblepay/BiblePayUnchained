using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using Wisej.Web.Markup;

namespace BBP.WIDGET.UI
{


    public partial class UserControlNotifications : Wisej.Web.UserControl
    {


        public UserControlNotifications()
        {
            InitializeComponent();
        }

       
        private void UserControl_MyEvent(object sender,  Wisej.Web.WidgetEventArgs e)
        {
            // Handle the event here
            this.Text = "Event fired from JS: " + e.Data[0].ToString();
        }
        private void OnMyCustomEvent(Wisej.Web.WidgetEventArgs e)
        {
            // Retrieve the data sent from JavaScript
            var message = e.Data["message"]?.ToString();
            var value = Convert.ToInt32(e.Data["value"]);

            AlertBox.Show($"Received: {message} (Value: {value})");
        }



        private Topic _topic = null;
        public async Task DisplayContent(Topic c, int width, int height)
        {
            Searcher s = new Searcher();
            s.id = AppSession.User.id;
            List<Notification> l = await BBPAPI.Interface.Core.GetNotifications(s);

            this.Height = height;
            this.Width = width;
            this.htmlPanel1.Height = height;
            this.htmlPanel1.Width = width;

            // First - ability to add a comment.
            int Y = 0;
            // then the threaded replies.
            string s1 = "style='border-bottom: 1px solid black;text-align:left;'";
            string sTable = "<table border=0 width=100%><tr><th colspan=3 " + s1 + ">&nbsp;&nbsp;&nbsp;User<th " + s1+ ">Added"
                +"<th width=50% " + s1 + ">Activity</tr>";

            foreach(Notification n in l)
            {
                string sRow = "<tr>   <td>&nbsp;<td>" 
                    + Internal.HtmlSafe.Enc(n.UserNickName) + " <td><img src='"
                    + Internal.HtmlSafe.Enc(n.UserAvatar) + "' width=80 height=80>  <td>"
                    + n.Added.ToShortDateString()
                    + "<td width=50%><a href=# data='" + Internal.HtmlSafe.Enc(n.Link) + "'>" + Internal.HtmlSafe.Enc(n.Body) + "</a></tr>";
                // 10-9-2026  - decipher type and link make a link label to take you to the place.

                sTable += sRow;
            }
            sTable += "</table>";
            htmlPanel1.Html = sTable;

            htmlPanel1.Call("scrollToY", 0);
            timerCloser.Enabled = true;
            htmlPanel1.BackColor = Color.WhiteSmoke;

        }





        [Description("Sets the id of the parent")]
        public string parentid
        {
            get { return this._parentid; }
            set
            {
                if (this._parentid != value)
                {
                    this._parentid = value;
                }
            }
        }
        private string _parentid = String.Empty;


        [Description("Sets the id of the User")]
        public string UserID
        {
            get { return this._userid; }
            set
            {
                this._userid = value;
            }
        }
        private string _userid = String.Empty;


        private bool expired = false;
        private void timerCloser_Tick(object sender, EventArgs e)
        {
            expired = true;
        }

        private async void htmlPanel1_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sData = Utils.ExtractXML2(e.Element, "data=\"", "\"");
            string[] vData = sData.Split("|");
            if (vData.Length > 2)
            {
                string sAction = vData[0];
                string sG1 = vData[1];
                string sG2 = vData[2];
                if (sAction == "CHAT")
                {
                    ChatPage c = new ChatPage();
                    //string guid1 = AppSession.User.id;
                    //string guid2 = ((DropDownItem)cmbChat.SelectedItem).Key;
                    await c.DisplayChatPage(sG1, sG2);
                }
            }

        }

        private void htmlPanel1_MouseLeave(object sender, EventArgs e)
        {
            if (expired)
            {
                this.Hide();
            }
        }
    }
    


}
