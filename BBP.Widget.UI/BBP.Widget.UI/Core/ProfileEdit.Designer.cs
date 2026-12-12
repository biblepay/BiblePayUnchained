namespace BBP.WIDGET.UI
{
    partial class ProfileEdit
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Wisej Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.btnSave = new Wisej.Web.Button();
            this.btnVerifyEmail = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.txtPassword = new Wisej.Web.TextBox();
            this.txtNickName = new Wisej.Web.TextBox();
            this.label1 = new Wisej.Web.Label();
            this.pictureBox1 = new Wisej.Web.PictureBox();
            this.upload1 = new Wisej.Web.Upload();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(41, 426);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(188, 59);
            this.btnSave.TabIndex = 4;
            this.btnSave.Text = "Save Profile";
            this.btnSave.Click += new System.EventHandler(this.btnSend_Click);
            //
            // btnVerifyEmail
            //
            this.btnVerifyEmail.Location = new System.Drawing.Point(250, 426);
            this.btnVerifyEmail.Name = "btnVerifyEmail";
            this.btnVerifyEmail.Size = new System.Drawing.Size(235, 59);
            this.btnVerifyEmail.TabIndex = 5;
            this.btnVerifyEmail.Text = "Verify My E-Mail";
            this.btnVerifyEmail.Click += new System.EventHandler(this.btnVerifyEmail_Click);
            //
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.txtPassword);
            this.groupBox1.Controls.Add(this.txtNickName);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.pictureBox1);
            this.groupBox1.Controls.Add(this.upload1);
            this.groupBox1.Controls.Add(this.btnSave);
            this.groupBox1.Controls.Add(this.btnVerifyEmail);
            this.groupBox1.Location = new System.Drawing.Point(27, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(1163, 491);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "Your Profile";
            this.groupBox1.Enter += new System.EventHandler(this.groupBox1_Enter);
            // 
            // txtPassword
            // 
            this.txtPassword.InputType.Type = Wisej.Web.TextBoxType.Password;
            this.txtPassword.LabelText = "Password:";
            this.txtPassword.Location = new System.Drawing.Point(534, 121);
            this.txtPassword.Name = "txtPassword";
            this.txtPassword.Size = new System.Drawing.Size(450, 50);
            this.txtPassword.TabIndex = 18;
            // 
            // txtNickName
            // 
            this.txtNickName.LabelText = "Nick Name:";
            this.txtNickName.Location = new System.Drawing.Point(534, 30);
            this.txtNickName.Multiline = true;
            this.txtNickName.Name = "txtNickName";
            this.txtNickName.Size = new System.Drawing.Size(450, 60);
            this.txtNickName.TabIndex = 1;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(41, 30);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(4, 15);
            this.label1.TabIndex = 8;
            // 
            // pictureBox1
            // 
            this.pictureBox1.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/user.svg";
            this.pictureBox1.Location = new System.Drawing.Point(41, 51);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(444, 238);
            this.pictureBox1.SizeMode = Wisej.Web.PictureBoxSizeMode.StretchImage;
            // 
            // upload1
            // 
            this.upload1.Location = new System.Drawing.Point(41, 295);
            this.upload1.Name = "upload1";
            this.upload1.Size = new System.Drawing.Size(444, 41);
            this.upload1.TabIndex = 7;
            this.upload1.Text = "Upload Image";
            this.upload1.Uploaded += new Wisej.Web.UploadedEventHandler(this.upload1_Uploaded);
            // 
            // ProfileEdit
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1227, 644);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "ProfileEdit";
            this.Text = "My Profile";
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.Button btnSave;
        private Wisej.Web.Button btnVerifyEmail;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Upload upload1;
        private Wisej.Web.PictureBox pictureBox1;
        private Wisej.Web.Label label1;
        private Wisej.Web.TextBox txtNickName;
        private Wisej.Web.TextBox txtPassword;
    }
}
