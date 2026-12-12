namespace BBP.WIDGET.UI
{
    partial class QuantSummaryPanel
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
            this.components = new System.ComponentModel.Container();
            this.panelTop = new Wisej.Web.Panel();
            this.lblTitle = new Wisej.Web.Label();
            this.btnRefresh = new Wisej.Web.Button();
            this.btnExpand = new Wisej.Web.Button();
            this.lblTotals = new Wisej.Web.Label();
            this.lblStatus = new Wisej.Web.Label();
            this.grid = new Wisej.Web.DataGridView();
            this.colExpand = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSymbol = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colQty = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPrice = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colDelta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colGamma = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colTheta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colVega = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPnl = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colExp = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colAccount = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colTool = new Wisej.Web.DataGridViewImageColumn();
            this.lblEmpty = new Wisej.Web.Label();
            this.timerRefresh = new Wisej.Web.Timer(this.components);
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.lblStatus);
            this.panelTop.Controls.Add(this.lblTotals);
            this.panelTop.Controls.Add(this.btnExpand);
            this.panelTop.Controls.Add(this.btnRefresh);
            this.panelTop.Controls.Add(this.lblTitle);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1200, 72);
            this.panelTop.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Font = new System.Drawing.Font("@defaultBold", 15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblTitle.Location = new System.Drawing.Point(10, 11);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(90, 22);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Positions";
            //
            // btnRefresh
            //
            this.btnRefresh.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            this.btnRefresh.Location = new System.Drawing.Point(106, 7);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(30, 30);
            this.btnRefresh.TabIndex = 1;
            this.btnRefresh.ToolTipText = "Load again from TastyTrade (it also refreshes every minute while this tab is shown)";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // btnExpand
            //
            this.btnExpand.Location = new System.Drawing.Point(144, 7);
            this.btnExpand.Name = "btnExpand";
            this.btnExpand.Size = new System.Drawing.Size(110, 30);
            this.btnExpand.TabIndex = 2;
            this.btnExpand.Text = "Expand all";
            this.btnExpand.ToolTipText = "Show or hide the legs of every symbol";
            this.btnExpand.Click += new System.EventHandler(this.btnExpand_Click);
            //
            // lblTotals
            //
            this.lblTotals.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblTotals.AllowHtml = true;
            this.lblTotals.AutoEllipsis = true;
            this.lblTotals.Location = new System.Drawing.Point(266, 12);
            this.lblTotals.Name = "lblTotals";
            this.lblTotals.Size = new System.Drawing.Size(924, 20);
            this.lblTotals.TabIndex = 3;
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(10, 44);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(1180, 20);
            this.lblStatus.TabIndex = 4;
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToResizeRows = false;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colExpand,
            this.colSymbol,
            this.colQty,
            this.colPrice,
            this.colDelta,
            this.colGamma,
            this.colTheta,
            this.colVega,
            this.colPnl,
            this.colExp,
            this.colAccount,
            this.colTool});
            this.grid.Dock = Wisej.Web.DockStyle.Fill;
            this.grid.Location = new System.Drawing.Point(0, 72);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.ReadOnly = true;
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 26;
            this.grid.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            this.grid.Size = new System.Drawing.Size(1200, 528);
            this.grid.TabIndex = 1;
            this.grid.CellClick += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellClick);
            this.grid.CellDoubleClick += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellDoubleClick);
            //
            // colExpand
            //
            this.colExpand.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleCenter;
            this.colExpand.HeaderText = " ";
            this.colExpand.Name = "colExpand";
            this.colExpand.ToolTipText = "Show or hide the legs";
            this.colExpand.Width = 32;
            //
            // colSymbol
            //
            this.colSymbol.HeaderText = "Symbol / Leg";
            this.colSymbol.Name = "colSymbol";
            this.colSymbol.ToolTipText = "Click a symbol to show its legs; double-click to open it on the Analyze tab";
            this.colSymbol.Width = 230;
            //
            // colQty
            //
            this.colQty.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colQty.HeaderText = "Qty";
            this.colQty.Name = "colQty";
            this.colQty.ToolTipText = "Symbol: option contracts held (long and short added up) and shares. Leg: signed quantity";
            this.colQty.Width = 110;
            //
            // colPrice
            //
            this.colPrice.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPrice.HeaderText = "Price / Mark";
            this.colPrice.Name = "colPrice";
            this.colPrice.ToolTipText = "Symbol: the underlying's price. Leg: its mark (mid), with the average open price on hover";
            this.colPrice.Width = 100;
            //
            // colDelta
            //
            this.colDelta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colDelta.HeaderText = "Delta";
            this.colDelta.Name = "colDelta";
            this.colDelta.ToolTipText = "Position delta in shares (per-share delta x quantity x multiplier)";
            this.colDelta.Width = 90;
            //
            // colGamma
            //
            this.colGamma.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colGamma.HeaderText = "Gamma";
            this.colGamma.Name = "colGamma";
            this.colGamma.ToolTipText = "Change in the position's delta for a $1 move, shares";
            this.colGamma.Width = 80;
            //
            // colTheta
            //
            this.colTheta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colTheta.HeaderText = "Theta $/day";
            this.colTheta.Name = "colTheta";
            this.colTheta.ToolTipText = "What the position makes (+) or loses (-) per day from time decay";
            this.colTheta.Width = 96;
            //
            // colVega
            //
            this.colVega.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colVega.HeaderText = "Vega $";
            this.colVega.Name = "colVega";
            this.colVega.ToolTipText = "What the position makes (+) or loses (-) if implied volatility rises one point";
            this.colVega.Width = 86;
            //
            // colPnl
            //
            this.colPnl.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPnl.HeaderText = "P/L Open";
            this.colPnl.Name = "colPnl";
            this.colPnl.ToolTipText = "Mark against the average open price";
            this.colPnl.Width = 96;
            //
            // colExp
            //
            this.colExp.HeaderText = "Expires";
            this.colExp.Name = "colExp";
            this.colExp.ToolTipText = "Symbol: the nearest expiration held. Leg: days left";
            this.colExp.Width = 110;
            //
            // colAccount
            //
            this.colAccount.AutoSizeMode = Wisej.Web.DataGridViewAutoSizeColumnMode.Fill;
            this.colAccount.HeaderText = "Account";
            this.colAccount.MinimumWidth = 80;
            this.colAccount.Name = "colAccount";
            //
            // colTool
            //
            this.colTool.CellImageSource = "resource.wx/Wisej.Ext.FontAwesome/wrench.svg";
            this.colTool.HeaderText = " ";
            this.colTool.Name = "colTool";
            this.colTool.ToolTipText = "Toolbox: Lighten Position and other tools for this symbol";
            this.colTool.Width = 44;
            //
            // lblEmpty
            //
            this.lblEmpty.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblEmpty.ForeColor = System.Drawing.Color.Gray;
            this.lblEmpty.Location = new System.Drawing.Point(20, 120);
            this.lblEmpty.Name = "lblEmpty";
            this.lblEmpty.Size = new System.Drawing.Size(900, 24);
            this.lblEmpty.TabIndex = 2;
            this.lblEmpty.Text = "No open positions.";
            this.lblEmpty.Visible = false;
            //
            // timerRefresh
            //
            this.timerRefresh.Interval = 60000;
            this.timerRefresh.Tick += new System.EventHandler(this.timerRefresh_Tick);
            //
            // QuantSummaryPanel
            //
            this.Controls.Add(this.lblEmpty);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantSummaryPanel";
            this.Size = new System.Drawing.Size(1200, 600);
            this.panelTop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblTitle;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.Button btnExpand;
        private Wisej.Web.Label lblTotals;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewTextBoxColumn colExpand;
        private Wisej.Web.DataGridViewTextBoxColumn colSymbol;
        private Wisej.Web.DataGridViewTextBoxColumn colQty;
        private Wisej.Web.DataGridViewTextBoxColumn colPrice;
        private Wisej.Web.DataGridViewTextBoxColumn colDelta;
        private Wisej.Web.DataGridViewTextBoxColumn colGamma;
        private Wisej.Web.DataGridViewTextBoxColumn colTheta;
        private Wisej.Web.DataGridViewTextBoxColumn colVega;
        private Wisej.Web.DataGridViewTextBoxColumn colPnl;
        private Wisej.Web.DataGridViewTextBoxColumn colExp;
        private Wisej.Web.DataGridViewTextBoxColumn colAccount;
        private Wisej.Web.DataGridViewImageColumn colTool;
        private Wisej.Web.Label lblEmpty;
        private Wisej.Web.Timer timerRefresh;
    }
}
