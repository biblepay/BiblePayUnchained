namespace BBP.WIDGET.UI
{
    partial class NativeBBPWallet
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
            this.btnRefresh = new Wisej.Web.Button();
            this.btnMoveLegacy = new Wisej.Web.Button();
            this.dgvActivity = new Wisej.Web.DataGridView();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvActivity)).BeginInit();
            this.SuspendLayout();
            // 
            // txtBBPAddress
            // 
            this.txtBBPAddress.LabelText = "BBP Address:";
            this.txtBBPAddress.Location = new System.Drawing.Point(31, 48);
            this.txtBBPAddress.Name = "txtBBPAddress";
            this.txtBBPAddress.ReadOnly = true;
            this.txtBBPAddress.Size = new System.Drawing.Size(409, 61);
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
            this.txtSendToAddress.LabelText = "Send to BBP Address:";
            this.txtSendToAddress.Location = new System.Drawing.Point(31, 216);
            this.txtSendToAddress.Name = "txtSendToAddress";
            this.txtSendToAddress.Size = new System.Drawing.Size(293, 61);
            this.txtSendToAddress.TabIndex = 2;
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
            this.btnSend.Location = new System.Drawing.Point(31, 361);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(164, 59);
            this.btnSend.TabIndex = 6;
            this.btnSend.Text = "Send BBP";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.btnRefresh);
            this.groupBox1.Controls.Add(this.txtBBPAddress);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Controls.Add(this.txtBalance);
            this.groupBox1.Controls.Add(this.txtSendToAddress);
            this.groupBox1.Controls.Add(this.txtAmount);
            this.groupBox1.Controls.Add(this.btnMoveLegacy);
            this.groupBox1.Controls.Add(this.dgvActivity);
            this.groupBox1.Location = new System.Drawing.Point(65, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(760, 760);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "Native BBP Wallet";
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(212, 361);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(164, 59);
            this.btnRefresh.TabIndex = 7;
            this.btnRefresh.Text = "Refresh Balance";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // btnMoveLegacy
            //
            this.btnMoveLegacy.Location = new System.Drawing.Point(393, 361);
            this.btnMoveLegacy.Name = "btnMoveLegacy";
            this.btnMoveLegacy.Size = new System.Drawing.Size(300, 59);
            this.btnMoveLegacy.TabIndex = 8;
            this.btnMoveLegacy.Text = "Move Legacy Wallet Funds Here";
            this.btnMoveLegacy.Click += new System.EventHandler(this.btnMoveLegacy_Click);
            //
            // dgvActivity
            //
            this.dgvActivity.Location = new System.Drawing.Point(31, 440);
            this.dgvActivity.Name = "dgvActivity";
            this.dgvActivity.ReadOnly = true;
            this.dgvActivity.RowHeadersVisible = false;
            this.dgvActivity.Size = new System.Drawing.Size(700, 290);
            this.dgvActivity.TabIndex = 9;
            //
            // NativeBBPWallet
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 26F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(880, 830);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "NativeBBPWallet";
            this.Text = "Native BBP Wallet";
            this.Load += new System.EventHandler(this.NativeBBPWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvActivity)).EndInit();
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
        private Wisej.Web.Button btnMoveLegacy;
        private Wisej.Web.DataGridView dgvActivity;
    }
}
