using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using System;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class CommentAdd : Form
    {
        public CommentAdd()
        {
            InitializeComponent();
        }

        private string _parentID = null;
        private Form _form = null;
        public void DisplayCommentAdd(string sParentID, string sTitle, Form f)
        {
            _parentID = sParentID;
            this.Text = sTitle;
            this.Show();
            _form = f;
            Application.Update(this);
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            // 10-8-2026
            TicketHistory2 th = new TicketHistory2();
            th.ParentId = _parentID;
            th.Number = Guid.NewGuid().ToString();
            th.Body = txtComments.Text;
            th.AddedBy = AppSession.User.id;
            await BBPAPI.Interface.TicketLogic.AddTicketHistory(th);
            this.Close();
            if (_form != null)
            {
                VideoView v = (VideoView)_form;
                await v.RefreshComments();
            }
        }
    }
}
