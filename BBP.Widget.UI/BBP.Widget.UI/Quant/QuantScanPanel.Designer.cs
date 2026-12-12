namespace BBP.WIDGET.UI
{
    partial class QuantScanPanel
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
            this.panelTop = new Wisej.Web.Panel();
            this.lblTitle = new Wisej.Web.Label();
            this.cboUniverse = new Wisej.Web.ComboBox();
            this.btnScan = new Wisej.Web.Button();
            this.lblStatus = new Wisej.Web.Label();
            this.lblIvr = new Wisej.Web.Label();
            this.nudIvr = new Wisej.Web.NumericUpDown();
            this.lblIvp = new Wisej.Web.Label();
            this.nudIvp = new Wisej.Web.NumericUpDown();
            this.lblLiq = new Wisej.Web.Label();
            this.cboLiq = new Wisej.Web.ComboBox();
            this.cboTerm = new Wisej.Web.ComboBox();
            this.chkIvHv = new Wisej.Web.CheckBox();
            this.chkEarn = new Wisej.Web.CheckBox();
            this.nudEarn = new Wisej.Web.NumericUpDown();
            this.lblDays = new Wisej.Web.Label();
            this.txtFind = new Wisej.Web.TextBox();
            this.grid = new Wisej.Web.DataGridView();
            this.colSymbol = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIvr = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIvp = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIv5d = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colHv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIvHv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIv30 = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colIv90 = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colTerm = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colLiq = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colEarn = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colBeta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCorr = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colDiv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCap = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSector = new Wisej.Web.DataGridViewTextBoxColumn();
            this.lblEmpty = new Wisej.Web.Label();
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudIvr)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudIvp)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudEarn)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.txtFind);
            this.panelTop.Controls.Add(this.lblDays);
            this.panelTop.Controls.Add(this.nudEarn);
            this.panelTop.Controls.Add(this.chkEarn);
            this.panelTop.Controls.Add(this.chkIvHv);
            this.panelTop.Controls.Add(this.cboTerm);
            this.panelTop.Controls.Add(this.cboLiq);
            this.panelTop.Controls.Add(this.lblLiq);
            this.panelTop.Controls.Add(this.nudIvp);
            this.panelTop.Controls.Add(this.lblIvp);
            this.panelTop.Controls.Add(this.nudIvr);
            this.panelTop.Controls.Add(this.lblIvr);
            this.panelTop.Controls.Add(this.lblStatus);
            this.panelTop.Controls.Add(this.btnScan);
            this.panelTop.Controls.Add(this.cboUniverse);
            this.panelTop.Controls.Add(this.lblTitle);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1200, 84);
            this.panelTop.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Font = new System.Drawing.Font("@defaultBold", 15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblTitle.Location = new System.Drawing.Point(10, 11);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(50, 22);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Scan";
            //
            // cboUniverse (the list to scan)
            //
            this.cboUniverse.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboUniverse.Location = new System.Drawing.Point(66, 7);
            this.cboUniverse.Name = "cboUniverse";
            this.cboUniverse.Size = new System.Drawing.Size(320, 30);
            this.cboUniverse.TabIndex = 1;
            this.cboUniverse.ToolTipText = "The list to scan: your watchlists, or one of TastyTrade's public lists";
            this.cboUniverse.SelectedIndexChanged += new System.EventHandler(this.cboUniverse_SelectedIndexChanged);
            //
            // btnScan
            //
            this.btnScan.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            this.btnScan.Location = new System.Drawing.Point(392, 7);
            this.btnScan.Name = "btnScan";
            this.btnScan.Size = new System.Drawing.Size(90, 30);
            this.btnScan.TabIndex = 2;
            this.btnScan.Text = "Scan";
            this.btnScan.ToolTipText = "Scan the list again (metrics are at most 5 minutes old)";
            this.btnScan.Click += new System.EventHandler(this.btnScan_Click);
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(494, 12);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(696, 20);
            this.lblStatus.TabIndex = 3;
            //
            // lblIvr
            //
            this.lblIvr.Location = new System.Drawing.Point(10, 50);
            this.lblIvr.Name = "lblIvr";
            this.lblIvr.Size = new System.Drawing.Size(70, 20);
            this.lblIvr.TabIndex = 4;
            this.lblIvr.Text = "IV Rank ≥";
            //
            // nudIvr
            //
            this.nudIvr.Location = new System.Drawing.Point(82, 46);
            this.nudIvr.Name = "nudIvr";
            this.nudIvr.Size = new System.Drawing.Size(64, 30);
            this.nudIvr.TabIndex = 5;
            this.nudIvr.Increment = new decimal(new int[] { 5, 0, 0, 0 });
            this.nudIvr.ToolTipText = "Only symbols whose IV rank (where today's IV sits between its 1-year low and high) is at least this";
            this.nudIvr.ValueChanged += new System.EventHandler(this.Filter_Changed);
            //
            // lblIvp
            //
            this.lblIvp.Location = new System.Drawing.Point(156, 50);
            this.lblIvp.Name = "lblIvp";
            this.lblIvp.Size = new System.Drawing.Size(66, 20);
            this.lblIvp.TabIndex = 6;
            this.lblIvp.Text = "IV %ile ≥";
            //
            // nudIvp
            //
            this.nudIvp.Location = new System.Drawing.Point(224, 46);
            this.nudIvp.Name = "nudIvp";
            this.nudIvp.Size = new System.Drawing.Size(64, 30);
            this.nudIvp.TabIndex = 7;
            this.nudIvp.Increment = new decimal(new int[] { 5, 0, 0, 0 });
            this.nudIvp.ToolTipText = "Only symbols whose IV percentile (share of the past year's days with lower IV) is at least this";
            this.nudIvp.ValueChanged += new System.EventHandler(this.Filter_Changed);
            //
            // lblLiq
            //
            this.lblLiq.Location = new System.Drawing.Point(298, 50);
            this.lblLiq.Name = "lblLiq";
            this.lblLiq.Size = new System.Drawing.Size(74, 20);
            this.lblLiq.TabIndex = 8;
            this.lblLiq.Text = "Liquidity ≥";
            //
            // cboLiq
            //
            this.cboLiq.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboLiq.Location = new System.Drawing.Point(374, 46);
            this.cboLiq.Name = "cboLiq";
            this.cboLiq.Size = new System.Drawing.Size(80, 30);
            this.cboLiq.TabIndex = 9;
            this.cboLiq.ToolTipText = "TastyTrade's option liquidity rating, 0 to 4 stars";
            this.cboLiq.SelectedIndexChanged += new System.EventHandler(this.Filter_Changed);
            //
            // cboTerm
            //
            this.cboTerm.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboTerm.Location = new System.Drawing.Point(464, 46);
            this.cboTerm.Name = "cboTerm";
            this.cboTerm.Size = new System.Drawing.Size(210, 30);
            this.cboTerm.TabIndex = 10;
            this.cboTerm.ToolTipText = "Term structure: 30-day IV against 90-day IV";
            this.cboTerm.SelectedIndexChanged += new System.EventHandler(this.Filter_Changed);
            //
            // chkIvHv
            //
            this.chkIvHv.Location = new System.Drawing.Point(684, 48);
            this.chkIvHv.Name = "chkIvHv";
            this.chkIvHv.Size = new System.Drawing.Size(110, 26);
            this.chkIvHv.TabIndex = 11;
            this.chkIvHv.Text = "IV above HV";
            this.chkIvHv.ToolTipText = "Only symbols whose 30-day implied volatility is above their 30-day realized volatility (options rich)";
            this.chkIvHv.CheckedChanged += new System.EventHandler(this.Filter_Changed);
            //
            // chkEarn
            //
            this.chkEarn.Location = new System.Drawing.Point(800, 48);
            this.chkEarn.Name = "chkEarn";
            this.chkEarn.Size = new System.Drawing.Size(150, 26);
            this.chkEarn.TabIndex = 12;
            this.chkEarn.Text = "No earnings within";
            this.chkEarn.ToolTipText = "Hide symbols that report earnings within this many days";
            this.chkEarn.CheckedChanged += new System.EventHandler(this.Filter_Changed);
            //
            // nudEarn
            //
            this.nudEarn.Location = new System.Drawing.Point(952, 46);
            this.nudEarn.Maximum = new decimal(new int[] { 365, 0, 0, 0 });
            this.nudEarn.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudEarn.Name = "nudEarn";
            this.nudEarn.Size = new System.Drawing.Size(60, 30);
            this.nudEarn.TabIndex = 13;
            this.nudEarn.Value = new decimal(new int[] { 30, 0, 0, 0 });
            this.nudEarn.ValueChanged += new System.EventHandler(this.Filter_Changed);
            //
            // lblDays
            //
            this.lblDays.Location = new System.Drawing.Point(1016, 50);
            this.lblDays.Name = "lblDays";
            this.lblDays.Size = new System.Drawing.Size(36, 20);
            this.lblDays.TabIndex = 14;
            this.lblDays.Text = "days";
            //
            // txtFind
            //
            this.txtFind.Location = new System.Drawing.Point(1058, 46);
            this.txtFind.Name = "txtFind";
            this.txtFind.Size = new System.Drawing.Size(130, 30);
            this.txtFind.TabIndex = 15;
            this.txtFind.Watermark = "Symbol or sector";
            this.txtFind.TextChanged += new System.EventHandler(this.Filter_Changed);
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToResizeRows = false;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colSymbol,
            this.colIvr,
            this.colIvp,
            this.colIv,
            this.colIv5d,
            this.colHv,
            this.colIvHv,
            this.colIv30,
            this.colIv90,
            this.colTerm,
            this.colLiq,
            this.colEarn,
            this.colBeta,
            this.colCorr,
            this.colDiv,
            this.colCap,
            this.colSector});
            this.grid.Dock = Wisej.Web.DockStyle.Fill;
            this.grid.Location = new System.Drawing.Point(0, 84);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.ReadOnly = true;
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 26;
            this.grid.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            this.grid.Size = new System.Drawing.Size(1200, 516);
            this.grid.TabIndex = 1;
            this.grid.CellDoubleClick += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellDoubleClick);
            //
            // colSymbol
            //
            this.colSymbol.HeaderText = "Symbol";
            this.colSymbol.Name = "colSymbol";
            this.colSymbol.ToolTipText = "Double-click to open it on the Analyze tab; right-click for more";
            this.colSymbol.Width = 80;
            //
            // colIvr
            //
            this.colIvr.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIvr.DefaultCellStyle.Format = "0";
            this.colIvr.HeaderText = "IV Rank";
            this.colIvr.Name = "colIvr";
            this.colIvr.ToolTipText = "Where today's IV index sits between its 1-year low (0) and high (100)";
            this.colIvr.ValueType = typeof(double);
            this.colIvr.Width = 76;
            //
            // colIvp
            //
            this.colIvp.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIvp.DefaultCellStyle.Format = "0";
            this.colIvp.HeaderText = "IV %ile";
            this.colIvp.Name = "colIvp";
            this.colIvp.ToolTipText = "Share of the past year's days on which IV was lower than today";
            this.colIvp.ValueType = typeof(double);
            this.colIvp.Width = 70;
            //
            // colIv
            //
            this.colIv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIv.DefaultCellStyle.Format = "0.0";
            this.colIv.HeaderText = "IV";
            this.colIv.Name = "colIv";
            this.colIv.ToolTipText = "TastyTrade's IV index, %";
            this.colIv.ValueType = typeof(double);
            this.colIv.Width = 60;
            //
            // colIv5d
            //
            this.colIv5d.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIv5d.DefaultCellStyle.Format = "+0.0;-0.0;0.0";
            this.colIv5d.HeaderText = "IV 5d Δ";
            this.colIv5d.Name = "colIv5d";
            this.colIv5d.ToolTipText = "Change in the IV index over 5 days, vol points";
            this.colIv5d.ValueType = typeof(double);
            this.colIv5d.Width = 70;
            //
            // colHv
            //
            this.colHv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colHv.DefaultCellStyle.Format = "0.0";
            this.colHv.HeaderText = "HV 30";
            this.colHv.Name = "colHv";
            this.colHv.ToolTipText = "30-day historical (realized) volatility, %";
            this.colHv.ValueType = typeof(double);
            this.colHv.Width = 64;
            //
            // colIvHv
            //
            this.colIvHv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIvHv.DefaultCellStyle.Format = "+0.0;-0.0;0.0";
            this.colIvHv.HeaderText = "IV − HV";
            this.colIvHv.Name = "colIvHv";
            this.colIvHv.ToolTipText = "30-day IV minus 30-day HV, vol points: above 0, options cost more than the stock has been moving";
            this.colIvHv.ValueType = typeof(double);
            this.colIvHv.Width = 70;
            //
            // colIv30
            //
            this.colIv30.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIv30.DefaultCellStyle.Format = "0.0";
            this.colIv30.HeaderText = "IV 30d";
            this.colIv30.Name = "colIv30";
            this.colIv30.ToolTipText = "Implied volatility at 30 days, interpolated between expirations, %";
            this.colIv30.ValueType = typeof(double);
            this.colIv30.Width = 64;
            //
            // colIv90
            //
            this.colIv90.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colIv90.DefaultCellStyle.Format = "0.0";
            this.colIv90.HeaderText = "IV 90d";
            this.colIv90.Name = "colIv90";
            this.colIv90.ToolTipText = "Implied volatility at 90 days, interpolated between expirations, %";
            this.colIv90.ValueType = typeof(double);
            this.colIv90.Width = 64;
            //
            // colTerm
            //
            this.colTerm.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colTerm.DefaultCellStyle.Format = "+0.0;-0.0;0.0";
            this.colTerm.HeaderText = "Term";
            this.colTerm.Name = "colTerm";
            this.colTerm.ToolTipText = "IV 90d minus IV 30d: below 0 (red) the front month is rich (backwardation), the setup for selling the front in a calendar";
            this.colTerm.ValueType = typeof(double);
            this.colTerm.Width = 62;
            //
            // colLiq
            //
            this.colLiq.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleCenter;
            this.colLiq.DefaultCellStyle.Format = "0 ★";
            this.colLiq.HeaderText = "Liq";
            this.colLiq.Name = "colLiq";
            this.colLiq.ToolTipText = "TastyTrade's option liquidity rating, 0 to 4 stars";
            this.colLiq.ValueType = typeof(int);
            this.colLiq.Width = 54;
            //
            // colEarn
            //
            this.colEarn.DefaultCellStyle.Format = "MMM d";
            this.colEarn.HeaderText = "Earnings";
            this.colEarn.Name = "colEarn";
            this.colEarn.ToolTipText = "Next expected earnings report (orange: within 14 days)";
            this.colEarn.ValueType = typeof(System.DateTime);
            this.colEarn.Width = 80;
            //
            // colBeta
            //
            this.colBeta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colBeta.DefaultCellStyle.Format = "0.00";
            this.colBeta.HeaderText = "Beta";
            this.colBeta.Name = "colBeta";
            this.colBeta.ValueType = typeof(double);
            this.colBeta.Width = 56;
            //
            // colCorr
            //
            this.colCorr.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCorr.DefaultCellStyle.Format = "0.00";
            this.colCorr.HeaderText = "Corr SPY";
            this.colCorr.Name = "colCorr";
            this.colCorr.ToolTipText = "3-month correlation with SPY";
            this.colCorr.ValueType = typeof(double);
            this.colCorr.Width = 72;
            //
            // colDiv
            //
            this.colDiv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colDiv.DefaultCellStyle.Format = "0.00";
            this.colDiv.HeaderText = "Div %";
            this.colDiv.Name = "colDiv";
            this.colDiv.ToolTipText = "Dividend yield, %";
            this.colDiv.ValueType = typeof(double);
            this.colDiv.Width = 58;
            //
            // colCap
            //
            this.colCap.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCap.DefaultCellStyle.Format = "#,0.0";
            this.colCap.HeaderText = "Mkt Cap $B";
            this.colCap.Name = "colCap";
            this.colCap.ValueType = typeof(double);
            this.colCap.Width = 90;
            //
            // colSector
            //
            this.colSector.AutoSizeMode = Wisej.Web.DataGridViewAutoSizeColumnMode.Fill;
            this.colSector.HeaderText = "Sector";
            this.colSector.MinimumWidth = 100;
            this.colSector.Name = "colSector";
            //
            // lblEmpty
            //
            this.lblEmpty.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblEmpty.ForeColor = System.Drawing.Color.Gray;
            this.lblEmpty.Location = new System.Drawing.Point(20, 130);
            this.lblEmpty.Name = "lblEmpty";
            this.lblEmpty.Size = new System.Drawing.Size(900, 24);
            this.lblEmpty.TabIndex = 2;
            this.lblEmpty.Visible = false;
            //
            // QuantScanPanel
            //
            this.Controls.Add(this.lblEmpty);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantScanPanel";
            this.Size = new System.Drawing.Size(1200, 600);
            this.panelTop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.nudIvr)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudIvp)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudEarn)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblTitle;
        private Wisej.Web.ComboBox cboUniverse;
        private Wisej.Web.Button btnScan;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.Label lblIvr;
        private Wisej.Web.NumericUpDown nudIvr;
        private Wisej.Web.Label lblIvp;
        private Wisej.Web.NumericUpDown nudIvp;
        private Wisej.Web.Label lblLiq;
        private Wisej.Web.ComboBox cboLiq;
        private Wisej.Web.ComboBox cboTerm;
        private Wisej.Web.CheckBox chkIvHv;
        private Wisej.Web.CheckBox chkEarn;
        private Wisej.Web.NumericUpDown nudEarn;
        private Wisej.Web.Label lblDays;
        private Wisej.Web.TextBox txtFind;
        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewTextBoxColumn colSymbol;
        private Wisej.Web.DataGridViewTextBoxColumn colIvr;
        private Wisej.Web.DataGridViewTextBoxColumn colIvp;
        private Wisej.Web.DataGridViewTextBoxColumn colIv;
        private Wisej.Web.DataGridViewTextBoxColumn colIv5d;
        private Wisej.Web.DataGridViewTextBoxColumn colHv;
        private Wisej.Web.DataGridViewTextBoxColumn colIvHv;
        private Wisej.Web.DataGridViewTextBoxColumn colIv30;
        private Wisej.Web.DataGridViewTextBoxColumn colIv90;
        private Wisej.Web.DataGridViewTextBoxColumn colTerm;
        private Wisej.Web.DataGridViewTextBoxColumn colLiq;
        private Wisej.Web.DataGridViewTextBoxColumn colEarn;
        private Wisej.Web.DataGridViewTextBoxColumn colBeta;
        private Wisej.Web.DataGridViewTextBoxColumn colCorr;
        private Wisej.Web.DataGridViewTextBoxColumn colDiv;
        private Wisej.Web.DataGridViewTextBoxColumn colCap;
        private Wisej.Web.DataGridViewTextBoxColumn colSector;
        private Wisej.Web.Label lblEmpty;
    }
}
