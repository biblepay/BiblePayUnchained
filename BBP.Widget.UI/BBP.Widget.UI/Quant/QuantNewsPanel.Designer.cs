namespace BBP.WIDGET.UI
{
    partial class QuantNewsPanel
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
            this.components = new System.ComponentModel.Container();
            this.panelHeader = new Wisej.Web.Panel();
            this.lblTitle = new Wisej.Web.Label();
            this.btnRefresh = new Wisej.Web.Button();
            this.htmlNews = new Wisej.Web.HtmlPanel();
            this.timerRefresh = new Wisej.Web.Timer(this.components);
            this.panelHeader.SuspendLayout();
            this.SuspendLayout();
            //
            // panelHeader
            //
            this.panelHeader.Controls.Add(this.lblTitle);
            this.panelHeader.Controls.Add(this.btnRefresh);
            this.panelHeader.Dock = Wisej.Web.DockStyle.Top;
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Padding = new Wisej.Web.Padding(6, 2, 2, 2);
            this.panelHeader.Size = new System.Drawing.Size(380, 30);
            this.panelHeader.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Dock = Wisej.Web.DockStyle.Fill;
            this.lblTitle.Font = new System.Drawing.Font("@defaultBold", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Text = "News";
            this.lblTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // btnRefresh
            //
            this.btnRefresh.Dock = Wisej.Web.DockStyle.Right;
            this.btnRefresh.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(26, 26);
            this.btnRefresh.TabIndex = 1;
            this.btnRefresh.ToolTipText = "Refresh headlines";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // htmlNews
            //
            this.htmlNews.Dock = Wisej.Web.DockStyle.Fill;
            this.htmlNews.Focusable = false;
            this.htmlNews.Name = "htmlNews";
            this.htmlNews.TabIndex = 2;
            this.htmlNews.TabStop = false;
            this.htmlNews.ElementClick += new Wisej.Web.HtmlPanelElementClickHandler(this.htmlNews_ElementClick);
            //
            // timerRefresh
            //
            this.timerRefresh.Enabled = true;
            this.timerRefresh.Interval = 300000;
            this.timerRefresh.Tick += new System.EventHandler(this.timerRefresh_Tick);
            //
            // QuantNewsPanel
            //
            this.BorderStyle = Wisej.Web.BorderStyle.Solid;
            this.Controls.Add(this.htmlNews);
            this.Controls.Add(this.panelHeader);
            this.Name = "QuantNewsPanel";
            this.Size = new System.Drawing.Size(380, 245);
            this.panelHeader.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private Wisej.Web.Panel panelHeader;
        private Wisej.Web.Label lblTitle;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.HtmlPanel htmlNews;
        private Wisej.Web.Timer timerRefresh;
    }
}
