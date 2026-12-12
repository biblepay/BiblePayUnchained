namespace BBP.WIDGET.UI
{
    partial class BBPUniversity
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
            this.htmlPanel2 = new Wisej.Web.HtmlPanel();
            this.SuspendLayout();
            // 
            // htmlPanel1
            // 
            this.htmlPanel1.Focusable = false;
            this.htmlPanel1.Location = new System.Drawing.Point(21, 15);
            this.htmlPanel1.Name = "htmlPanel1";
            this.htmlPanel1.Size = new System.Drawing.Size(1306, 290);
            this.htmlPanel1.TabIndex = 0;
            this.htmlPanel1.TabStop = false;
            // 
            // htmlPanel2
            // 
            this.htmlPanel2.Focusable = false;
            this.htmlPanel2.Location = new System.Drawing.Point(21, 311);
            this.htmlPanel2.Name = "htmlPanel2";
            this.htmlPanel2.Size = new System.Drawing.Size(1306, 487);
            this.htmlPanel2.TabIndex = 1;
            this.htmlPanel2.TabStop = false;
            this.htmlPanel2.ElementClick += new Wisej.Web.HtmlPanelElementClickHandler(this.htmlPanel2_ElementClick);
            // 
            // BBPUniversity
            // 
            this.ClientSize = new System.Drawing.Size(1358, 801);
            this.Controls.Add(this.htmlPanel2);
            this.Controls.Add(this.htmlPanel1);
            this.Name = "BBPUniversity";
            this.Text = "BBP University";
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
        private Wisej.Web.HtmlPanel htmlPanel2;
    }

}
