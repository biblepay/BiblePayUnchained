namespace BBP.WIDGET.UI
{
    partial class Exchange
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
            Wisej.Resources.ComponentResourceManager resources = new Wisej.Resources.ComponentResourceManager(typeof(Exchange));
            this.dgvSell = new Wisej.Web.DataGridView();
            this.label4 = new Wisej.Web.Label();
            this.dgvBuy = new Wisej.Web.DataGridView();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.lblBBPUSD = new Wisej.Web.Label();
            this.label11 = new Wisej.Web.Label();
            this.lblShibUSDPrice = new Wisej.Web.Label();
            this.lblBBPShibPrice = new Wisej.Web.Label();
            this.label6 = new Wisej.Web.Label();
            this.label5 = new Wisej.Web.Label();
            this.groupBox2 = new Wisej.Web.GroupBox();
            this.txtAddress = new Wisej.Web.TextBox();
            this.lblBSCBalance = new Wisej.Web.Label();
            this.lblBSCBalanceCaption = new Wisej.Web.Label();
            this.lblShibBalance = new Wisej.Web.Label();
            this.lblBBPBalance = new Wisej.Web.Label();
            this.label8 = new Wisej.Web.Label();
            this.label9 = new Wisej.Web.Label();
            this.groupBox3 = new Wisej.Web.GroupBox();
            this.lblAction = new Wisej.Web.Label();
            this.btnRefresh = new Wisej.Web.Button();
            this.pictureBox1 = new Wisej.Web.PictureBox();
            this.btnCancel = new Wisej.Web.Button();
            this.lblID = new Wisej.Web.Label();
            this.label7 = new Wisej.Web.Label();
            this.btnSell = new Wisej.Web.Button();
            this.btnBuy = new Wisej.Web.Button();
            this.txtPrice = new Wisej.Web.TextBox();
            this.txtQuantity = new Wisej.Web.TextBox();
            this.label1 = new Wisej.Web.Label();
            this.label2 = new Wisej.Web.Label();
            this.label3 = new Wisej.Web.Label();
            this.lblMidPrice = new Wisej.Web.Label();
            this.lblDiag = new Wisej.Web.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSell)).BeginInit();
            this.dgvSell.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBuy)).BeginInit();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvSell
            // 
            this.dgvSell.BackColor = System.Drawing.Color.FromName("@slidebarButtons");
            this.dgvSell.Controls.Add(this.label4);
            this.dgvSell.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.dgvSell.Location = new System.Drawing.Point(12, 51);
            this.dgvSell.Name = "dgvSell";
            this.dgvSell.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("dgvSell.ResponsiveProfiles"))));
            this.dgvSell.Size = new System.Drawing.Size(788, 290);
            this.dgvSell.TabIndex = 0;
            this.dgvSell.Click += new System.EventHandler(this.dgvSell_Click);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(602, 383);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(73, 19);
            this.label4.TabIndex = 7;
            this.label4.Text = ".0000013";
            // 
            // dgvBuy
            // 
            this.dgvBuy.BackColor = System.Drawing.Color.Black;
            this.dgvBuy.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.dgvBuy.Location = new System.Drawing.Point(13, 370);
            this.dgvBuy.Name = "dgvBuy";
            this.dgvBuy.Size = new System.Drawing.Size(788, 342);
            this.dgvBuy.TabIndex = 1;
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.lblBBPUSD);
            this.groupBox1.Controls.Add(this.label11);
            this.groupBox1.Controls.Add(this.lblShibUSDPrice);
            this.groupBox1.Controls.Add(this.lblBBPShibPrice);
            this.groupBox1.Controls.Add(this.label6);
            this.groupBox1.Controls.Add(this.label5);
            this.groupBox1.Location = new System.Drawing.Point(806, 19);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(334, 135);
            this.groupBox1.TabIndex = 2;
            this.groupBox1.Text = "Price Feeds:";
            // 
            // lblBBPUSD
            // 
            this.lblBBPUSD.AutoSize = true;
            this.lblBBPUSD.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblBBPUSD.Location = new System.Drawing.Point(114, 97);
            this.lblBBPUSD.Name = "lblBBPUSD";
            this.lblBBPUSD.Size = new System.Drawing.Size(96, 19);
            this.lblBBPUSD.TabIndex = 16;
            this.lblBBPUSD.Text = "__________";
            // 
            // label11
            // 
            this.label11.AutoSize = true;
            this.label11.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.label11.Location = new System.Drawing.Point(21, 97);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(82, 19);
            this.label11.TabIndex = 15;
            this.label11.Text = "BBP/USD:";
            // 
            // lblShibUSDPrice
            // 
            this.lblShibUSDPrice.AutoSize = true;
            this.lblShibUSDPrice.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblShibUSDPrice.Location = new System.Drawing.Point(117, 65);
            this.lblShibUSDPrice.Name = "lblShibUSDPrice";
            this.lblShibUSDPrice.Size = new System.Drawing.Size(96, 19);
            this.lblShibUSDPrice.TabIndex = 14;
            this.lblShibUSDPrice.Text = "__________";
            // 
            // lblBBPShibPrice
            // 
            this.lblBBPShibPrice.AutoSize = true;
            this.lblBBPShibPrice.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblBBPShibPrice.Location = new System.Drawing.Point(117, 29);
            this.lblBBPShibPrice.Name = "lblBBPShibPrice";
            this.lblBBPShibPrice.Size = new System.Drawing.Size(96, 19);
            this.lblBBPShibPrice.TabIndex = 13;
            this.lblBBPShibPrice.Text = "__________";
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.label6.Location = new System.Drawing.Point(21, 65);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(87, 19);
            this.label6.TabIndex = 9;
            this.label6.Text = "SHIB/USD:";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.label5.Location = new System.Drawing.Point(21, 33);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(85, 19);
            this.label5.TabIndex = 8;
            this.label5.Text = "BBP/SHIB:";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.txtAddress);
            this.groupBox2.Controls.Add(this.lblBSCBalance);
            this.groupBox2.Controls.Add(this.lblBSCBalanceCaption);
            this.groupBox2.Controls.Add(this.lblShibBalance);
            this.groupBox2.Controls.Add(this.lblBBPBalance);
            this.groupBox2.Controls.Add(this.label8);
            this.groupBox2.Controls.Add(this.label9);
            this.groupBox2.Location = new System.Drawing.Point(806, 160);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(335, 237);
            this.groupBox2.TabIndex = 3;
            this.groupBox2.Text = "Balances:";
            // 
            // txtAddress
            // 
            this.txtAddress.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Bottom) 
            | Wisej.Web.AnchorStyles.Left)));
            this.txtAddress.Font = new System.Drawing.Font("Arial", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.txtAddress.LabelText = "BEP-20 Address:";
            this.txtAddress.Location = new System.Drawing.Point(22, 170);
            this.txtAddress.Name = "txtAddress";
            this.txtAddress.ReadOnly = true;
            this.txtAddress.Size = new System.Drawing.Size(284, 51);
            this.txtAddress.TabIndex = 17;
            // 
            // lblBSCBalance
            // 
            this.lblBSCBalance.AutoSize = true;
            this.lblBSCBalance.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblBSCBalance.Location = new System.Drawing.Point(145, 138);
            this.lblBSCBalance.Name = "lblBSCBalance";
            this.lblBSCBalance.Size = new System.Drawing.Size(96, 19);
            this.lblBSCBalance.TabIndex = 15;
            this.lblBSCBalance.Text = "__________";
            // 
            // lblBSCBalanceCaption
            // 
            this.lblBSCBalanceCaption.AutoSize = true;
            this.lblBSCBalanceCaption.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblBSCBalanceCaption.Location = new System.Drawing.Point(21, 138);
            this.lblBSCBalanceCaption.Name = "lblBSCBalanceCaption";
            this.lblBSCBalanceCaption.Size = new System.Drawing.Size(104, 19);
            this.lblBSCBalanceCaption.TabIndex = 14;
            this.lblBSCBalanceCaption.Text = "BSC BEP-20:";
            // 
            // lblShibBalance
            // 
            this.lblShibBalance.AutoSize = true;
            this.lblShibBalance.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblShibBalance.Location = new System.Drawing.Point(145, 95);
            this.lblShibBalance.Name = "lblShibBalance";
            this.lblShibBalance.Size = new System.Drawing.Size(96, 19);
            this.lblShibBalance.TabIndex = 13;
            this.lblShibBalance.Text = "__________";
            // 
            // lblBBPBalance
            // 
            this.lblBBPBalance.AutoSize = true;
            this.lblBBPBalance.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.lblBBPBalance.Location = new System.Drawing.Point(145, 53);
            this.lblBBPBalance.Name = "lblBBPBalance";
            this.lblBBPBalance.Size = new System.Drawing.Size(96, 19);
            this.lblBBPBalance.TabIndex = 12;
            this.lblBBPBalance.Text = "__________";
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.label8.Location = new System.Drawing.Point(22, 95);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(109, 19);
            this.label8.TabIndex = 11;
            this.label8.Text = "SHIB BEP-20:";
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Font = new System.Drawing.Font("Arial", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.label9.Location = new System.Drawing.Point(22, 53);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(103, 19);
            this.label9.TabIndex = 10;
            this.label9.Text = "BBP BEP-20:";
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.lblDiag);
            this.groupBox3.Controls.Add(this.lblAction);
            this.groupBox3.Controls.Add(this.btnRefresh);
            this.groupBox3.Controls.Add(this.pictureBox1);
            this.groupBox3.Controls.Add(this.btnCancel);
            this.groupBox3.Controls.Add(this.lblID);
            this.groupBox3.Controls.Add(this.label7);
            this.groupBox3.Controls.Add(this.btnSell);
            this.groupBox3.Controls.Add(this.btnBuy);
            this.groupBox3.Controls.Add(this.txtPrice);
            this.groupBox3.Controls.Add(this.txtQuantity);
            this.groupBox3.Location = new System.Drawing.Point(806, 410);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.Size = new System.Drawing.Size(335, 302);
            this.groupBox3.TabIndex = 3;
            this.groupBox3.Text = "Place Trade:";
            // 
            // lblAction
            // 
            this.lblAction.AutoSize = true;
            this.lblAction.Location = new System.Drawing.Point(249, 179);
            this.lblAction.Name = "lblAction";
            this.lblAction.Size = new System.Drawing.Size(85, 26);
            this.lblAction.TabIndex = 14;
            this.lblAction.Text = "__________";
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(249, 96);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(71, 22);
            this.btnRefresh.TabIndex = 12;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // pictureBox1
            // 
            this.pictureBox1.ImageSource = "Resources\\Shiba-Inu-Logo.png";
            this.pictureBox1.Location = new System.Drawing.Point(249, 24);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(71, 66);
            this.pictureBox1.SizeMode = Wisej.Web.PictureBoxSizeMode.StretchImage;
            // 
            // btnCancel
            // 
            this.btnCancel.Location = new System.Drawing.Point(229, 255);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(91, 41);
            this.btnCancel.TabIndex = 11;
            this.btnCancel.Text = "Cancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // lblID
            // 
            this.lblID.AutoSize = true;
            this.lblID.Location = new System.Drawing.Point(249, 147);
            this.lblID.Name = "lblID";
            this.lblID.Size = new System.Drawing.Size(85, 26);
            this.lblID.TabIndex = 10;
            this.lblID.Text = "__________";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(249, 133);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(28, 26);
            this.label7.TabIndex = 10;
            this.label7.Text = "ID:";
            // 
            // btnSell
            // 
            this.btnSell.Location = new System.Drawing.Point(130, 255);
            this.btnSell.Name = "btnSell";
            this.btnSell.Size = new System.Drawing.Size(80, 41);
            this.btnSell.TabIndex = 3;
            this.btnSell.Text = "Sell BBP";
            this.btnSell.Click += new System.EventHandler(this.btnSell_Click);
            // 
            // btnBuy
            // 
            this.btnBuy.Location = new System.Drawing.Point(18, 255);
            this.btnBuy.Name = "btnBuy";
            this.btnBuy.Size = new System.Drawing.Size(90, 41);
            this.btnBuy.TabIndex = 2;
            this.btnBuy.Text = "Buy BBP";
            this.btnBuy.Click += new System.EventHandler(this.btnBuy_Click);
            // 
            // txtPrice
            // 
            this.txtPrice.LabelText = "Price:";
            this.txtPrice.Location = new System.Drawing.Point(21, 130);
            this.txtPrice.Name = "txtPrice";
            this.txtPrice.Size = new System.Drawing.Size(194, 61);
            this.txtPrice.TabIndex = 1;
            // 
            // txtQuantity
            // 
            this.txtQuantity.LabelText = "Quantity:";
            this.txtQuantity.Location = new System.Drawing.Point(21, 51);
            this.txtQuantity.Name = "txtQuantity";
            this.txtQuantity.Size = new System.Drawing.Size(194, 61);
            this.txtQuantity.TabIndex = 0;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(295, 19);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(349, 26);
            this.label1.TabIndex = 4;
            this.label1.Text = "(SHIB/BBP) SHIBA INU TRADING ROOM:";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(12, 19);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(58, 26);
            this.label2.TabIndex = 5;
            this.label2.Text = "SELLS:";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(13, 347);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(54, 26);
            this.label3.TabIndex = 6;
            this.label3.Text = "BUYS:";
            // 
            // lblMidPrice
            // 
            this.lblMidPrice.AutoSize = true;
            this.lblMidPrice.Location = new System.Drawing.Point(404, 347);
            this.lblMidPrice.Name = "lblMidPrice";
            this.lblMidPrice.Size = new System.Drawing.Size(40, 26);
            this.lblMidPrice.TabIndex = 7;
            this.lblMidPrice.Text = "0.00";
            // 
            // lblDiag
            // 
            this.lblDiag.AutoSize = true;
            this.lblDiag.Location = new System.Drawing.Point(221, 211);
            this.lblDiag.Name = "lblDiag";
            this.lblDiag.Size = new System.Drawing.Size(134, 26);
            this.lblDiag.TabIndex = 16;
            this.lblDiag.Text = "________________";
            // 
            // Exchange
            // 
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.Azure;
            this.ClientSize = new System.Drawing.Size(1146, 715);
            this.Controls.Add(this.lblMidPrice);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.dgvBuy);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.dgvSell);
            this.Name = "Exchange";
            this.Text = "Exchange v1.1";
            this.Load += new System.EventHandler(this.Exchange_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSell)).EndInit();
            this.dgvSell.ResumeLayout(false);
            this.dgvSell.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvBuy)).EndInit();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Wisej.Web.DataGridView dgvSell;
        private Wisej.Web.DataGridView dgvBuy;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.GroupBox groupBox2;
        private Wisej.Web.GroupBox groupBox3;
        private Wisej.Web.Label label1;
        private Wisej.Web.Label label2;
        private Wisej.Web.Label label5;
        private Wisej.Web.Label label3;
        private Wisej.Web.Label label4;
        private Wisej.Web.Label label6;
        private Wisej.Web.Button btnSell;
        private Wisej.Web.Button btnBuy;
        private Wisej.Web.TextBox txtPrice;
        private Wisej.Web.TextBox txtQuantity;
        private Wisej.Web.Button btnCancel;
        private Wisej.Web.Label lblID;
        private Wisej.Web.Label label7;
        private Wisej.Web.PictureBox pictureBox1;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.Label lblAction;
        private Wisej.Web.Label lblMidPrice;
        private Wisej.Web.Label lblShibBalance;
        private Wisej.Web.Label lblBBPBalance;
        private Wisej.Web.Label label8;
        private Wisej.Web.Label label9;
        private Wisej.Web.Label lblBSCBalance;
        private Wisej.Web.Label lblBSCBalanceCaption;
        private Wisej.Web.TextBox txtAddress;
        private Wisej.Web.Label lblBBPUSD;
        private Wisej.Web.Label label11;
        private Wisej.Web.Label lblShibUSDPrice;
        private Wisej.Web.Label lblBBPShibPrice;
        private Wisej.Web.Label lblDiag;
    }
}
