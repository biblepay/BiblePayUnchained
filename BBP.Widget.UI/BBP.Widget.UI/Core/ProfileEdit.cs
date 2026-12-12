
using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using BMSCommon.Model;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class ProfileEdit : Form
	{
		public ProfileEdit()
		{
			InitializeComponent();
			Init();
		}
        private FreshUpload _freshUpload = null;

        private void Init()
		{
            txtNickName.Text = AppSession.User.NickName;
            pictureBox1.ImageSource = MainMenu.GetBioURL(AppSession.User.BioURL);
            btnVerifyEmail.Visible = AppSession.User.EmailAddressVerified != 1;
            Application.Update(this);
        }

        private async void btnVerifyEmail_Click(object sender, EventArgs e)
        {
            bool fSent = false;
            try
            {
                fSent = await BBPAPI.Interface.Repository.SendVerificationEmail();
            }
            catch (Exception)
            {
                fSent = false;
            }
            if (fSent)
            {
                MessageBox.Show("We sent a verification link to your e-mail address. It expires in 24 hours.", "Verify E-Mail");
            }
            else
            {
                MessageBox.Show("Unable to send the verification e-mail right now. Please try again later.", "Verify E-Mail");
            }
        }

		private void btnRefresh_Click(object sender, EventArgs e)
		{
			Init();
		}



        public string _msMode = String.Empty;
        private async void btnSend_Click(object sender, EventArgs e)
        {
            User u = AppSession.User;
            u.NickName = txtNickName.Text;
            if (txtPassword.Text.Length > 0)
            {
                u.PasswordHash = Internal.PasswordHashing.ClientHash(txtPassword.Text);   // P; the API stores the PBKDF2 value
                int passScore = (int)PasswordAdvisor.CheckStrength(txtPassword.Text);
                if (txtPassword.Text.Length > 0 && passScore <= 2)
                {
                    string sPassErr = "Password too weak.  Choose another.";
                    MessageBox.Show(sPassErr, "");
                    return;
                }
            }
            else
            {
                u.PasswordHash = AppSession.User.PasswordHash;
            }

            bool f = await BBPAPI.Interface.Repository.PersistUser(u);
            if (!f)
            {
                MessageBox.Show("Unable to Save");
                return;
            }
            else
            {
                MessageBox.Show("Saved");
            }

            this.Close();
        }

        

        private async void upload1_Uploaded(object sender, UploadedEventArgs e)
        {

            for (int i = 0; i < e.Files.Count; i++)
            {
                var file = e.Files[i];
                // Get the uploaded file's stream
                FreshUpload fresh = new FreshUpload(file);
                await fresh.Upload2();
                pictureBox1.ImageSource = "UploadedFiles/" + fresh.Info.Name;
                _freshUpload = fresh;
                AppSession.User.BioURL = _freshUpload.StorjDestinationFull;
            }

            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Update();
            Application.Update(this);
        }

        private void groupBox1_Enter(object sender, EventArgs e)
        {

        }
    }
}
