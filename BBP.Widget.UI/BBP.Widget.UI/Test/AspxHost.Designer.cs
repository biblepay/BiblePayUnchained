namespace BBP.WIDGET.UI
{
    partial class AspxHost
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
            this.aspNetPanel1 = new Wisej.Web.AspNetPanel();
            this.SuspendLayout();
            // 
            // aspNetPanel1
            // 
            this.aspNetPanel1.Location = new System.Drawing.Point(63, 64);
            this.aspNetPanel1.Name = "aspNetPanel1";
            this.aspNetPanel1.PageSource = "Test/AspxDemo.aspx";
            this.aspNetPanel1.Size = new System.Drawing.Size(934, 653);
            this.aspNetPanel1.TabIndex = 0;
            this.aspNetPanel1.Text = "aspNetPanel1";
            this.aspNetPanel1.Click += new System.EventHandler(this.aspNetPanel1_Click);
            // 
            // AspxHost
            // 
            this.ClientSize = new System.Drawing.Size(1071, 780);
            this.Controls.Add(this.aspNetPanel1);
            this.Name = "AspxHost";
            this.Text = "Aspx Host";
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
        private Wisej.Web.TextBox txtMessage;
        private Wisej.Web.AspNetPanel aspNetPanel1;
    }

}
