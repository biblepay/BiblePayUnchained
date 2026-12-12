namespace BBP.WIDGET.UI
{
    partial class TicketDashboard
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
            this.htmlPanel1 = new Wisej.Web.HtmlPanel();
            this.label3 = new Wisej.Web.Label();
            this.btnAdd = new Wisej.Web.Button();
            this.btnRefresh = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // htmlPanel1
            // 
            this.htmlPanel1.Focusable = false;
            this.htmlPanel1.Location = new System.Drawing.Point(17, 71);
            this.htmlPanel1.Name = "htmlPanel1";
            this.htmlPanel1.Size = new System.Drawing.Size(1167, 773);
            this.htmlPanel1.TabIndex = 0;
            this.htmlPanel1.TabStop = false;
            this.htmlPanel1.ElementClick += new Wisej.Web.HtmlPanelElementClickHandler(this.htmlPanel1_ElementClick);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(17, 30);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(102, 23);
            this.label3.TabIndex = 1;
            this.label3.Text = "My Tickets:";
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(1024, 33);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(160, 32);
            this.btnAdd.TabIndex = 2;
            this.btnAdd.Text = "Add new Ticket";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // btnRefresh
            // 
            this.btnRefresh.Location = new System.Drawing.Point(838, 33);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(160, 32);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = "Refresh";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // TicketDashboard
            // 
            this.ClientSize = new System.Drawing.Size(1203, 856);
            this.Controls.Add(this.btnRefresh);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.htmlPanel1);
            this.Name = "TicketDashboard";
            this.Text = "Ticket Dashboard";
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
        private Wisej.Web.HtmlPanel htmlPanel1;
        private Wisej.Web.Label label3;
        private Wisej.Web.Button btnAdd;
        private Wisej.Web.Button btnRefresh;
    }

}
