namespace BBP.WIDGET.UI
{
    partial class ProphecyRoom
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
            this.userControlImageGallery1 = new BBP.WIDGET.UI.UserControlImageGallery();
            this.SuspendLayout();
            // 
            // userControlImageGallery1
            // 
            this.userControlImageGallery1.Location = new System.Drawing.Point(12, 19);
            this.userControlImageGallery1.Name = "userControlImageGallery1";
            this.userControlImageGallery1.Size = new System.Drawing.Size(1369, 731);
            this.userControlImageGallery1.TabIndex = 0;
            // 
            // ProphecyRoom
            // 
            this.ClientSize = new System.Drawing.Size(1403, 772);
            this.Controls.Add(this.userControlImageGallery1);
            this.Name = "ProphecyRoom";
            this.Text = "Prophecy Room";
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
        private UserControlImageGallery userControlImageGallery1;
    }

}
