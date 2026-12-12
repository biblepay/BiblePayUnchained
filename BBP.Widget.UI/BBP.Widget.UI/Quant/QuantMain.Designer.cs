namespace BBP.WIDGET.UI
{
    partial class QuantMain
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
            this.tabControl1 = new Wisej.Web.TabControl();
            this.tabHome = new Wisej.Web.TabPage();
            this.watchlist = new BBP.WIDGET.UI.QuantWatchlistPanel();
            this.htmlQuote = new Wisej.Web.HtmlPanel();
            this.news = new BBP.WIDGET.UI.QuantNewsPanel();
            this.chart = new BBP.WIDGET.UI.QuantChartPanel();
            this.btnBuildTrade = new Wisej.Web.Button();
            this.btnToolbox = new Wisej.Web.Button();
            this.tabSummary = new Wisej.Web.TabPage();
            this.summary = new BBP.WIDGET.UI.QuantSummaryPanel();
            this.tabTrade = new Wisej.Web.TabPage();
            this.tabOrders = new Wisej.Web.TabPage();
            this.workingOrders = new BBP.WIDGET.UI.QuantWorkingOrdersPanel();
            this.tabHistory = new Wisej.Web.TabPage();
            this.history = new BBP.WIDGET.UI.QuantHistoryPanel();
            this.tabAnalyze = new Wisej.Web.TabPage();
            this.analyzer = new BBP.WIDGET.UI.QuantAnalyzerPanel();
            this.tabScan = new Wisej.Web.TabPage();
            this.scanner = new BBP.WIDGET.UI.QuantScanPanel();
            this.tabCalendar = new Wisej.Web.TabPage();
            this.tabControl1.SuspendLayout();
            this.tabHome.SuspendLayout();
            this.SuspendLayout();
            //
            // tabControl1
            //
            this.tabControl1.Controls.Add(this.tabHome);
            this.tabControl1.Controls.Add(this.tabSummary);
            this.tabControl1.Controls.Add(this.tabTrade);
            this.tabControl1.Controls.Add(this.tabOrders);
            this.tabControl1.Controls.Add(this.tabHistory);
            this.tabControl1.Controls.Add(this.tabAnalyze);
            this.tabControl1.Controls.Add(this.tabScan);
            this.tabControl1.Controls.Add(this.tabCalendar);
            this.tabControl1.Dock = Wisej.Web.DockStyle.Fill;
            this.tabControl1.Location = new System.Drawing.Point(0, 0);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.PageInsets = new Wisej.Web.Padding(1, 35, 1, 1);
            this.tabControl1.Size = new System.Drawing.Size(1200, 800);
            this.tabControl1.TabIndex = 0;
            this.tabControl1.SelectedIndexChanged += new System.EventHandler(this.tabControl1_SelectedIndexChanged);
            //
            // tabHome
            //
            this.tabHome.Controls.Add(this.btnBuildTrade);
            this.tabHome.Controls.Add(this.btnToolbox);
            this.tabHome.Controls.Add(this.watchlist);
            this.tabHome.Controls.Add(this.htmlQuote);
            this.tabHome.Controls.Add(this.news);
            this.tabHome.Controls.Add(this.chart);
            this.tabHome.Location = new System.Drawing.Point(1, 35);
            this.tabHome.Name = "tabHome";
            this.tabHome.Size = new System.Drawing.Size(1198, 764);
            this.tabHome.Text = "Home";
            //
            // watchlist
            //
            this.watchlist.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Bottom)
            | Wisej.Web.AnchorStyles.Left)));
            this.watchlist.Location = new System.Drawing.Point(4, 4);
            this.watchlist.Name = "watchlist";
            this.watchlist.Size = new System.Drawing.Size(300, 756);
            this.watchlist.TabIndex = 2;
            //
            // htmlQuote
            //
            this.htmlQuote.Focusable = false;
            this.htmlQuote.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)));
            this.htmlQuote.Location = new System.Drawing.Point(320, 4);
            this.htmlQuote.Name = "htmlQuote";
            this.htmlQuote.Size = new System.Drawing.Size(440, 245);
            this.htmlQuote.TabIndex = 1;
            this.htmlQuote.TabStop = false;
            //
            // news
            //
            this.news.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.news.Location = new System.Drawing.Point(764, 4);
            this.news.Name = "news";
            this.news.Size = new System.Drawing.Size(378, 245);
            this.news.TabIndex = 5;
            //
            // btnBuildTrade
            //
            this.btnBuildTrade.AccessibleName = "Build New Trade";
            this.btnBuildTrade.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnBuildTrade.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/pencil-square-o.svg";
            this.btnBuildTrade.Location = new System.Drawing.Point(1148, 8);
            this.btnBuildTrade.Name = "btnBuildTrade";
            this.btnBuildTrade.Size = new System.Drawing.Size(40, 40);
            this.btnBuildTrade.TabIndex = 4;
            this.btnBuildTrade.ToolTipText = "Build New Trade";
            this.btnBuildTrade.Click += new System.EventHandler(this.btnBuildTrade_Click);
            //
            // btnToolbox (removed at load for users who can't place orders)
            //
            this.btnToolbox.AccessibleName = "Toolbox";
            this.btnToolbox.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnToolbox.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/wrench.svg";
            this.btnToolbox.Location = new System.Drawing.Point(1148, 54);
            this.btnToolbox.Name = "btnToolbox";
            this.btnToolbox.Size = new System.Drawing.Size(40, 40);
            this.btnToolbox.TabIndex = 6;
            this.btnToolbox.ToolTipText = "Toolbox: Lighten Position and other position tools";
            this.btnToolbox.Click += new System.EventHandler(this.btnToolbox_Click);
            //
            // chart
            //
            this.chart.Anchor = ((Wisej.Web.AnchorStyles)((((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Bottom)
            | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.chart.Location = new System.Drawing.Point(320, 254);
            this.chart.Name = "chart";
            this.chart.Size = new System.Drawing.Size(870, 506);
            this.chart.TabIndex = 3;
            //
            // tabSummary (every position held; removed at load for users who can't place orders)
            //
            this.tabSummary.Controls.Add(this.summary);
            this.tabSummary.Location = new System.Drawing.Point(1, 35);
            this.tabSummary.Name = "tabSummary";
            this.tabSummary.Size = new System.Drawing.Size(1198, 764);
            this.tabSummary.Text = "Summary";
            //
            // summary
            //
            this.summary.Dock = Wisej.Web.DockStyle.Fill;
            this.summary.Location = new System.Drawing.Point(0, 0);
            this.summary.Name = "summary";
            this.summary.Size = new System.Drawing.Size(1198, 764);
            this.summary.TabIndex = 0;
            //
            // tabTrade
            //
            this.tabTrade.Location = new System.Drawing.Point(1, 35);
            this.tabTrade.Name = "tabTrade";
            this.tabTrade.Size = new System.Drawing.Size(1198, 764);
            this.tabTrade.Text = "Trade";
            //
            // tabOrders (real orders; removed at load for users who can't place them)
            //
            this.tabOrders.Controls.Add(this.workingOrders);
            this.tabOrders.Location = new System.Drawing.Point(1, 35);
            this.tabOrders.Name = "tabOrders";
            this.tabOrders.Size = new System.Drawing.Size(1198, 764);
            this.tabOrders.Text = "Orders";
            //
            // workingOrders
            //
            this.workingOrders.Dock = Wisej.Web.DockStyle.Fill;
            this.workingOrders.Location = new System.Drawing.Point(0, 0);
            this.workingOrders.Name = "workingOrders";
            this.workingOrders.Size = new System.Drawing.Size(1198, 764);
            this.workingOrders.TabIndex = 0;
            //
            // tabHistory (filled orders; removed at load for users who can't place orders)
            //
            this.tabHistory.Controls.Add(this.history);
            this.tabHistory.Location = new System.Drawing.Point(1, 35);
            this.tabHistory.Name = "tabHistory";
            this.tabHistory.Size = new System.Drawing.Size(1198, 764);
            this.tabHistory.Text = "History";
            //
            // history
            //
            this.history.Dock = Wisej.Web.DockStyle.Fill;
            this.history.Location = new System.Drawing.Point(0, 0);
            this.history.Name = "history";
            this.history.Size = new System.Drawing.Size(1198, 764);
            this.history.TabIndex = 0;
            //
            // tabAnalyze
            //
            this.tabAnalyze.Controls.Add(this.analyzer);
            this.tabAnalyze.Location = new System.Drawing.Point(1, 35);
            this.tabAnalyze.Name = "tabAnalyze";
            this.tabAnalyze.Size = new System.Drawing.Size(1198, 764);
            this.tabAnalyze.Text = "Analyze";
            //
            // analyzer
            //
            this.analyzer.Dock = Wisej.Web.DockStyle.Fill;
            this.analyzer.Location = new System.Drawing.Point(0, 0);
            this.analyzer.Name = "analyzer";
            this.analyzer.Size = new System.Drawing.Size(1198, 764);
            this.analyzer.TabIndex = 0;
            //
            // tabScan
            //
            this.tabScan.Controls.Add(this.scanner);
            this.tabScan.Location = new System.Drawing.Point(1, 35);
            this.tabScan.Name = "tabScan";
            this.tabScan.Size = new System.Drawing.Size(1198, 764);
            this.tabScan.Text = "Scan";
            //
            // scanner
            //
            this.scanner.Dock = Wisej.Web.DockStyle.Fill;
            this.scanner.Location = new System.Drawing.Point(0, 0);
            this.scanner.Name = "scanner";
            this.scanner.Size = new System.Drawing.Size(1198, 764);
            this.scanner.TabIndex = 0;
            //
            // tabCalendar
            //
            this.tabCalendar.Location = new System.Drawing.Point(1, 35);
            this.tabCalendar.Name = "tabCalendar";
            this.tabCalendar.Size = new System.Drawing.Size(1198, 764);
            this.tabCalendar.Text = "Calendar";
            //
            // QuantMain
            //
            this.ClientSize = new System.Drawing.Size(1200, 800);
            this.Controls.Add(this.tabControl1);
            this.Name = "QuantMain";
            this.Text = "Quant";
            this.WindowState = Wisej.Web.FormWindowState.Maximized;
            this.Load += new System.EventHandler(this.QuantMain_Load);
            this.tabControl1.ResumeLayout(false);
            this.tabHome.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.TabControl tabControl1;
        private Wisej.Web.TabPage tabHome;
        private BBP.WIDGET.UI.QuantNewsPanel news;
        private Wisej.Web.TabPage tabSummary;
        private BBP.WIDGET.UI.QuantSummaryPanel summary;
        private Wisej.Web.TabPage tabTrade;
        private Wisej.Web.TabPage tabAnalyze;
        private Wisej.Web.TabPage tabOrders;
        private BBP.WIDGET.UI.QuantWorkingOrdersPanel workingOrders;
        private Wisej.Web.TabPage tabHistory;
        private BBP.WIDGET.UI.QuantHistoryPanel history;
        private Wisej.Web.TabPage tabScan;
        private BBP.WIDGET.UI.QuantScanPanel scanner;
        private Wisej.Web.TabPage tabCalendar;
        private BBP.WIDGET.UI.QuantWatchlistPanel watchlist;
        private Wisej.Web.HtmlPanel htmlQuote;
        private BBP.WIDGET.UI.QuantChartPanel chart;
        private Wisej.Web.Button btnBuildTrade;
        private Wisej.Web.Button btnToolbox;
        private BBP.WIDGET.UI.QuantAnalyzerPanel analyzer;
    }
}
