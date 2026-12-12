using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class TicketAdd : Form
    {
        public TicketAdd()
        {
            InitializeComponent();

            this.txtDesc.Options.toolbar = new object[]
            {
                new object[] { "Smiley", "Bold", "Italic", "Underline", "Strike" },
                new object[] { "NumberedList", "BulletedList", "Outdent", "Indent" },
            };
            this.txtDesc.ShowFooter = false;

            txtDesc.Text = "";

            Init();
        }

        public static void PopulateDisposition(ComboBox cb)
        {
            cb.Items.Add("Change Request");
            cb.Items.Add("Programming");
            cb.Items.Add("Code Review");
            cb.Items.Add("Test");
            cb.Items.Add("Release to Test");
            cb.Items.Add("Release to Production");
            cb.Items.Add("Customer Acceptance");
            cb.Items.Add("Closed");

            cb.SelectedIndex = 0;
        }

        public static void SetIndexByKey(ComboBox cb, string sKey)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                DropDownItem ddi = (DropDownItem)cb.Items[i];
                if (ddi.Key == sKey)
                {
                    cb.SelectedIndex = i;
                }
            }
        }

        public static void SetIndexByValue(ComboBox cb, string sValue)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                object i1 = cb.Items[i];
                if (i1.ToString() == sValue)
                {
                    cb.SelectedIndex = i;
                }
            }
        }

        public static async Task<bool> PopulateUsers(ComboBox cb)
        {
            List<User> l = await BBPAPI.Interface.Repository.GetActiveUsers();
            foreach (User u in l)
            {
                cb.Items.Add(new DropDownItem { Key = u.id, Value = u.NickName });
            }
            return true;
        }
        public async void Init()
        {
            PopulateDisposition(cmbDisposition);

            await PopulateUsers(cmbAssignTo);

            txtName.Focus();

        }
        public class DropDownItem
        {
            public string Key { get; set; } = String.Empty;
            public string Value { get; set; } = String.Empty;

            public override string ToString()
            {
                return Value ?? Key; // Show Value if set, otherwise Key
            }

        }
        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.Show();
            Application.Update(this);
        }

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            string sError = String.Empty;
            if (cmbAssignTo.SelectedIndex == -1) sError = "Ticket not assigned.";
            if (cmbDisposition.SelectedIndex == -1) sError = "Disposition not set.";
            if (txtName.Text.Length < 1) sError = "Name not set.";
            if (txtDesc.Text.Length < 1) sError = "Body must be typed.";
            if (sError.Length > 1)
            {
                MessageBox.Show(sError, "Error");
                return;
            }
            Ticket2 t = new Ticket2();
            t.AssignedTo = ((DropDownItem)cmbAssignTo.SelectedItem).Key;
            t.Disposition = cmbDisposition.Text;
            t.Name = txtName.Text;
            t.Description = txtDesc.Text;
            t.AddedBy = AppSession.User.id;

            t.id = Guid.NewGuid().ToString();
            Ticket2 tHighest = await BBPAPI.Interface.TicketLogic.GetHighestTicketNum();
            t.Number = tHighest.Number;
            await BBPAPI.Interface.TicketLogic.AddTicket(t);

            this.Close();
            Application.Update(this);
        }
    }
}
