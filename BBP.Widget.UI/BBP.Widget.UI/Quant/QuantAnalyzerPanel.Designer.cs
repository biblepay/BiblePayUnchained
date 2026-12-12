namespace BBP.WIDGET.UI
{
    partial class QuantAnalyzerPanel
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
            this.txtSymbol = new Wisej.Web.TextBox();
            this.btnGo = new Wisej.Web.Button();
            this.htmlUnderlying = new Wisej.Web.HtmlPanel();
            this.lblRange = new Wisej.Web.Label();
            this.cboRange = new Wisej.Web.ComboBox();
            this.lblRate = new Wisej.Web.Label();
            this.txtRate = new Wisej.Web.TextBox();
            this.btnNewOrder = new Wisej.Web.Button();
            this.lblDiv = new Wisej.Web.Label();
            this.txtDiv = new Wisej.Web.TextBox();
            this.htmlChart = new Wisej.Web.HtmlPanel();
            this.panelBottom = new Wisej.Web.Panel();
            this.gridSlices = new Wisej.Web.DataGridView();
            this.colSlice = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPrice = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPnlNow = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPnlMid = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPnlExp = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colTimmExp = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colDelta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colGamma = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colTheta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colVega = new Wisej.Web.DataGridViewTextBoxColumn();
            this.lblPositions = new Wisej.Web.Label();
            this.panelPosHeader = new Wisej.Web.Panel();
            this.chkLive = new Wisej.Web.CheckBox();
            this.orderGrid = new BBP.WIDGET.UI.QuantOrderGrid();
            this.timerRecalc = new Wisej.Web.Timer(this.components);
            this.panelTop.SuspendLayout();
            this.panelBottom.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridSlices)).BeginInit();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.btnNewOrder);
            this.panelTop.Controls.Add(this.txtDiv);
            this.panelTop.Controls.Add(this.lblDiv);
            this.panelTop.Controls.Add(this.txtRate);
            this.panelTop.Controls.Add(this.lblRate);
            this.panelTop.Controls.Add(this.cboRange);
            this.panelTop.Controls.Add(this.lblRange);
            this.panelTop.Controls.Add(this.htmlUnderlying);
            this.panelTop.Controls.Add(this.btnGo);
            this.panelTop.Controls.Add(this.txtSymbol);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1200, 48);
            this.panelTop.TabIndex = 0;
            //
            // txtSymbol
            //
            this.txtSymbol.CharacterCasing = Wisej.Web.CharacterCasing.Upper;
            this.txtSymbol.Location = new System.Drawing.Point(8, 9);
            this.txtSymbol.MaxLength = 10;
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(90, 30);
            this.txtSymbol.TabIndex = 0;
            this.txtSymbol.KeyDown += new Wisej.Web.KeyEventHandler(this.txtSymbol_KeyDown);
            //
            // btnGo
            //
            this.btnGo.Location = new System.Drawing.Point(102, 9);
            this.btnGo.Name = "btnGo";
            this.btnGo.Size = new System.Drawing.Size(50, 30);
            this.btnGo.TabIndex = 1;
            this.btnGo.Text = "Go";
            this.btnGo.Click += new System.EventHandler(this.btnGo_Click);
            //
            // htmlUnderlying
            //
            this.htmlUnderlying.Location = new System.Drawing.Point(162, 4);
            this.htmlUnderlying.Name = "htmlUnderlying";
            this.htmlUnderlying.Size = new System.Drawing.Size(420, 40);
            this.htmlUnderlying.TabIndex = 2;
            //
            // lblRange
            //
            this.lblRange.Location = new System.Drawing.Point(592, 14);
            this.lblRange.Name = "lblRange";
            this.lblRange.Size = new System.Drawing.Size(46, 20);
            this.lblRange.TabIndex = 3;
            this.lblRange.Text = "Range";
            //
            // cboRange
            //
            this.cboRange.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboRange.Location = new System.Drawing.Point(640, 9);
            this.cboRange.Name = "cboRange";
            this.cboRange.Size = new System.Drawing.Size(80, 30);
            this.cboRange.TabIndex = 4;
            this.cboRange.ToolTipText = "Price range of the chart, around the current price";
            this.cboRange.SelectedIndexChanged += new System.EventHandler(this.cboRange_SelectedIndexChanged);
            //
            // lblRate
            //
            this.lblRate.Location = new System.Drawing.Point(734, 14);
            this.lblRate.Name = "lblRate";
            this.lblRate.Size = new System.Drawing.Size(52, 20);
            this.lblRate.TabIndex = 5;
            this.lblRate.Text = "Rate %";
            //
            // txtRate
            //
            this.txtRate.Location = new System.Drawing.Point(788, 9);
            this.txtRate.Name = "txtRate";
            this.txtRate.Size = new System.Drawing.Size(60, 30);
            this.txtRate.TabIndex = 6;
            this.txtRate.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.txtRate.ToolTipText = "Risk-free interest rate used for pricing";
            this.txtRate.TextChanged += new System.EventHandler(this.txtRate_TextChanged);
            //
            // lblDiv
            //
            this.lblDiv.Location = new System.Drawing.Point(860, 14);
            this.lblDiv.Name = "lblDiv";
            this.lblDiv.Size = new System.Drawing.Size(46, 20);
            this.lblDiv.TabIndex = 8;
            this.lblDiv.Text = "Div %";
            //
            // txtDiv
            //
            this.txtDiv.Location = new System.Drawing.Point(908, 9);
            this.txtDiv.Name = "txtDiv";
            this.txtDiv.Size = new System.Drawing.Size(60, 30);
            this.txtDiv.TabIndex = 9;
            this.txtDiv.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.txtDiv.ToolTipText = "Dividend yield of the underlying (e.g. about 1.2 for SPY)";
            this.txtDiv.TextChanged += new System.EventHandler(this.txtDiv_TextChanged);
            //
            // btnNewOrder
            //
            this.btnNewOrder.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnNewOrder.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/pencil-square-o.svg";
            this.btnNewOrder.Location = new System.Drawing.Point(1040, 9);
            this.btnNewOrder.Name = "btnNewOrder";
            this.btnNewOrder.Size = new System.Drawing.Size(150, 30);
            this.btnNewOrder.TabIndex = 7;
            this.btnNewOrder.Text = "Build New Trade";
            this.btnNewOrder.ToolTipText = "Build a new order; Add to Analysis puts it here";
            this.btnNewOrder.Click += new System.EventHandler(this.btnNewOrder_Click);
            //
            // htmlChart
            //
            this.htmlChart.Dock = Wisej.Web.DockStyle.Fill;
            this.htmlChart.Location = new System.Drawing.Point(0, 48);
            this.htmlChart.Name = "htmlChart";
            this.htmlChart.Size = new System.Drawing.Size(1200, 392);
            this.htmlChart.TabIndex = 1;
            this.htmlChart.Resize += new System.EventHandler(this.htmlChart_Resize);
            //
            // panelBottom
            //
            this.panelBottom.Controls.Add(this.orderGrid);
            this.panelBottom.Controls.Add(this.panelPosHeader);
            this.panelBottom.Controls.Add(this.gridSlices);
            this.panelBottom.Dock = Wisej.Web.DockStyle.Bottom;
            this.panelBottom.Location = new System.Drawing.Point(0, 440);
            this.panelBottom.Name = "panelBottom";
            this.panelBottom.Size = new System.Drawing.Size(1200, 360);
            this.panelBottom.TabIndex = 2;
            //
            // gridSlices
            //
            this.gridSlices.AllowUserToAddRows = false;
            this.gridSlices.AllowUserToDeleteRows = false;
            this.gridSlices.AllowUserToResizeRows = false;
            this.gridSlices.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colSlice,
            this.colPrice,
            this.colPnlNow,
            this.colPnlMid,
            this.colPnlExp,
            this.colTimmExp,
            this.colDelta,
            this.colGamma,
            this.colTheta,
            this.colVega});
            this.gridSlices.Dock = Wisej.Web.DockStyle.Top;
            this.gridSlices.Location = new System.Drawing.Point(0, 0);
            this.gridSlices.Name = "gridSlices";
            this.gridSlices.ReadOnly = true;
            this.gridSlices.RowHeadersVisible = false;
            this.gridSlices.RowTemplate.Height = 26;
            this.gridSlices.Size = new System.Drawing.Size(1200, 112);
            this.gridSlices.TabIndex = 0;
            //
            // colSlice
            //
            this.colSlice.HeaderText = "Price Slice";
            this.colSlice.Name = "colSlice";
            this.colSlice.Width = 90;
            //
            // colPrice
            //
            this.colPrice.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPrice.HeaderText = "Stk Price";
            this.colPrice.Name = "colPrice";
            this.colPrice.Width = 100;
            //
            // colPnlNow
            //
            this.colPnlNow.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPnlNow.HeaderText = "P&L Now";
            this.colPnlNow.Name = "colPnlNow";
            this.colPnlNow.ToolTipText = "P&L if the price moved there right now";
            this.colPnlNow.Width = 110;
            //
            // colPnlMid
            //
            this.colPnlMid.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPnlMid.HeaderText = "P&L @ Mid";
            this.colPnlMid.Name = "colPnlMid";
            this.colPnlMid.ToolTipText = "P&L halfway to the first expiration (purple line)";
            this.colPnlMid.Width = 110;
            //
            // colPnlExp
            //
            this.colPnlExp.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPnlExp.HeaderText = "P&L @ Exp";
            this.colPnlExp.Name = "colPnlExp";
            this.colPnlExp.ToolTipText = "P&L at the first expiration (blue line)";
            this.colPnlExp.Width = 110;
            //
            // colTimmExp
            //
            this.colTimmExp.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colTimmExp.HeaderText = "TIMM @ Exp";
            this.colTimmExp.Name = "colTimmExp";
            this.colTimmExp.ToolTipText = "P&L at the first expiration with the legs still running priced from market mids (orange line)";
            this.colTimmExp.Width = 120;
            //
            // colDelta
            //
            this.colDelta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colDelta.HeaderText = "Delta";
            this.colDelta.Name = "colDelta";
            this.colDelta.ToolTipText = "Position delta, in shares";
            this.colDelta.Width = 90;
            //
            // colGamma
            //
            this.colGamma.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colGamma.HeaderText = "Gamma";
            this.colGamma.Name = "colGamma";
            this.colGamma.ToolTipText = "Change in position delta per $1 move";
            this.colGamma.Width = 90;
            //
            // colTheta
            //
            this.colTheta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colTheta.HeaderText = "Theta";
            this.colTheta.Name = "colTheta";
            this.colTheta.ToolTipText = "Position P&L per day of time decay, in dollars";
            this.colTheta.Width = 90;
            //
            // colVega
            //
            this.colVega.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colVega.HeaderText = "Vega";
            this.colVega.Name = "colVega";
            this.colVega.ToolTipText = "Position P&L per 1 point of implied volatility, in dollars";
            this.colVega.Width = 90;
            //
            // panelPosHeader
            //
            this.panelPosHeader.Controls.Add(this.lblPositions);
            this.panelPosHeader.Controls.Add(this.chkLive);
            this.panelPosHeader.Dock = Wisej.Web.DockStyle.Top;
            this.panelPosHeader.Location = new System.Drawing.Point(0, 112);
            this.panelPosHeader.Name = "panelPosHeader";
            this.panelPosHeader.Size = new System.Drawing.Size(1200, 30);
            this.panelPosHeader.TabIndex = 1;
            //
            // lblPositions
            //
            this.lblPositions.AutoEllipsis = true;
            this.lblPositions.Dock = Wisej.Web.DockStyle.Fill;
            this.lblPositions.Location = new System.Drawing.Point(0, 0);
            this.lblPositions.Name = "lblPositions";
            this.lblPositions.Padding = new Wisej.Web.Padding(6, 6, 0, 0);
            this.lblPositions.Size = new System.Drawing.Size(1020, 30);
            this.lblPositions.TabIndex = 0;
            //
            // chkLive
            //
            this.chkLive.Checked = true;
            this.chkLive.Dock = Wisej.Web.DockStyle.Right;
            this.chkLive.Location = new System.Drawing.Point(1020, 0);
            this.chkLive.Name = "chkLive";
            this.chkLive.Size = new System.Drawing.Size(180, 30);
            this.chkLive.TabIndex = 1;
            this.chkLive.Text = "Show live positions";
            this.chkLive.ToolTipText = "Also show your broker account's option positions on this symbol (read-only)";
            this.chkLive.CheckedChanged += new System.EventHandler(this.chkLive_CheckedChanged);
            //
            // orderGrid
            //
            this.orderGrid.Dock = Wisej.Web.DockStyle.Fill;
            this.orderGrid.Location = new System.Drawing.Point(0, 142);
            this.orderGrid.Name = "orderGrid";
            this.orderGrid.Size = new System.Drawing.Size(1200, 218);
            this.orderGrid.TabIndex = 2;
            //
            // timerRecalc
            //
            this.timerRecalc.Enabled = true;
            this.timerRecalc.Interval = 1000;
            this.timerRecalc.Tick += new System.EventHandler(this.timerRecalc_Tick);
            //
            // QuantAnalyzerPanel
            //
            this.Controls.Add(this.htmlChart);
            this.Controls.Add(this.panelBottom);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantAnalyzerPanel";
            this.Size = new System.Drawing.Size(1200, 800);
            this.panelTop.ResumeLayout(false);
            this.panelBottom.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridSlices)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.TextBox txtSymbol;
        private Wisej.Web.Button btnGo;
        private Wisej.Web.HtmlPanel htmlUnderlying;
        private Wisej.Web.Label lblRange;
        private Wisej.Web.ComboBox cboRange;
        private Wisej.Web.Label lblRate;
        private Wisej.Web.TextBox txtRate;
        private Wisej.Web.Button btnNewOrder;
        private Wisej.Web.Label lblDiv;
        private Wisej.Web.TextBox txtDiv;
        private Wisej.Web.HtmlPanel htmlChart;
        private Wisej.Web.Panel panelBottom;
        private Wisej.Web.DataGridView gridSlices;
        private Wisej.Web.DataGridViewTextBoxColumn colSlice;
        private Wisej.Web.DataGridViewTextBoxColumn colPrice;
        private Wisej.Web.DataGridViewTextBoxColumn colPnlNow;
        private Wisej.Web.DataGridViewTextBoxColumn colPnlMid;
        private Wisej.Web.DataGridViewTextBoxColumn colPnlExp;
        private Wisej.Web.DataGridViewTextBoxColumn colTimmExp;
        private Wisej.Web.DataGridViewTextBoxColumn colDelta;
        private Wisej.Web.DataGridViewTextBoxColumn colGamma;
        private Wisej.Web.DataGridViewTextBoxColumn colTheta;
        private Wisej.Web.DataGridViewTextBoxColumn colVega;
        private Wisej.Web.Label lblPositions;
        private Wisej.Web.Panel panelPosHeader;
        private Wisej.Web.CheckBox chkLive;
        private QuantOrderGrid orderGrid;
        private Wisej.Web.Timer timerRecalc;
    }
}
