namespace BBP.WIDGET.UI
{
    partial class BBPBridge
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
            this.txtBEP20BBPAddress = new Wisej.Web.TextBox();
            this.txtNativeBBPAddress = new Wisej.Web.TextBox();
            this.txtAmount = new Wisej.Web.TextBox();
            this.btnSendBEP20 = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.btnSendNative = new Wisej.Web.Button();
            this.lblNativeBBPBalance = new Wisej.Web.Label();
            this.lblBEP20BBPBalance = new Wisej.Web.Label();
            this.btnRefresh = new Wisej.Web.Button();
            this.txtPayoutAddress = new Wisej.Web.TextBox();
            this.lblHelp = new Wisej.Web.Label();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtBEP20BBPAddress
            // 
            this.txtBEP20BBPAddress.LabelText = "BEP-20 Address:";
            this.txtBEP20BBPAddress.Location = new System.Drawing.Point(31, 49);
            this.txtBEP20BBPAddress.Name = "txtBEP20BBPAddress";
            this.txtBEP20BBPAddress.ReadOnly = true;
            this.txtBEP20BBPAddress.Size = new System.Drawing.Size(429, 61);
            this.txtBEP20BBPAddress.TabIndex = 0;
            // 
            // txtNativeBBPAddress
            // 
            this.txtNativeBBPAddress.LabelText = "Your bridge deposit address (send native BBP here):";
            this.txtNativeBBPAddress.Location = new System.Drawing.Point(31, 129);
            this.txtNativeBBPAddress.Name = "txtNativeBBPAddress";
            this.txtNativeBBPAddress.ReadOnly = true;
            this.txtNativeBBPAddress.Size = new System.Drawing.Size(429, 61);
            this.txtNativeBBPAddress.TabIndex = 2;
            //
            // txtPayoutAddress
            //
            this.txtPayoutAddress.LabelText = "Pay BEP-20 transfers out to native BBP address:";
            this.txtPayoutAddress.Location = new System.Drawing.Point(31, 220);
            this.txtPayoutAddress.Name = "txtPayoutAddress";
            this.txtPayoutAddress.Size = new System.Drawing.Size(429, 61);
            this.txtPayoutAddress.TabIndex = 3;
            //
            // lblHelp
            //
            this.lblHelp.Location = new System.Drawing.Point(31, 481);
            this.lblHelp.Name = "lblHelp";
            this.lblHelp.Size = new System.Drawing.Size(480, 75);
            this.lblHelp.TabIndex = 11;
            this.lblHelp.Text = "Native to BEP-20: send native BBP from any wallet or exchange to your deposit address. It arrives in your MetaMask "
                + "as BEP-20 BBP after its InstantSend lock (minimum 1 BBP). BEP-20 to Native: enter an amount and your native payout address.";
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
            // 
            // btnSendBEP20
            // 
            this.btnSendBEP20.Location = new System.Drawing.Point(31, 411);
            this.btnSendBEP20.Name = "btnSendBEP20";
            this.btnSendBEP20.Size = new System.Drawing.Size(127, 59);
            this.btnSendBEP20.TabIndex = 6;
            this.btnSendBEP20.Text = "Transfer BEP-20 to Native";
            this.btnSendBEP20.Click += new System.EventHandler(this.btnSendBEP20_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.btnSendNative);
            this.groupBox1.Controls.Add(this.lblNativeBBPBalance);
            this.groupBox1.Controls.Add(this.lblBEP20BBPBalance);
            this.groupBox1.Controls.Add(this.btnRefresh);
            this.groupBox1.Controls.Add(this.txtBEP20BBPAddress);
            this.groupBox1.Controls.Add(this.btnSendBEP20);
            this.groupBox1.Controls.Add(this.txtNativeBBPAddress);
            this.groupBox1.Controls.Add(this.txtAmount);
            this.groupBox1.Controls.Add(this.txtPayoutAddress);
            this.groupBox1.Controls.Add(this.lblHelp);
            this.groupBox1.Location = new System.Drawing.Point(65, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(538, 571);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "BEP-20 BBP to Native BBP Bridge";
            // 
            // btnSendNative
            // 
            this.btnSendNative.Location = new System.Drawing.Point(175, 411);
            this.btnSendNative.Name = "btnSendNative";
            this.btnSendNative.Size = new System.Drawing.Size(127, 59);
            this.btnSendNative.TabIndex = 10;
            this.btnSendNative.Text = "Check My Deposits";
            this.btnSendNative.Click += new System.EventHandler(this.btnSendNative_Click);
            // 
            // lblNativeBBPBalance
            // 
            this.lblNativeBBPBalance.AutoSize = true;
            this.lblNativeBBPBalance.Location = new System.Drawing.Point(400, 132);
            this.lblNativeBBPBalance.Name = "lblNativeBBPBalance";
            this.lblNativeBBPBalance.Size = new System.Drawing.Size(17, 26);
            this.lblNativeBBPBalance.TabIndex = 9;
            this.lblNativeBBPBalance.Text = "...";
            this.lblNativeBBPBalance.Visible = false;   // (2026-11-22) the deposit address is not a wallet
            // 
            // lblBEP20BBPBalance
            // 
            this.lblBEP20BBPBalance.AutoSize = true;
            this.lblBEP20BBPBalance.Location = new System.Drawing.Point(400, 52);
            this.lblBEP20BBPBalance.Name = "lblBEP20BBPBalance";
            this.lblBEP20BBPBalance.Size = new System.Drawing.Size(17, 26);
            this.lblBEP20BBPBalance.TabIndex = 8;
            this.lblBEP20BBPBalance.Text = "...";
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(335, 411);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(116, 59);
            this.btnRefresh.TabIndex = 7;
            this.btnRefresh.Text = "Refresh Balance";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // BBPBridge
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 26F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(653, 676);
            this.Controls.Add(this.groupBox1);
            this.Name = "BBPBridge";
            this.Text = "BEP-20 BBP to Native BBP Bridge";
            this.Load += new System.EventHandler(this.ERCUserWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.TextBox txtBEP20BBPAddress;
        private Wisej.Web.TextBox txtNativeBBPAddress;
        private Wisej.Web.TextBox txtAmount;
        private Wisej.Web.Button btnSendBEP20;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.Label lblBEP20BBPBalance;
        private Wisej.Web.Label lblNativeBBPBalance;
        private Wisej.Web.Button btnSendNative;
        private Wisej.Web.TextBox txtPayoutAddress;
        private Wisej.Web.Label lblHelp;
    }
}
