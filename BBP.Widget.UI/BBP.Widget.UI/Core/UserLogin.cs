using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Text;
using System.Windows.Input;
using Wisej.Core;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;


namespace BBP.WIDGET.UI
{
    public partial class UserLogin : Page
    {
        public UserLogin()
        {
            InitializeComponent();
        }

        
        

        private async void btnLogin_Click(object sender, EventArgs e)
        {

            BearerToken b = new BearerToken();
            b.EmailAddress = txtUserName.Text;


            // Password V2: send P = SHA256("BBPV2" + password), never the password or the old SHA256(password).
            b.PasswordHash = Internal.PasswordHashing.ClientHash(txtPassword.Text);
            bool fResetKey = txtPassword.Text.Length == 128;
            if (fResetKey)
            {
                b.HexGuid = txtPassword.Text;   // the temporary password from the reset email
            }
            User u = await BBPAPI.Interface.Repository.AuthenticateUser2(b);

            if (u != null && u.LoggedIn == true)
            {

                AppSession.BBP.SessionID = u.Permissions.SessionID;
                AppSession.User = u;
                Application.MainPage = new BBP.WIDGET.UI.MainMenu();
                Application.Update(this);

                BMSCommon.Common.Log("1001 user logged in");   // (never log the session token)
                if (fResetKey)
                {
                    // Signed in with the emailed temporary password: set a new one right away.
                    MessageBox.Show("You signed in with a temporary password. Please choose a new password now.", "New Password");
                    ProfileEdit p = new ProfileEdit();
                    p.Show();
                }
            }
            else if (u != null && u.Permissions != null && u.Permissions.SessionID == Internal.PasswordHashing.ResetRequired)
            {
                MessageBox.Show("For your security we upgraded how passwords are stored. Please click 'Reset Password' "
                    + "to receive a temporary password by e-mail, sign in with it, and then choose a new password.", "Password Reset Required");
            }
            else
            {
                MessageBox.Show("Invalid credentials");
            }
        }

        private async void btnResetPassword_Click(object sender, EventArgs e)
        {

            // The API finds the account and emails the temporary password itself.
            // Called synchronously (like Log In) so the message box below goes back in this same response. With
            // `async` + `await`, Wisej had already answered the click, and the box only appeared on the next action.
            bool fSent = false;
            try
            {
                fSent = await BBPAPI.Interface.Repository.RequestPasswordReset(txtUserName.Text);
            }
            catch (Exception)
            {
                fSent = false;
            }
            if (!fSent)
            {
                MessageBox.Show("Failure", "Cannot reset password");
                return;
            }
            string sTitle = "If there is an account associated with this e-mail address, you should receive a temporary password immediately.";

            MessageBox.Show(sTitle, "Reset Password");

            //mp1.Show();
                        //mp1.DisplayMessagePage(sTitle, "Reset Password");
                        //this.Hide();
            Application.Update(this);
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            this.Enabled = false;
            this.Hide();

            frmRegister fr = new frmRegister();
            fr.Show();


        }
    }
}
