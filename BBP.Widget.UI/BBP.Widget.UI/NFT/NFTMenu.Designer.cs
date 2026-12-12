namespace BBP.WIDGET.UI
{
    partial class NFTMenu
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
            this.btnMyNFTs = new Wisej.Web.Button();
            this.btnAddNFT = new Wisej.Web.Button();
            this.btnListNFTs = new Wisej.Web.Button();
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
            // btnMyNFTs
            // 
            this.btnMyNFTs.Font = new System.Drawing.Font("Microsoft Sans Serif, Arial Black", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
            this.btnMyNFTs.Location = new System.Drawing.Point(33, 270);
            this.btnMyNFTs.Name = "btnMyNFTs";
            this.btnMyNFTs.Size = new System.Drawing.Size(141, 66);
            this.btnMyNFTs.TabIndex = 14;
            this.btnMyNFTs.Text = "My NFTs";
            this.btnMyNFTs.Click += new System.EventHandler(this.btnMyNFTs_Click);
            // 
            // btnAddNFT
            // 
            this.btnAddNFT.Font = new System.Drawing.Font("Microsoft Sans Serif, Arial Black", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
            this.btnAddNFT.Location = new System.Drawing.Point(33, 188);
            this.btnAddNFT.Name = "btnAddNFT";
            this.btnAddNFT.Size = new System.Drawing.Size(141, 66);
            this.btnAddNFT.TabIndex = 12;
            this.btnAddNFT.Text = "Add New NFT";
            this.btnAddNFT.Click += new System.EventHandler(this.btnAddNFT_Click);
            // 
            // btnListNFTs
            // 
            this.btnListNFTs.Font = new System.Drawing.Font("Microsoft Sans Serif, Arial Black", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point);
            this.btnListNFTs.Location = new System.Drawing.Point(192, 188);
            this.btnListNFTs.Name = "btnListNFTs";
            this.btnListNFTs.Size = new System.Drawing.Size(141, 66);
            this.btnListNFTs.TabIndex = 13;
            this.btnListNFTs.Text = "NFTs for Sale";
            this.btnListNFTs.Click += new System.EventHandler(this.btnListNFTs_Click);
            // 
            // NFTMenu
            // 
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(899, 753);
            this.Controls.Add(this.btnMyNFTs);
            this.Controls.Add(this.btnAddNFT);
            this.Controls.Add(this.btnListNFTs);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.ucMetaMask);
            this.Controls.Add(this.label3);
            this.Name = "NFTMenu";
            this.Text = "NFT ";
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
        private Wisej.Web.Button btnMyNFTs;
        private Wisej.Web.Button btnAddNFT;
        private Wisej.Web.Button btnListNFTs;
    }

}
