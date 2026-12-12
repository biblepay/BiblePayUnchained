namespace BBP.WIDGET.UI
{
    partial class ERCUserWallet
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

        #region Wisej Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.txtBBPAddress = new Wisej.Web.TextBox();
            this.txtBalance = new Wisej.Web.TextBox();
            this.txtSendToAddress = new Wisej.Web.TextBox();
            this.txtAmount = new Wisej.Web.TextBox();
            this.btnSend = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.label1 = new Wisej.Web.Label();
            this.cmbAsset = new Wisej.Web.ComboBox();
            this.btnRefresh = new Wisej.Web.Button();
            this.btnMoveFunds = new Wisej.Web.Button();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtBBPAddress
            // 
            this.txtBBPAddress.LabelText = "BEP-20 Address:";
            this.txtBBPAddress.Location = new System.Drawing.Point(31, 48);
            this.txtBBPAddress.Name = "txtBBPAddress";
            this.txtBBPAddress.ReadOnly = true;
            this.txtBBPAddress.Size = new System.Drawing.Size(429, 61);
            this.txtBBPAddress.TabIndex = 0;
            // 
            // txtBalance
            // 
            this.txtBalance.InputType.Type = Wisej.Web.TextBoxType.Number;
            this.txtBalance.LabelText = "Balance:";
            this.txtBalance.Location = new System.Drawing.Point(32, 103);
            this.txtBalance.Name = "txtBalance";
            this.txtBalance.ReadOnly = true;
            this.txtBalance.Size = new System.Drawing.Size(222, 61);
            this.txtBalance.TabIndex = 1;
            // 
            // txtSendToAddress
            // 
            this.txtSendToAddress.LabelText = "Send to BEP-20 Address:";
            this.txtSendToAddress.Location = new System.Drawing.Point(31, 249);
            this.txtSendToAddress.Name = "txtSendToAddress";
            this.txtSendToAddress.Size = new System.Drawing.Size(429, 61);
            this.txtSendToAddress.TabIndex = 2;
            this.txtSendToAddress.TextChanged += new System.EventHandler(this.txtSendToAddress_TextChanged);
            // 
            // txtAmount
            // 
            this.txtAmount.InputType.Max = "9000000";
            this.txtAmount.InputType.Step = 0.5D;
            this.txtAmount.InputType.Type = Wisej.Web.TextBoxType.Number;
            this.txtAmount.LabelText = "Amount:";
            this.txtAmount.Location = new System.Drawing.Point(31, 311);
            this.txtAmount.Name = "txtAmount";
            this.txtAmount.Size = new System.Drawing.Size(176, 61);
            this.txtAmount.TabIndex = 4;
            this.txtAmount.TextChanged += new System.EventHandler(this.txtAmount_TextChanged);
            // 
            // btnSend
            // 
            this.btnSend.Location = new System.Drawing.Point(31, 411);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(164, 59);
            this.btnSend.TabIndex = 6;
            this.btnSend.Text = "Send";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.cmbAsset);
            this.groupBox1.Controls.Add(this.btnRefresh);
            this.groupBox1.Controls.Add(this.txtBBPAddress);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Controls.Add(this.txtBalance);
            this.groupBox1.Controls.Add(this.txtSendToAddress);
            this.groupBox1.Controls.Add(this.txtAmount);
            this.groupBox1.Controls.Add(this.btnMoveFunds);
            this.groupBox1.Location = new System.Drawing.Point(65, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(495, 571);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "BEP-20 Wallet";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(34, 177);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(55, 26);
            this.label1.TabIndex = 9;
            this.label1.Text = "Asset:";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            // 
            // cmbAsset
            // 
            this.cmbAsset.Location = new System.Drawing.Point(31, 213);
            this.cmbAsset.Name = "cmbAsset";
            this.cmbAsset.Size = new System.Drawing.Size(294, 30);
            this.cmbAsset.TabIndex = 8;
            this.cmbAsset.SelectedIndexChanged += new System.EventHandler(this.cmbAsset_SelectedIndexChanged);
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(212, 411);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(164, 59);
            this.btnRefresh.TabIndex = 7;
            this.btnRefresh.Text = "Refresh Balance";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // btnMoveFunds
            //
            this.btnMoveFunds.Location = new System.Drawing.Point(31, 481);
            this.btnMoveFunds.Name = "btnMoveFunds";
            this.btnMoveFunds.Size = new System.Drawing.Size(345, 59);
            this.btnMoveFunds.TabIndex = 10;
            this.btnMoveFunds.Text = "Move Old Wallet Funds to MetaMask";
            this.btnMoveFunds.Click += new System.EventHandler(this.btnMoveFunds_Click);
            //
            // ERCUserWallet
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 26F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(653, 676);
            this.Controls.Add(this.groupBox1);
            this.Name = "ERCUserWallet";
            this.Text = "BEP-20 BBP Wallet";
            this.Load += new System.EventHandler(this.ERCUserWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.TextBox txtBBPAddress;
        private Wisej.Web.TextBox txtBalance;
        private Wisej.Web.TextBox txtSendToAddress;
        private Wisej.Web.TextBox txtAmount;
        private Wisej.Web.Button btnSend;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.Button btnMoveFunds;
        private Wisej.Web.Label label1;
        private Wisej.Web.ComboBox cmbAsset;
    }
}
