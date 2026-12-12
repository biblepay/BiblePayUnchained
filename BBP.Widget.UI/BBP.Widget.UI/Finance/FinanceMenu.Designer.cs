namespace BBP.WIDGET.UI
{
    partial class FinanceMenu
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
            this.label3 = new Wisej.Web.Label();
            this.ucMetaMask = new BBP.WIDGET.UI.UserControlConnectToMetaMask();
            this.label4 = new Wisej.Web.Label();
            this.btnBEP20Wallet2 = new Wisej.Web.Button();
            this.btnExchange2 = new Wisej.Web.Button();
            this.btnMintCoins2 = new Wisej.Web.Button();
            this.btnNativeBBPWallet2 = new Wisej.Web.Button();
            this.btnBEP20NativeBridge2 = new Wisej.Web.Button();
            this.btnPortfolioBuilder2 = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(33, 46);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(161, 15);
            this.label3.TabIndex = 0;
            this.label3.Text = "First connect to MetaMask:";
            // 
            // ucMetaMask
            // 
            this.ucMetaMask.Location = new System.Drawing.Point(33, 67);
            this.ucMetaMask.Name = "ucMetaMask";
            this.ucMetaMask.Size = new System.Drawing.Size(131, 46);
            this.ucMetaMask.TabIndex = 1;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(33, 157);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(146, 15);
            this.label4.TabIndex = 2;
            this.label4.Text = "Then enter these rooms:";
            // 
            // btnBEP20Wallet2
            // 
            this.btnBEP20Wallet2.Location = new System.Drawing.Point(34, 195);
            this.btnBEP20Wallet2.Name = "btnBEP20Wallet2";
            this.btnBEP20Wallet2.Size = new System.Drawing.Size(129, 53);
            this.btnBEP20Wallet2.TabIndex = 3;
            this.btnBEP20Wallet2.Text = "BEP-20 Wallet";
            this.btnBEP20Wallet2.Click += new System.EventHandler(this.btnBEP20Wallet2_Click);
            // 
            // btnExchange2
            // 
            this.btnExchange2.Location = new System.Drawing.Point(33, 266);
            this.btnExchange2.Name = "btnExchange2";
            this.btnExchange2.Size = new System.Drawing.Size(129, 53);
            this.btnExchange2.TabIndex = 4;
            this.btnExchange2.Text = "Exchange";
            this.btnExchange2.Click += new System.EventHandler(this.btnExchange2_Click);
            // 
            // btnMintCoins2
            // 
            this.btnMintCoins2.Location = new System.Drawing.Point(33, 336);
            this.btnMintCoins2.Name = "btnMintCoins2";
            this.btnMintCoins2.Size = new System.Drawing.Size(129, 53);
            this.btnMintCoins2.TabIndex = 5;
            this.btnMintCoins2.Text = "Mint Coins";
            this.btnMintCoins2.Click += new System.EventHandler(this.btnMintCoins2_Click);
            // 
            // btnNativeBBPWallet2
            // 
            this.btnNativeBBPWallet2.Location = new System.Drawing.Point(193, 195);
            this.btnNativeBBPWallet2.Name = "btnNativeBBPWallet2";
            this.btnNativeBBPWallet2.Size = new System.Drawing.Size(129, 53);
            this.btnNativeBBPWallet2.TabIndex = 6;
            this.btnNativeBBPWallet2.Text = "Native BBP Wallet";
            this.btnNativeBBPWallet2.Click += new System.EventHandler(this.btnNativeBBPWallet2_Click);
            // 
            // btnBEP20NativeBridge2
            // 
            this.btnBEP20NativeBridge2.Location = new System.Drawing.Point(193, 266);
            this.btnBEP20NativeBridge2.Name = "btnBEP20NativeBridge2";
            this.btnBEP20NativeBridge2.Size = new System.Drawing.Size(129, 53);
            this.btnBEP20NativeBridge2.TabIndex = 7;
            this.btnBEP20NativeBridge2.Text = "BEP-20 Native Bridge";
            this.btnBEP20NativeBridge2.Click += new System.EventHandler(this.btnBEP20NativeBridge2_Click);
            // 
            // btnPortfolioBuilder2
            // 
            this.btnPortfolioBuilder2.Location = new System.Drawing.Point(193, 336);
            this.btnPortfolioBuilder2.Name = "btnPortfolioBuilder2";
            this.btnPortfolioBuilder2.Size = new System.Drawing.Size(129, 53);
            this.btnPortfolioBuilder2.TabIndex = 8;
            this.btnPortfolioBuilder2.Text = "Portfolio Builder";
            this.btnPortfolioBuilder2.Click += new System.EventHandler(this.btnPortfolioBuilder2_Click);
            // 
            // FinanceMenu
            // 
            this.ClientSize = new System.Drawing.Size(899, 753);
            this.Controls.Add(this.btnPortfolioBuilder2);
            this.Controls.Add(this.btnBEP20NativeBridge2);
            this.Controls.Add(this.btnNativeBBPWallet2);
            this.Controls.Add(this.btnMintCoins2);
            this.Controls.Add(this.btnExchange2);
            this.Controls.Add(this.btnBEP20Wallet2);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.ucMetaMask);
            this.Controls.Add(this.label3);
            this.Name = "FinanceMenu";
            this.Text = "Finance 2.1";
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
        private Wisej.Web.Label label3;
        private UserControlConnectToMetaMask ucMetaMask;
        private Wisej.Web.Label label4;
        private Wisej.Web.Button btnBEP20Wallet2;
        private Wisej.Web.Button btnExchange2;
        private Wisej.Web.Button btnMintCoins2;
        private Wisej.Web.Button btnNativeBBPWallet2;
        private Wisej.Web.Button btnBEP20NativeBridge2;
        private Wisej.Web.Button btnPortfolioBuilder2;
    }

}
