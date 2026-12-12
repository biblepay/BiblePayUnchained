namespace BBP.WIDGET.UI
{
    partial class NFTView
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
            this.pbNFT = new Wisej.Web.PictureBox();
            this.lblDescription = new Wisej.Web.Label();
            this.gbNFT = new Wisej.Web.GroupBox();
            this.lblPrice = new Wisej.Web.Label();
            this.btnBuyItNow = new Wisej.Web.Button();
            this.panel1 = new Wisej.Web.Panel();
            this.panel2 = new Wisej.Web.Panel();
            this.btnEdit = new Wisej.Web.Button();
            ((System.ComponentModel.ISupportInitialize)(this.pbNFT)).BeginInit();
            this.gbNFT.SuspendLayout();
            this.panel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.SuspendLayout();
            // 
            // pbNFT
            // 
            this.pbNFT.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.pbNFT.Location = new System.Drawing.Point(6, 21);
            this.pbNFT.Name = "pbNFT";
            this.pbNFT.Size = new System.Drawing.Size(725, 372);
            this.pbNFT.SizeMode = Wisej.Web.PictureBoxSizeMode.AutoSize;
            // 
            // lblDescription
            // 
            this.lblDescription.AutoSize = true;
            this.lblDescription.Location = new System.Drawing.Point(3, 3);
            this.lblDescription.Name = "lblDescription";
            this.lblDescription.Size = new System.Drawing.Size(80, 15);
            this.lblDescription.TabIndex = 1;
            this.lblDescription.Text = "Description...";
            // 
            // gbNFT
            // 
            this.gbNFT.Controls.Add(this.panel2);
            this.gbNFT.Controls.Add(this.panel1);
            this.gbNFT.Controls.Add(this.pbNFT);
            this.gbNFT.Location = new System.Drawing.Point(3, 25);
            this.gbNFT.Name = "gbNFT";
            this.gbNFT.Size = new System.Drawing.Size(775, 583);
            this.gbNFT.TabIndex = 2;
            this.gbNFT.Text = "groupBox2";
            // 
            // lblPrice
            // 
            this.lblPrice.AutoSize = true;
            this.lblPrice.Location = new System.Drawing.Point(3, 1);
            this.lblPrice.Name = "lblPrice";
            this.lblPrice.Size = new System.Drawing.Size(80, 15);
            this.lblPrice.TabIndex = 2;
            this.lblPrice.Text = "Description...";
            // 
            // btnBuyItNow
            // 
            this.btnBuyItNow.Location = new System.Drawing.Point(3, 625);
            this.btnBuyItNow.Name = "btnBuyItNow";
            this.btnBuyItNow.Size = new System.Drawing.Size(152, 35);
            this.btnBuyItNow.TabIndex = 3;
            this.btnBuyItNow.Text = "Buy it Now";
            this.btnBuyItNow.Click += new System.EventHandler(this.btnBuyItNow_Click);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblDescription);
            this.panel1.Location = new System.Drawing.Point(5, 405);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(756, 148);
            this.panel1.TabIndex = 3;
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.lblPrice);
            this.panel2.Location = new System.Drawing.Point(3, 559);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(758, 23);
            this.panel2.TabIndex = 4;
            // 
            // btnEdit
            // 
            this.btnEdit.Location = new System.Drawing.Point(612, 625);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(152, 35);
            this.btnEdit.TabIndex = 4;
            this.btnEdit.Text = "Edit";
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // NFTView
            // 
            this.ClientSize = new System.Drawing.Size(801, 707);
            this.Controls.Add(this.btnEdit);
            this.Controls.Add(this.btnBuyItNow);
            this.Controls.Add(this.gbNFT);
            this.Name = "NFTView";
            this.Text = "NFT VIEW 1.0";
            ((System.ComponentModel.ISupportInitialize)(this.pbNFT)).EndInit();
            this.gbNFT.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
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
        private Wisej.Web.PictureBox pbNFT;
        private Wisej.Web.Label lblDescription;
        private Wisej.Web.GroupBox gbNFT;
        private Wisej.Web.Label lblPrice;
        private Wisej.Web.Button btnBuyItNow;
        private Wisej.Web.Panel panel2;
        private Wisej.Web.Panel panel1;
        private Wisej.Web.Button btnEdit;
    }

}
