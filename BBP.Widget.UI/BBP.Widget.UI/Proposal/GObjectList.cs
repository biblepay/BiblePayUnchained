using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;
using Wisej.Ext.ClientClipboard;
using BBP.ModelNew.Shared;

namespace BBP.WIDGET.UI
{
    public partial class GObjectList : Form
    {
        public GObjectList()
        {
            InitializeComponent();
            bool f = Init().GetAwaiter().GetResult();
        }


        private string GetButton(string sParentID, string sID, string sIcon, string sTitle, 
            string sDataType, string sFillColor, string sBackColor)
        {
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";
            string sCSS = sFillColor == String.Empty && sBackColor==String.Empty ? "" : " style='color:" 
                + sFillColor + "; background-color:" + sBackColor + "' ";

            string sBtn = "<button parentid='" + sParentID + "' datatype='" + sDataType + "' id='" + sID + "' title='" + sTitle 
                + "' aria-label='" + sTitle + "'><img parentid='" + sParentID + "' datatype='" + sDataType + "' src='" 
                + sBase + sIcon + "' " + sCSS + " width=25 height=25 /> </button>&nbsp;";
            return sBtn;
        }
        private async Task<bool> Init()
        {

            string sChain = 1==0 ? "test" : "main";
            User u0 = AppSession.User;

            List<GObject> gob = await BBPAPI.Interface.TicketLogic.GetGObjectInfo();

            gob = gob.Where(a => a.CreationDate > DateTime.Now.AddDays(-30) && a.ObjectType == 2).ToList();
            gob = gob.OrderByDescending(a => a.CreationTime).ToList();

            string sTable = "<table border=2 cellpadding='10' style='border-collapse:collapse;border-radius:12px;' width=100%>"
                + "<tr><th>CreationDate<th >DataString<th>Yes Ct<th>No Ct<th>Hash<th>Action</tr>";

           
            // 11-14-2026

            int i = 0;
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";

            foreach (GObject g in gob)
            {
                i++;

                string sThumbUpIcon = 1==1 ? "thumbs-up.svg" : "thumbs-o-up.svg";
                string sThumbDownIcon = 1==1 ? "thumbs-down.svg" : "thumbs-o-down.svg";

                string sCluster = GetButton(g.Hash, "btnYes", sThumbUpIcon, "Vote Yes", "liked", "Red", "")
                    + GetButton(g.Hash, "btnDislike", sThumbDownIcon, "Vote No", "disliked", "Red", "");

                string sRow = "<tr style='background-color:lightgrey;'>"
                    + "<td>" + g.CreationDate.ToString()
                    + "<td style='font-size:8px;' width=40%><textarea cols=120 rows=10>" + Internal.HtmlSafe.Enc(g.DataString) + "</textarea>"
                    + "<td>" + g.YesCount.ToString() 
                    + "<td>" + g.NoCount.ToString()
                    +"<td style='font-size:5px;'>" + g.Hash  + ""
                    +"<td>" + sCluster
                    + "</tr>";

                sTable += sRow;
            }
            sTable += "</table>";
            htmlPanel1.Html = sTable;
            return true;
        }

        protected string GetVote(string ID, string sAction)
        {
            if (ID == "")
            {
                string sData = "(N/A)";
                return sData;
            }
            string sNarr = "gobject vote-many " + ID + " funding " + sAction;
            return sNarr;
        }
        private async void htmlPanel1_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sID = e.Element.GetValue("id");
            string sDataType = e.Element.GetValue("datatype");
            string sParentID = e.Element.GetValue("parentid");

            if (sDataType != String.Empty)
            {
                if (sID == String.Empty)
                {
                    MessageBox.Show("Sorry, the proposal must be submitted first.");
                    return;
                }
                Like l = new Like();
                l.parentid = sID;
                l.DataType = sDataType;
                l.userid = AppSession.User.id;
                if (sDataType == "liked")
                {
                    string sVote = GetVote(sID, "yes");
                    await ClientClipboard.WriteTextAsync(sVote);
                    AlertBox.Show("Run the command from BiblePay RPC console.  Copied to clipboard.");
                }
                else if (sDataType == "disliked")
                {
                    string sVote = GetVote(sID, "no");
                    await ClientClipboard.WriteTextAsync(sVote);
                    AlertBox.Show("Run the command from BiblePay RPC console.  Copied to clipboard.");
                }
            }
 
        }

    }
}
