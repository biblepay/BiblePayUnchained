namespace BBP.WIDGET.UI
{
    partial class ChatWithPage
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
            this.cmbChat = new Wisej.Web.ComboBox();
            this.btnChat = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // cmbChat
            // 
            this.cmbChat.LabelText = "Select the User you would like to Chat With:";
            this.cmbChat.Location = new System.Drawing.Point(19, 54);
            this.cmbChat.Name = "cmbChat";
            this.cmbChat.Size = new System.Drawing.Size(530, 58);
            this.cmbChat.TabIndex = 0;
            // 
            // btnChat
            // 
            this.btnChat.Location = new System.Drawing.Point(19, 136);
            this.btnChat.Name = "btnChat";
            this.btnChat.Size = new System.Drawing.Size(114, 32);
            this.btnChat.TabIndex = 1;
            this.btnChat.Text = "Chat";
            this.btnChat.Click += new System.EventHandler(this.btnChat_Click);
            // 
            // ChatWithPage
            // 
            this.ClientSize = new System.Drawing.Size(603, 489);
            this.Controls.Add(this.btnChat);
            this.Controls.Add(this.cmbChat);
            this.Name = "ChatWithPage";
            this.Text = "Chat With Who?";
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
        private Wisej.Web.ComboBox cmbChat;
        private Wisej.Web.Button btnChat;
    }

}
