namespace BBP.WIDGET.UI
{
    partial class PrayerList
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
            this.btnAdd = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // htmlPanel1
            // 
            this.htmlPanel1.Focusable = false;
            this.htmlPanel1.Location = new System.Drawing.Point(17, 46);
            this.htmlPanel1.Name = "htmlPanel1";
            this.htmlPanel1.Size = new System.Drawing.Size(1167, 786);
            this.htmlPanel1.TabIndex = 0;
            this.htmlPanel1.TabStop = false;
            this.htmlPanel1.ElementClick += new Wisej.Web.HtmlPanelElementClickHandler(this.htmlPanel1_ElementClick);
            // 
            // btnAdd
            // 
            this.btnAdd.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/user-plus.svg";
            this.btnAdd.Location = new System.Drawing.Point(1066, 12);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(118, 19);
            this.btnAdd.TabIndex = 2;
            this.btnAdd.Text = "Add Prayer";
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // PrayerList
            // 
            this.ClientSize = new System.Drawing.Size(1203, 856);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.htmlPanel1);
            this.Name = "PrayerList";
            this.Text = "Prayer Dashboard";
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
        private Wisej.Web.HtmlPanel htmlPanel1;
        private Wisej.Web.Button btnAdd;
    }

}
