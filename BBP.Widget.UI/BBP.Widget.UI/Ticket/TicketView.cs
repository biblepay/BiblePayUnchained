using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Resources;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using static BBP.WIDGET.UI.TicketAdd;


namespace BBP.WIDGET.UI
{
    public partial class TicketView : Form
    {
        public TicketView()
        {
            InitializeComponent();
        }


        public void Init()
        {
            TicketAdd.PopulateDisposition(cmbDisposition);
            bool f1 = TicketAdd.PopulateUsers(cmbAssignTo).Result;
        }


        public static async Task<List<ThreadedReply>> MapHistoryToThreadedReply(string id)
        {
            Searcher s1 = new Searcher();
            s1.id = id;
            List<TicketHistory2> l = await BBPAPI.Interface.TicketLogic.GetTicketHistory(s1);
            List<ThreadedReply> replies = new List<ThreadedReply>();
            foreach(TicketHistory2 th in l)
            {
                ThreadedReply tr = new ThreadedReply();
                tr.ParentID = th.ParentId;
                tr.Subject = th.Disposition;
                tr.Body = th.Body;
                tr.UserID = th.AddedBy;
                tr.Added = th.Added;
                tr.UserAvatar = await Globalz.GetCachedAvatar(tr.UserID);
                tr.UserNickName = await Globalz.GetCachedNickName(tr.UserID);
                replies.Add(tr);
            }
            return replies;
        }

        private Ticket2 _ticket = null;
        public async void DisplayTicket(string id)
        {
            Init();

            Searcher s = new Searcher();
            s.id = id;
            List<Ticket2> l = await BBPAPI.Interface.TicketLogic.GetTickets(s);
            if (l.Count > 0)
            {
                txtAddedBy.Text = await Globalz.GetCachedNickName(l[0].AddedBy);
                txtName.Text = l[0].Name;
                htmlpanelDesc.Html = "<style>padding:20px;</style>" + Internal.HtmlSafe.Rich(l[0].Description);
                
                TicketAdd.SetIndexByValue(cmbDisposition, l[0].Disposition);
                TicketAdd.SetIndexByKey(cmbAssignTo, l[0].AssignedTo);
                _ticket = l[0];
            }
            List<ThreadedReply> th = await MapHistoryToThreadedReply(s.id);
            Topic t = new Topic();
            t.id = s.id;
            t.Replies = th;
            userControlThreadedReply1.DisplayContent(t, userControlThreadedReply1.Width, 
                userControlThreadedReply1.Height);


            this.Show();
            Application.Update(this);
        }

        private async void btnAssign_Click(object sender, EventArgs e)
        {
            string sError = String.Empty;
            if (cmbAssignTo.SelectedIndex == -1) sError = "Ticket not assigned.";
            if (cmbDisposition.SelectedIndex == -1) sError = "Disposition not set.";
            if (txtBodyHistory.Text.Length < 1) sError = "Body not set.";
            if (sError.Length > 1)
            {
                MessageBox.Show(sError, "Error");
                return;
            }

            // Add TicketHistory.
            TicketHistory2 th =  new TicketHistory2();
            th.ParentId = _ticket.id;
            th.Number = _ticket.Number;
            th.Body = txtBodyHistory.Text;
            th.AssignedTo = ((DropDownItem)cmbAssignTo.SelectedItem).Key;
            th.Disposition = cmbDisposition.Text;
            th.AddedBy = AppSession.User.id;
            await BBPAPI.Interface.TicketLogic.AddTicketHistory(th);
            this.Close();
            Application.Update(this);

        }
    }
}
