namespace BBP.WIDGET.UI
{
    partial class TicketAdd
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
            this.btnAdd = new Wisej.Web.Button();
            this.txtName = new Wisej.Web.TextBox();
            this.txtDesc = new Wisej.Web.Ext.CKEditor.CKEditor();
            this.lblDesc = new Wisej.Web.Label();
            this.cmbAssignTo = new Wisej.Web.ComboBox();
            this.cmbDisposition = new Wisej.Web.ComboBox();
            this.SuspendLayout();
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(51, 654);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(129, 54);
            this.btnAdd.TabIndex = 5;
            this.btnAdd.Text = "Add Ticket";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // txtName
            // 
            this.txtName.LabelText = "Name";
            this.txtName.Location = new System.Drawing.Point(51, 42);
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(979, 58);
            this.txtName.TabIndex = 1;
            // 
            // txtDesc
            // 
            this.txtDesc.Location = new System.Drawing.Point(51, 188);
            this.txtDesc.Name = "txtDesc";
            this.txtDesc.Size = new System.Drawing.Size(979, 300);
            this.txtDesc.TabIndex = 2;
            this.txtDesc.Text = "txtDescription";
            // 
            // lblDesc
            // 
            this.lblDesc.AutoSize = true;
            this.lblDesc.Location = new System.Drawing.Point(51, 159);
            this.lblDesc.Name = "lblDesc";
            this.lblDesc.Size = new System.Drawing.Size(102, 23);
            this.lblDesc.TabIndex = 3;
            this.lblDesc.Text = "Description";
            // 
            // cmbAssignTo
            // 
            this.cmbAssignTo.LabelText = "Assign To:";
            this.cmbAssignTo.Location = new System.Drawing.Point(51, 565);
            this.cmbAssignTo.Name = "cmbAssignTo";
            this.cmbAssignTo.Size = new System.Drawing.Size(341, 58);
            this.cmbAssignTo.TabIndex = 4;
            // 
            // cmbDisposition
            // 
            this.cmbDisposition.LabelText = "Disposition:";
            this.cmbDisposition.Location = new System.Drawing.Point(51, 501);
            this.cmbDisposition.Name = "cmbDisposition";
            this.cmbDisposition.Size = new System.Drawing.Size(302, 58);
            this.cmbDisposition.TabIndex = 3;
            // 
            // TicketAdd
            // 
            this.ClientSize = new System.Drawing.Size(1201, 755);
            this.Controls.Add(this.cmbDisposition);
            this.Controls.Add(this.cmbAssignTo);
            this.Controls.Add(this.lblDesc);
            this.Controls.Add(this.txtDesc);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.btnAdd);
            this.Name = "TicketAdd";
            this.Text = "Ticket Add";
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
        private Wisej.Web.Button btnAdd;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.Ext.CKEditor.CKEditor txtDesc;
        private Wisej.Web.Label lblDesc;
        private Wisej.Web.ComboBox cmbAssignTo;
        private Wisej.Web.ComboBox cmbDisposition;
    }

}
