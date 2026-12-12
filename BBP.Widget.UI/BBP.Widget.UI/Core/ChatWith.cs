using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class ChatWithPage : Form
    {
        public ChatWithPage()
        {
            InitializeComponent();
            PopulateChatUsers();
        }

        // Fills "Select the User you would like to Chat With" from the active-user directory
        // (id + nickname only), leaving out the signed-in user.
        private async void PopulateChatUsers()
        {
            try
            {
                List<User> l = await BBPAPI.Interface.Repository.GetActiveUsers();
                string sMe = AppSession.User?.id ?? String.Empty;
                foreach (User u in l.Where(a => a.id != sMe).OrderBy(a => a.NickName))
                {
                    cmbChat.Items.Add(new TicketAdd.DropDownItem { Key = u.id, Value = u.NickName });
                }
                // The list loads after the window is already shown: push it to the browser now.
                Application.Update(this);
            }
            catch (Exception)
            {
                MessageBox.Show("Unable to load the user list right now.", "Chat");
            }
        }

        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.Show();
            Application.Update(this);

        }

        private async void btnChat_Click(object sender, EventArgs e)
        {
            TicketAdd.DropDownItem ddi = cmbChat.SelectedItem as TicketAdd.DropDownItem;
            if (ddi == null || String.IsNullOrEmpty(ddi.Key))
            {
                MessageBox.Show("Please pick a user from the list.", "Chat");
                return;
            }
            ChatPage c = new ChatPage();
            string guid1 = AppSession.User.id;
            string guid2 = ddi.Key;

            await c.DisplayChatPage(guid1, guid2);
        }
    }
}
