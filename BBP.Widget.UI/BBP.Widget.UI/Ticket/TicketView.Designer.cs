namespace BBP.WIDGET.UI
{
    partial class TicketView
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
            this.cmbDisposition = new Wisej.Web.ComboBox();
            this.cmbAssignTo = new Wisej.Web.ComboBox();
            this.txtName = new Wisej.Web.TextBox();
            this.txtAddedBy = new Wisej.Web.TextBox();
            this.htmlpanelDesc = new Wisej.Web.HtmlPanel();
            this.label3 = new Wisej.Web.Label();
            this.label4 = new Wisej.Web.Label();
            this.userControlThreadedReply1 = new BBP.WIDGET.UI.UserControlThreadedReply();
            this.btnAssign = new Wisej.Web.Button();
            this.txtBodyHistory = new Wisej.Web.TextBox();
            this.label5 = new Wisej.Web.Label();
            this.SuspendLayout();
            // 
            // cmbDisposition
            // 
            this.cmbDisposition.LabelText = "Disposition:";
            this.cmbDisposition.Location = new System.Drawing.Point(14, 273);
            this.cmbDisposition.Name = "cmbDisposition";
            this.cmbDisposition.Size = new System.Drawing.Size(283, 58);
            this.cmbDisposition.TabIndex = 6;
            // 
            // cmbAssignTo
            // 
            this.cmbAssignTo.LabelText = "Assign To:";
            this.cmbAssignTo.Location = new System.Drawing.Point(668, 273);
            this.cmbAssignTo.Name = "cmbAssignTo";
            this.cmbAssignTo.Size = new System.Drawing.Size(266, 58);
            this.cmbAssignTo.TabIndex = 7;
            // 
            // txtName
            // 
            this.txtName.Enabled = false;
            this.txtName.LabelText = "Name";
            this.txtName.Location = new System.Drawing.Point(14, 24);
            this.txtName.Name = "txtName";
            this.txtName.ReadOnly = true;
            this.txtName.Size = new System.Drawing.Size(621, 58);
            this.txtName.TabIndex = 5;
            // 
            // txtAddedBy
            // 
            this.txtAddedBy.Enabled = false;
            this.txtAddedBy.LabelText = "Added By";
            this.txtAddedBy.Location = new System.Drawing.Point(681, 24);
            this.txtAddedBy.Name = "txtAddedBy";
            this.txtAddedBy.ReadOnly = true;
            this.txtAddedBy.Size = new System.Drawing.Size(282, 58);
            this.txtAddedBy.TabIndex = 8;
            // 
            // htmlpanelDesc
            // 
            this.htmlpanelDesc.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.htmlpanelDesc.Enabled = false;
            this.htmlpanelDesc.Focusable = false;
            this.htmlpanelDesc.Location = new System.Drawing.Point(14, 126);
            this.htmlpanelDesc.Name = "htmlpanelDesc";
            this.htmlpanelDesc.Size = new System.Drawing.Size(1287, 141);
            this.htmlpanelDesc.TabIndex = 9;
            this.htmlpanelDesc.TabStop = false;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(14, 107);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(102, 23);
            this.label3.TabIndex = 10;
            this.label3.Text = "Description";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(18, 341);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(65, 23);
            this.label4.TabIndex = 12;
            this.label4.Text = "History";
            // 
            // userControlThreadedReply1
            // 
            this.userControlThreadedReply1.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.userControlThreadedReply1.Location = new System.Drawing.Point(15, 368);
            this.userControlThreadedReply1.Name = "userControlThreadedReply1";
            this.userControlThreadedReply1.Size = new System.Drawing.Size(1286, 257);
            this.userControlThreadedReply1.TabIndex = 11;
            // 
            // btnAssign
            // 
            this.btnAssign.Location = new System.Drawing.Point(14, 753);
            this.btnAssign.Name = "btnAssign";
            this.btnAssign.Size = new System.Drawing.Size(155, 27);
            this.btnAssign.TabIndex = 13;
            this.btnAssign.Text = "Assign";
            this.btnAssign.Click += new System.EventHandler(this.btnAssign_Click);
            // 
            // txtBodyHistory
            // 
            this.txtBodyHistory.Location = new System.Drawing.Point(15, 650);
            this.txtBodyHistory.Multiline = true;
            this.txtBodyHistory.Name = "txtBodyHistory";
            this.txtBodyHistory.Size = new System.Drawing.Size(1285, 97);
            this.txtBodyHistory.TabIndex = 14;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(15, 631);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(91, 23);
            this.label5.TabIndex = 15;
            this.label5.Text = "Add Note:";
            // 
            // TicketView
            // 
            this.ClientSize = new System.Drawing.Size(1395, 784);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.txtBodyHistory);
            this.Controls.Add(this.btnAssign);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.userControlThreadedReply1);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.htmlpanelDesc);
            this.Controls.Add(this.txtAddedBy);
            this.Controls.Add(this.cmbDisposition);
            this.Controls.Add(this.cmbAssignTo);
            this.Controls.Add(this.txtName);
            this.Name = "TicketView";
            this.Text = "Ticket View";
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
        private Wisej.Web.ComboBox cmbDisposition;
        private Wisej.Web.ComboBox cmbAssignTo;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.TextBox txtAddedBy;
        private Wisej.Web.HtmlPanel htmlpanelDesc;
        private Wisej.Web.Label label3;
        private UserControlThreadedReply userControlThreadedReply1;
        private Wisej.Web.Label label4;
        private Wisej.Web.Button btnAssign;
        private Wisej.Web.TextBox txtBodyHistory;
        private Wisej.Web.Label label5;
    }

}
