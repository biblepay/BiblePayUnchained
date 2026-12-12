namespace BBP.WIDGET.UI
{
    partial class AdminAddExpenseAndRevenue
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
            this.cmbCharityName = new Wisej.Web.ComboBox();
            this.txtAsOfDate = new Wisej.Web.TextBox();
            this.txtNotes = new Wisej.Web.TextBox();
            this.btnAdd = new Wisej.Web.Button();
            this.txtAmount = new Wisej.Web.TextBox();
            this.SuspendLayout();
            // 
            // cmbCharityName
            // 
            this.cmbCharityName.LabelText = "Charity Name";
            this.cmbCharityName.Location = new System.Drawing.Point(50, 70);
            this.cmbCharityName.Name = "cmbCharityName";
            this.cmbCharityName.Size = new System.Drawing.Size(360, 50);
            this.cmbCharityName.TabIndex = 0;
            // 
            // txtAsOfDate
            // 
            this.txtAsOfDate.LabelText = "As of Date:";
            this.txtAsOfDate.Location = new System.Drawing.Point(51, 165);
            this.txtAsOfDate.Name = "txtAsOfDate";
            this.txtAsOfDate.Size = new System.Drawing.Size(358, 50);
            this.txtAsOfDate.TabIndex = 1;
            // 
            // txtNotes
            // 
            this.txtNotes.LabelText = "Notes:";
            this.txtNotes.Location = new System.Drawing.Point(50, 255);
            this.txtNotes.Name = "txtNotes";
            this.txtNotes.Size = new System.Drawing.Size(358, 50);
            this.txtNotes.TabIndex = 2;
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(50, 476);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(214, 60);
            this.btnAdd.TabIndex = 3;
            this.btnAdd.Text = "Add Expense and Revenue";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // txtAmount
            // 
            this.txtAmount.LabelText = "Amount:";
            this.txtAmount.Location = new System.Drawing.Point(50, 336);
            this.txtAmount.Name = "txtAmount";
            this.txtAmount.Size = new System.Drawing.Size(358, 50);
            this.txtAmount.TabIndex = 4;
            // 
            // AdminAddExpenseAndRevenue
            // 
            this.ClientSize = new System.Drawing.Size(800, 651);
            this.Controls.Add(this.txtAmount);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.txtNotes);
            this.Controls.Add(this.txtAsOfDate);
            this.Controls.Add(this.cmbCharityName);
            this.Name = "AdminAddExpenseAndRevenue";
            this.Text = "Admin - Add Expense and Revenue";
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
        private Wisej.Web.ComboBox cmbCharityName;
        private Wisej.Web.TextBox txtAsOfDate;
        private Wisej.Web.TextBox txtNotes;
        private Wisej.Web.Button btnAdd;
        private Wisej.Web.TextBox txtAmount;
    }

}
