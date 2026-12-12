namespace BBP.WIDGET.UI
{
    partial class MessagePage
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
            this.txtMessage = new Wisej.Web.TextBox();
            this.SuspendLayout();
            // 
            // txtMessage
            // 
            this.txtMessage.Location = new System.Drawing.Point(22, 39);
            this.txtMessage.Multiline = true;
            this.txtMessage.Name = "txtMessage";
            this.txtMessage.ReadOnly = true;
            this.txtMessage.Size = new System.Drawing.Size(545, 400);
            this.txtMessage.TabIndex = 0;
            this.txtMessage.Text = "Message Goes Here";
            // 
            // MessagePage
            // 
            this.ClientSize = new System.Drawing.Size(603, 489);
            this.Controls.Add(this.txtMessage);
            this.Name = "MessagePage";
            this.Text = "Message Page 1.0";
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
        private Wisej.Web.TextBox txtMessage;
    }

}
