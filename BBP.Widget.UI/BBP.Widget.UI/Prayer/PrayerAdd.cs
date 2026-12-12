using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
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
    public partial class PrayerAdd : Form
    {
        public PrayerAdd()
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

        // todo - change this to be if Sick, Healed, Expired, etc.
        // Todo - add a category for Finance, Demons, Sickness, Revelation.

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


        public async void Init()
        {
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

        private async void btnAdd_Click(object sender, EventArgs e)
        {
            string sError = String.Empty;
            if (txtName.Text.Length < 1) sError = "Subject not set.";
            if (txtDesc.Text.Length < 1) sError = "Body must be typed.";
            if (sError.Length > 1)
            {
                MessageBox.Show(sError, "Error");
                return;
            }
            Prayer p = new Prayer();
            p.UserId = AppSession.User.id;
            p.NickName = await Globalz.GetCachedNickName(p.UserId);
            p.BioURL = await Globalz.GetCachedAvatar(p.UserId);
            p.Subject = txtName.Text;
            p.Body = txtDesc.Text;

            bool f = await BBPAPI.Interface.TicketLogic.AddPrayer(p);
            if (!f)
            {
                MessageBox.Show("Error", "Error");
                return;
            }

            this.Close();
            Application.Update(this);
        }
    }
}
