namespace BBP.WIDGET.UI
{
    partial class MintWallet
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
            this.txtShibaBalance = new Wisej.Web.TextBox();
            this.txtAmount = new Wisej.Web.TextBox();
            this.btnSend = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.txtBBPBalance = new Wisej.Web.TextBox();
            this.btnRefresh = new Wisej.Web.Button();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtBBPAddress
            // 
            this.txtBBPAddress.LabelText = "ERC-20 Address:";
            this.txtBBPAddress.Location = new System.Drawing.Point(31, 48);
            this.txtBBPAddress.Name = "txtBBPAddress";
            this.txtBBPAddress.ReadOnly = true;
            this.txtBBPAddress.Size = new System.Drawing.Size(421, 61);
            this.txtBBPAddress.TabIndex = 0;
            // 
            // txtShibaBalance
            // 
            this.txtShibaBalance.InputType.Type = Wisej.Web.TextBoxType.Number;
            this.txtShibaBalance.LabelText = "Shiba Balance:";
            this.txtShibaBalance.Location = new System.Drawing.Point(32, 103);
            this.txtShibaBalance.Name = "txtShibaBalance";
            this.txtShibaBalance.ReadOnly = true;
            this.txtShibaBalance.Size = new System.Drawing.Size(222, 61);
            this.txtShibaBalance.TabIndex = 1;
            // 
            // txtAmount
            // 
            this.txtAmount.InputType.Max = "9000000";
            this.txtAmount.InputType.Step = 0.5D;
            this.txtAmount.InputType.Type = Wisej.Web.TextBoxType.Number;
            this.txtAmount.LabelText = "Amount:";
            this.txtAmount.Location = new System.Drawing.Point(31, 278);
            this.txtAmount.Name = "txtAmount";
            this.txtAmount.Size = new System.Drawing.Size(176, 61);
            this.txtAmount.TabIndex = 4;
            // 
            // btnSend
            // 
            this.btnSend.Location = new System.Drawing.Point(31, 383);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(188, 59);
            this.btnSend.TabIndex = 6;
            this.btnSend.Text = "Send Shiba and MINT";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.txtBBPBalance);
            this.groupBox1.Controls.Add(this.btnRefresh);
            this.groupBox1.Controls.Add(this.txtBBPAddress);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Controls.Add(this.txtShibaBalance);
            this.groupBox1.Controls.Add(this.txtAmount);
            this.groupBox1.Location = new System.Drawing.Point(65, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(482, 495);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "Minting Wallet";
            // 
            // txtBBPBalance
            // 
            this.txtBBPBalance.InputType.Type = Wisej.Web.TextBoxType.Number;
            this.txtBBPBalance.LabelText = "BBP Balance:";
            this.txtBBPBalance.Location = new System.Drawing.Point(32, 170);
            this.txtBBPBalance.Name = "txtBBPBalance";
            this.txtBBPBalance.ReadOnly = true;
            this.txtBBPBalance.Size = new System.Drawing.Size(222, 61);
            this.txtBBPBalance.TabIndex = 8;
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(236, 383);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(164, 59);
            this.btnRefresh.TabIndex = 7;
            this.btnRefresh.Text = "Refresh Balance";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // MintWallet
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 26F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(624, 588);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "MintWallet";
            this.Text = "Mint New BEP-20 BBP Coins";
            this.Load += new System.EventHandler(this.MintWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.TextBox txtBBPAddress;
        private Wisej.Web.TextBox txtShibaBalance;
        private Wisej.Web.TextBox txtAmount;
        private Wisej.Web.Button btnSend;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.TextBox txtBBPBalance;
    }
}
