using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class TicketDashboard : Form
    {
        public TicketDashboard()
        {
            InitializeComponent();
            bool f = Init().GetAwaiter().GetResult();
        }


        private async Task<bool> Init()
        {
            string sTable = "<table border=2 cellpadding='10' style='border-collapse:collapse;' width=100%><tr><th>Ticket Num<th>Name<th>Added By<th>Assigned To<th>Disposition</tr>";

            Searcher s = new Searcher();
            s.AssignedTo = AppSession.User.id;

            List<Ticket2> l = await BBPAPI.Interface.TicketLogic.GetTickets(s);
            foreach (Ticket2 ticket in l)
            {
                string sAnchor = "<a href='' id='" + Internal.HtmlSafe.Enc(ticket.id) + "'>" + ticket.Number.ToString() + "</a>";
                string AddedBy = await Globalz.GetCachedNickName(ticket.AddedBy);
                string AssignedTo = await Globalz.GetCachedNickName(ticket.AssignedTo);

                string sRow = "<tr><td>" + sAnchor + "<td>"
                    + Internal.HtmlSafe.Enc(ticket.Name) + "<td>"
                    + Internal.HtmlSafe.Enc(AddedBy)
                    + "<td>" + Internal.HtmlSafe.Enc(AssignedTo) + "<td>" + Internal.HtmlSafe.Enc(ticket.Disposition)
                    + "</tr>";
                //sRow += "<tr><td colspan=4>" + ticket.Description + "</td></tr>";
                sTable += sRow;
            }
            sTable += "</table>";
            htmlPanel1.Html = sTable;
            return true;
        }
        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.Show();
            Application.Update(this);

        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            TicketAdd ta = new TicketAdd();
            ta.Show();
        }

        private void htmlPanel1_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sID = e.Element.GetValue("id");
            TicketView tv = new TicketView();
            if (sID != String.Empty)
            {
                tv.DisplayTicket(sID);
                tv.Left = 250;
                tv.Top = 0;
            }
 
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await Init();
            Application.Update(this);
        }
    }
}
