using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Permissions;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class PrayerList : Form
    {
        public PrayerList()
        {
            InitializeComponent();
            bool f = Init().GetAwaiter().GetResult();
        }


        private string GetButton(string sParentID, string sID, string sIcon, string sTitle, string sDataType, string sFillColor, string sBackColor, int iCount)
        {
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";
            string sCSS = sFillColor == String.Empty && sBackColor==String.Empty ? "" : " style='color:" + sFillColor + "; background-color:" + sBackColor + "' ";

            string sBtn = "<button parentid='" + sParentID + "' datatype='" + sDataType + "' id='" + sID + "' title='" + sTitle 
                + "' aria-label='" + sTitle + "'><img parentid='" + sParentID + "' datatype='" + sDataType + "' src='" 
                + sBase + sIcon + "' " + sCSS + " width=25 height=25 /> <b>" + iCount.ToString() + "</b></button>&nbsp;";
            return sBtn;
        }
        private async Task<bool> Init()
        {
            Searcher s = new Searcher();
            //s.AssignedTo = AppSession.User.id;
            s.UserID = AppSession.User.id;

            List<Prayer> l = await BBPAPI.Interface.TicketLogic.GetPrayers(s);
            int i = 0;
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";
            // thumbs-o-up, thumbs-o-down, thumbs-up, thumbs-down
            // pbNotifications.ForeColor = System.Drawing.Color.Orange;
            string sHTML = String.Empty;
            foreach (Prayer p in l)
            {
                i++;

                string sFireColor = p.MyPrayedCount > 0 ? "orange" : "";
                string sUpColor = p.MyLikeCount > 0 ? "black" : "";
                string sDownColor = p.MyLikeCount < 0 ? "black" : "";

                string sFireIcon = p.MyPrayedCount > 0 ? "fire.svg" : "fire.svg";
                string sThumbUpIcon = p.MyLikeCount > 0 ? "thumbs-up.svg" : "thumbs-o-up.svg";
                string sThumbDownIcon = p.MyLikeCount < 0 ? "thumbs-down.svg" : "thumbs-o-down.svg";

                string sCluster = GetButton(p.id, "btnPrayed", sFireIcon, "I Prayed", "prayed", "",  sFireColor, p.PrayedCount)
                    + GetButton(p.id, "btnLike", sThumbUpIcon, "I Like", "liked", sUpColor, "", p.LikeCount)
                    + GetButton(p.id, "btnDislike", sThumbDownIcon, "I Dislike", "disliked", sDownColor, "", p.DislikeCount);
                string sTable = "<table border=2 cellpadding='10' style='border-collapse:collapse;border-radius:12px;' width=100%>"
                + "<tr><th>Num<th>Added<th>Added By<th>Subject<th>Action</tr>";


                string sRow = "<tr style='background-color:lightgrey;'><td>" + i.ToString() + "<td>" 
                    + p.Added.ToShortDateString() + "<td>" 
                    + "<img src='" + Internal.HtmlSafe.Enc(await Globalz.GetCachedAvatar(p.UserId))
                    + "' width=50 height=50> " + Internal.HtmlSafe.Enc(p.NickName)
                    + "<td width=50%><b>" + Internal.HtmlSafe.Enc(p.Subject) + "</b><td>" + sCluster
                    + "</tr>";
                sRow += "<tr><td colspan=5>" + Internal.HtmlSafe.Rich(p.Body) + "</td></tr>\r\n";

                sTable += sRow;
                sTable += "</table><br>";
                sHTML += sTable;
            }
            htmlPanel1.Html = sHTML;

            return true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            PrayerAdd ta = new PrayerAdd();
            ta.Show();
        }

        private async void htmlPanel1_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sID = e.Element.GetValue("id");
            string sDataType = e.Element.GetValue("datatype");
            string sParentID = e.Element.GetValue("parentid");

            TicketView tv = new TicketView();
            if (sID != String.Empty && sDataType != String.Empty)
            {
                Like l = new Like();
                l.parentid = sID;
                l.DataType = sDataType;
                l.userid = AppSession.User.id;
                if (sDataType == "prayed")
                {
                    l.LikeCount = 1;
                }
                else if (sDataType=="liked")
                {
                    l.LikeCount = 1;

                }
                else if (sDataType == "disliked")
                {
                    l.DataType = "liked";
                    l.LikeCount = -1;

                }
                if (l.LikeCount != 0)
                {
                    await BBPAPI.Interface.TicketLogic.AddLike(l);
                    await Init();
                    Application.Update(this);

                }
            }
 
        }

    }
}
