namespace BBP.WIDGET.UI
{
    partial class frmRegister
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

        #region Wisej.NET Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.txtEmailAddress = new Wisej.Web.TextBox();
            this.txtPassword = new Wisej.Web.TextBox();
            this.btnSave = new Wisej.Web.Button();
            this.txtNickname = new Wisej.Web.TextBox();
            this.SuspendLayout();
            // 
            // txtEmailAddress
            // 
            this.txtEmailAddress.LabelText = "E-Mail Address:";
            this.txtEmailAddress.Location = new System.Drawing.Point(12, 46);
            this.txtEmailAddress.Name = "txtEmailAddress";
            this.txtEmailAddress.Size = new System.Drawing.Size(297, 50);
            this.txtEmailAddress.TabIndex = 0;
            // 
            // txtPassword
            // 
            this.txtPassword.InputType.Type = Wisej.Web.TextBoxType.Password;
            this.txtPassword.LabelText = "Password:";
            this.txtPassword.Location = new System.Drawing.Point(12, 102);
            this.txtPassword.Name = "txtPassword";
            this.txtPassword.Size = new System.Drawing.Size(297, 50);
            this.txtPassword.TabIndex = 1;
            // 
            // btnSave
            // 
            this.btnSave.Location = new System.Drawing.Point(12, 303);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(161, 46);
            this.btnSave.TabIndex = 2;
            this.btnSave.Text = "Save";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // txtNickname
            // 
            this.txtNickname.LabelText = "NickName:";
            this.txtNickname.Location = new System.Drawing.Point(12, 181);
            this.txtNickname.Name = "txtNickname";
            this.txtNickname.Size = new System.Drawing.Size(297, 50);
            this.txtNickname.TabIndex = 3;
            // 
            // Reigster
            // 
            this.ClientSize = new System.Drawing.Size(603, 489);
            this.Controls.Add(this.txtNickname);
            this.Controls.Add(this.btnSave);
            this.Controls.Add(this.txtPassword);
            this.Controls.Add(this.txtEmailAddress);
            this.Name = "Reigster";
            this.Text = "Register";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Wisej.Web.Button btnBEP20Wallet;
        private Wisej.Web.Button btnExchange;
        private Wisej.Web.Button btnBBPWallet;
        private Wisej.Web.Button btnMintCoins;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Label label2;
        private Wisej.Web.Label label1;
        private Wisej.Web.Button button1;
        private Wisej.Web.TaskBar taskBar1;
        private Wisej.Web.Button btnPortfolioBuilder;
        private Wisej.Web.Button btnOptionTools;
        private UserControlConnectToMetaMask userControlConnectToMetaMask1;
        private Wisej.Web.TextBox txtEmailAddress;
        private Wisej.Web.TextBox txtPassword;
        private Wisej.Web.Button btnSave;
        private Wisej.Web.TextBox txtNickname;
    }

}
