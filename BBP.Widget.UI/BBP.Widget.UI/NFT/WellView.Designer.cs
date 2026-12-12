namespace BBP.WIDGET.UI
{
    partial class WellView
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
            this.panel2 = new Wisej.Web.Panel();
            this.lblPrice = new Wisej.Web.Label();
            this.panel1 = new Wisej.Web.Panel();
            this.pb2 = new Wisej.Web.PictureBox();
            this.pb3 = new Wisej.Web.PictureBox();
            ((System.ComponentModel.ISupportInitialize)(this.pbNFT)).BeginInit();
            this.gbNFT.SuspendLayout();
            this.panel2.SuspendLayout();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pb2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pb3)).BeginInit();
            this.SuspendLayout();
            // 
            // pbNFT
            // 
            this.pbNFT.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.pbNFT.Location = new System.Drawing.Point(6, 21);
            this.pbNFT.Name = "pbNFT";
            this.pbNFT.Size = new System.Drawing.Size(725, 378);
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
            this.gbNFT.Controls.Add(this.pb3);
            this.gbNFT.Controls.Add(this.pb2);
            this.gbNFT.Controls.Add(this.panel2);
            this.gbNFT.Controls.Add(this.panel1);
            this.gbNFT.Controls.Add(this.pbNFT);
            this.gbNFT.Location = new System.Drawing.Point(3, 25);
            this.gbNFT.Name = "gbNFT";
            this.gbNFT.Size = new System.Drawing.Size(1143, 583);
            this.gbNFT.TabIndex = 2;
            this.gbNFT.Text = "groupBox2";
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.lblPrice);
            this.panel2.Location = new System.Drawing.Point(3, 559);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1034, 23);
            this.panel2.TabIndex = 4;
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
            // panel1
            // 
            this.panel1.Controls.Add(this.lblDescription);
            this.panel1.Location = new System.Drawing.Point(5, 405);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1032, 148);
            this.panel1.TabIndex = 3;
            // 
            // pb2
            // 
            this.pb2.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.pb2.Location = new System.Drawing.Point(737, 21);
            this.pb2.Name = "pb2";
            this.pb2.Size = new System.Drawing.Size(300, 170);
            this.pb2.SizeMode = Wisej.Web.PictureBoxSizeMode.AutoSize;
            // 
            // pb3
            // 
            this.pb3.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.pb3.Location = new System.Drawing.Point(737, 199);
            this.pb3.Name = "pb3";
            this.pb3.Size = new System.Drawing.Size(300, 200);
            this.pb3.SizeMode = Wisej.Web.PictureBoxSizeMode.AutoSize;
            // 
            // WellView
            // 
            this.ClientSize = new System.Drawing.Size(1175, 707);
            this.Controls.Add(this.gbNFT);
            this.Name = "WellView";
            this.Text = "Well View 1.0";
            ((System.ComponentModel.ISupportInitialize)(this.pbNFT)).EndInit();
            this.gbNFT.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pb2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pb3)).EndInit();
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
        private Wisej.Web.Panel panel2;
        private Wisej.Web.Panel panel1;
        private Wisej.Web.PictureBox pb2;
        private Wisej.Web.PictureBox pb3;
    }

}
