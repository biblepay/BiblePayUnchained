using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BBPAPI.Interface;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class frmRegister : Form
    {
        public frmRegister()
        {
            InitializeComponent();
        }


        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            try
            {
                // Attempt to create a MailAddress object
                var addr = new MailAddress(email);

                // Ensure the address matches exactly (avoids partial matches)
                return addr.Address.Equals(email, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                // Any exception means invalid format
                return false;
            }
        }

        private async void btnSave_Click(object sender, EventArgs e)
        {
            // verify email does not exist.
            // verify nickname is not in use.
            Repository.RegistrationCheck rc = await Repository.CheckRegistration(txtEmailAddress.Text, txtNickname.Text);
            string sErr = String.Empty;
            if (rc.EmailTaken)
            {
                sErr = "Sorry, this Email address is taken.  Please try a different one.";

            }
            if (rc.NickTaken)
            {
                sErr = "Sorry, this nickname is taken.  Please choose a different one.";
            }

            
            if (txtPassword.Text.Length < 5)
            {
                sErr = "Password too short.";
            }
            if (txtNickname.Text.Length < 2)
            {
                sErr = "Nickname must be populated.";
            }

            if (txtEmailAddress.Text.Length < 5)
            {
                sErr = "Email address must be populated.";
            }
            if (!IsValidEmail(txtEmailAddress.Text))
            {
                sErr = "Email adddress must be valid.";
            }

            int passScore = (int)PasswordAdvisor.CheckStrength(txtPassword.Text);

            if (passScore <= 2)
            {
                sErr = "Password too weak.  Choose another.";
            }

            if (sErr.Length > 0)
            {
                MessageBox.Show(sErr, "Error");
                return;
            }

            // Create new User
            User u = new User();
            u.NickName = txtNickname.Text;  
            u.Email2 = txtEmailAddress.Text;    
            u.PasswordHash = Internal.PasswordHashing.ClientHash(txtPassword.Text);   // P; the API stores the PBKDF2 value
            u.Added = DateTime.Now;
            u.id = Guid.NewGuid().ToString();
            u.Updated = DateTime.Now;

            Repository.PersistUser(u);
            this.Hide();
            MessageBox.Show("Your account has been created.  When convenient, please go to Account Settings and modify your avatar Bio Picture, and, from there, you can also click Verify your Email Address.  Verifying your email is important to prevent your account from being locked.  ");

            BearerToken b = new BearerToken();
            b.EmailAddress = txtEmailAddress.Text;
            b.PasswordHash = Internal.PasswordHashing.ClientHash(txtPassword.Text);

            u = await BBPAPI.Interface.Repository.AuthenticateUser2(b);
            if (u.LoggedIn == false)
            {
                MessageBox.Show("Failed to authenticate user", "Error");
                return;
            }
            AppSession.BBP.SessionID = u.Permissions.SessionID;
            AppSession.User = u;
            Application.MainPage = new BBP.WIDGET.UI.MainMenu();
            this.Close();
            Application.Update(this);

        }
    }
}
