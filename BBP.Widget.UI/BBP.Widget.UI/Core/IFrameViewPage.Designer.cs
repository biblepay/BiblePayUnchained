namespace BBP.WIDGET.UI
{
    partial class IFrameViewPage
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
            this.iFramePanel1 = new Wisej.Web.IFramePanel();
            this.SuspendLayout();
            // 
            // iFramePanel1
            // 
            this.iFramePanel1.Location = new System.Drawing.Point(3, 14);
            this.iFramePanel1.Name = "iFramePanel1";
            this.iFramePanel1.Size = new System.Drawing.Size(1491, 934);
            this.iFramePanel1.TabIndex = 0;
            this.iFramePanel1.Text = "iFramePanel1";
            // 
            // HTMLViewPage
            // 
            this.ClientSize = new System.Drawing.Size(1497, 951);
            this.Controls.Add(this.iFramePanel1);
            this.Name = "HTMLViewPage";
            this.Text = "HTML Panel 1.0";
            this.ResumeLayout(false);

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
        private Wisej.Web.IFramePanel iFramePanel1;
    }

}
