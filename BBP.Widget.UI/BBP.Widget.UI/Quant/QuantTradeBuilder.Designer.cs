namespace BBP.WIDGET.UI
{
    partial class QuantTradeBuilder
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
            this.lblSymbol = new Wisej.Web.Label();
            this.txtSymbol = new Wisej.Web.TextBox();
            this.btnGo = new Wisej.Web.Button();
            this.htmlUnderlying = new Wisej.Web.HtmlPanel();
            this.chkWeeklies = new Wisej.Web.CheckBox();
            this.panelChainBar = new Wisej.Web.Panel();
            this.lblExp = new Wisej.Web.Label();
            this.cboExp = new Wisej.Web.ComboBox();
            this.lblStrikes = new Wisej.Web.Label();
            this.cboStrikes = new Wisej.Web.ComboBox();
            this.lblStatus = new Wisej.Web.Label();
            this.gridChain = new Wisej.Web.DataGridView();
            this.colCallDelta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCallIv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCallExt = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPutExt = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCallBid = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colCallAsk = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colStrike = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPutBid = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPutAsk = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPutIv = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPutDelta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.panelOrder = new Wisej.Web.Panel();
            this.orderGrid = new BBP.WIDGET.UI.QuantOrderGrid();
            this.panelButtons = new Wisej.Web.Panel();
            this.btnClear = new Wisej.Web.Button();
            this.btnSubmit = new Wisej.Web.Button();
            this.btnAddToAnalysis = new Wisej.Web.Button();
            this.chkGtc = new Wisej.Web.CheckBox();
            this.lblOrder = new Wisej.Web.Label();
            this.panelTop.SuspendLayout();
            this.panelChainBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridChain)).BeginInit();
            this.panelOrder.SuspendLayout();
            this.panelButtons.SuspendLayout();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.chkWeeklies);
            this.panelTop.Controls.Add(this.htmlUnderlying);
            this.panelTop.Controls.Add(this.btnGo);
            this.panelTop.Controls.Add(this.txtSymbol);
            this.panelTop.Controls.Add(this.lblSymbol);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1200, 48);
            this.panelTop.TabIndex = 3;
            //
            // lblSymbol
            //
            this.lblSymbol.Location = new System.Drawing.Point(10, 14);
            this.lblSymbol.Name = "lblSymbol";
            this.lblSymbol.Size = new System.Drawing.Size(56, 20);
            this.lblSymbol.TabIndex = 0;
            this.lblSymbol.Text = "Symbol";
            //
            // txtSymbol
            //
            this.txtSymbol.CharacterCasing = Wisej.Web.CharacterCasing.Upper;
            this.txtSymbol.Location = new System.Drawing.Point(68, 9);
            this.txtSymbol.MaxLength = 10;
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(110, 30);
            this.txtSymbol.TabIndex = 1;
            this.txtSymbol.Watermark = "e.g. SPY";
            this.txtSymbol.KeyDown += new Wisej.Web.KeyEventHandler(this.txtSymbol_KeyDown);
            //
            // btnGo
            //
            this.btnGo.Location = new System.Drawing.Point(184, 9);
            this.btnGo.Name = "btnGo";
            this.btnGo.Size = new System.Drawing.Size(60, 30);
            this.btnGo.TabIndex = 2;
            this.btnGo.Text = "Go";
            this.btnGo.Click += new System.EventHandler(this.btnGo_Click);
            //
            // htmlUnderlying
            //
            this.htmlUnderlying.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.htmlUnderlying.Focusable = false;
            this.htmlUnderlying.Location = new System.Drawing.Point(260, 6);
            this.htmlUnderlying.Name = "htmlUnderlying";
            this.htmlUnderlying.Size = new System.Drawing.Size(740, 38);
            this.htmlUnderlying.TabIndex = 3;
            this.htmlUnderlying.TabStop = false;
            //
            // chkWeeklies (off: only monthly / quarterly / end-of-month expirations are listed)
            //
            this.chkWeeklies.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.chkWeeklies.Location = new System.Drawing.Point(1010, 12);
            this.chkWeeklies.Name = "chkWeeklies";
            this.chkWeeklies.Size = new System.Drawing.Size(180, 24);
            this.chkWeeklies.TabIndex = 4;
            this.chkWeeklies.Text = "Show weekly options";
            this.chkWeeklies.CheckedChanged += new System.EventHandler(this.chkWeeklies_CheckedChanged);
            //
            // panelChainBar
            //
            this.panelChainBar.Controls.Add(this.lblStatus);
            this.panelChainBar.Controls.Add(this.cboStrikes);
            this.panelChainBar.Controls.Add(this.lblStrikes);
            this.panelChainBar.Controls.Add(this.cboExp);
            this.panelChainBar.Controls.Add(this.lblExp);
            this.panelChainBar.Dock = Wisej.Web.DockStyle.Top;
            this.panelChainBar.Location = new System.Drawing.Point(0, 48);
            this.panelChainBar.Name = "panelChainBar";
            this.panelChainBar.Size = new System.Drawing.Size(1200, 40);
            this.panelChainBar.TabIndex = 2;
            //
            // lblExp
            //
            this.lblExp.Location = new System.Drawing.Point(10, 11);
            this.lblExp.Name = "lblExp";
            this.lblExp.Size = new System.Drawing.Size(70, 20);
            this.lblExp.TabIndex = 0;
            this.lblExp.Text = "Expiration";
            //
            // cboExp
            //
            this.cboExp.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboExp.Location = new System.Drawing.Point(84, 5);
            this.cboExp.Name = "cboExp";
            this.cboExp.Size = new System.Drawing.Size(300, 30);
            this.cboExp.TabIndex = 1;
            this.cboExp.SelectedIndexChanged += new System.EventHandler(this.cboExp_SelectedIndexChanged);
            //
            // lblStrikes
            //
            this.lblStrikes.Location = new System.Drawing.Point(398, 11);
            this.lblStrikes.Name = "lblStrikes";
            this.lblStrikes.Size = new System.Drawing.Size(50, 20);
            this.lblStrikes.TabIndex = 2;
            this.lblStrikes.Text = "Strikes";
            //
            // cboStrikes
            //
            this.cboStrikes.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboStrikes.Location = new System.Drawing.Point(450, 5);
            this.cboStrikes.Name = "cboStrikes";
            this.cboStrikes.Size = new System.Drawing.Size(70, 30);
            this.cboStrikes.TabIndex = 3;
            this.cboStrikes.SelectedIndexChanged += new System.EventHandler(this.cboStrikes_SelectedIndexChanged);
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(534, 11);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(656, 20);
            this.lblStatus.TabIndex = 4;
            //
            // gridChain (calls left, strike in the middle, puts right; click a Bid to sell, an Ask to buy)
            //
            this.gridChain.AllowUserToAddRows = false;
            this.gridChain.AllowUserToDeleteRows = false;
            this.gridChain.AllowUserToResizeRows = false;
            this.gridChain.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colCallDelta,
            this.colCallIv,
            this.colCallExt,
            this.colCallBid,
            this.colCallAsk,
            this.colStrike,
            this.colPutBid,
            this.colPutAsk,
            this.colPutExt,
            this.colPutIv,
            this.colPutDelta});
            this.gridChain.Dock = Wisej.Web.DockStyle.Fill;
            this.gridChain.Location = new System.Drawing.Point(0, 88);
            this.gridChain.MultiSelect = false;
            this.gridChain.Name = "gridChain";
            this.gridChain.ReadOnly = true;
            this.gridChain.RowHeadersVisible = false;
            this.gridChain.RowTemplate.Height = 24;
            this.gridChain.SelectionMode = Wisej.Web.DataGridViewSelectionMode.CellSelect;
            this.gridChain.Size = new System.Drawing.Size(1200, 412);
            this.gridChain.TabIndex = 0;
            this.gridChain.CellClick += new Wisej.Web.DataGridViewCellEventHandler(this.gridChain_CellClick);
            //
            // colCallDelta
            //
            this.colCallDelta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCallDelta.HeaderText = "Call Delta";
            this.colCallDelta.Name = "colCallDelta";
            this.colCallDelta.Width = 90;
            //
            // colCallIv
            //
            this.colCallIv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCallIv.HeaderText = "Call IV";
            this.colCallIv.Name = "colCallIv";
            this.colCallIv.Width = 80;
            //
            // colCallExt (extrinsic = mark - intrinsic)
            //
            this.colCallExt.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCallExt.HeaderText = "Call Ext";
            this.colCallExt.Name = "colCallExt";
            this.colCallExt.ToolTipText = "Extrinsic (time) value: mark minus intrinsic value";
            this.colCallExt.Width = 85;
            //
            // colPutExt
            //
            this.colPutExt.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPutExt.HeaderText = "Put Ext";
            this.colPutExt.Name = "colPutExt";
            this.colPutExt.ToolTipText = "Extrinsic (time) value: mark minus intrinsic value";
            this.colPutExt.Width = 85;
            //
            // colCallBid
            //
            this.colCallBid.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCallBid.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.colCallBid.HeaderText = "Call Bid";
            this.colCallBid.Name = "colCallBid";
            this.colCallBid.ToolTipText = "Click to SELL this call";
            this.colCallBid.Width = 90;
            //
            // colCallAsk
            //
            this.colCallAsk.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colCallAsk.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(30, 111, 200);
            this.colCallAsk.HeaderText = "Call Ask";
            this.colCallAsk.Name = "colCallAsk";
            this.colCallAsk.ToolTipText = "Click to BUY this call";
            this.colCallAsk.Width = 90;
            //
            // colStrike
            //
            this.colStrike.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleCenter;
            this.colStrike.HeaderText = "Strike";
            this.colStrike.Name = "colStrike";
            this.colStrike.Width = 100;
            //
            // colPutBid
            //
            this.colPutBid.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPutBid.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(192, 57, 43);
            this.colPutBid.HeaderText = "Put Bid";
            this.colPutBid.Name = "colPutBid";
            this.colPutBid.ToolTipText = "Click to SELL this put";
            this.colPutBid.Width = 90;
            //
            // colPutAsk
            //
            this.colPutAsk.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPutAsk.DefaultCellStyle.ForeColor = System.Drawing.Color.FromArgb(30, 111, 200);
            this.colPutAsk.HeaderText = "Put Ask";
            this.colPutAsk.Name = "colPutAsk";
            this.colPutAsk.ToolTipText = "Click to BUY this put";
            this.colPutAsk.Width = 90;
            //
            // colPutIv
            //
            this.colPutIv.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPutIv.HeaderText = "Put IV";
            this.colPutIv.Name = "colPutIv";
            this.colPutIv.Width = 80;
            //
            // colPutDelta
            //
            this.colPutDelta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPutDelta.HeaderText = "Put Delta";
            this.colPutDelta.Name = "colPutDelta";
            this.colPutDelta.Width = 90;
            //
            // panelOrder
            //
            this.panelOrder.Controls.Add(this.orderGrid);
            this.panelOrder.Controls.Add(this.panelButtons);
            this.panelOrder.Controls.Add(this.lblOrder);
            this.panelOrder.Dock = Wisej.Web.DockStyle.Bottom;
            this.panelOrder.Location = new System.Drawing.Point(0, 500);
            this.panelOrder.Name = "panelOrder";
            this.panelOrder.Size = new System.Drawing.Size(1200, 300);
            this.panelOrder.TabIndex = 1;
            //
            // lblOrder
            //
            this.lblOrder.Dock = Wisej.Web.DockStyle.Top;
            this.lblOrder.Font = new System.Drawing.Font("@defaultBold", 15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblOrder.Location = new System.Drawing.Point(0, 0);
            this.lblOrder.Name = "lblOrder";
            this.lblOrder.Padding = new Wisej.Web.Padding(8, 6, 0, 0);
            this.lblOrder.Size = new System.Drawing.Size(1200, 30);
            this.lblOrder.TabIndex = 0;
            this.lblOrder.Text = "Order Entry";
            //
            // orderGrid
            //
            this.orderGrid.Dock = Wisej.Web.DockStyle.Fill;
            this.orderGrid.Location = new System.Drawing.Point(0, 30);
            this.orderGrid.Name = "orderGrid";
            this.orderGrid.Size = new System.Drawing.Size(1200, 224);
            this.orderGrid.TabIndex = 1;
            //
            // panelButtons
            //
            this.panelButtons.Controls.Add(this.chkGtc);
            this.panelButtons.Controls.Add(this.btnAddToAnalysis);
            this.panelButtons.Controls.Add(this.btnSubmit);
            this.panelButtons.Controls.Add(this.btnClear);
            this.panelButtons.Dock = Wisej.Web.DockStyle.Bottom;
            this.panelButtons.Location = new System.Drawing.Point(0, 254);
            this.panelButtons.Name = "panelButtons";
            this.panelButtons.Size = new System.Drawing.Size(1200, 46);
            this.panelButtons.TabIndex = 2;
            //
            // btnClear
            //
            this.btnClear.Location = new System.Drawing.Point(8, 8);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(100, 30);
            this.btnClear.TabIndex = 0;
            this.btnClear.Text = "Clear";
            this.btnClear.Click += new System.EventHandler(this.btnClear_Click);
            //
            // btnSubmit
            //
            this.btnSubmit.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnSubmit.Location = new System.Drawing.Point(1080, 8);
            this.btnSubmit.Name = "btnSubmit";
            this.btnSubmit.Size = new System.Drawing.Size(110, 30);
            this.btnSubmit.TabIndex = 1;
            this.btnSubmit.Text = "Submit";
            this.btnSubmit.Click += new System.EventHandler(this.btnSubmit_Click);
            //
            // btnAddToAnalysis
            //
            this.btnAddToAnalysis.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnAddToAnalysis.Location = new System.Drawing.Point(930, 8);
            this.btnAddToAnalysis.Name = "btnAddToAnalysis";
            this.btnAddToAnalysis.Size = new System.Drawing.Size(140, 30);
            this.btnAddToAnalysis.TabIndex = 2;
            this.btnAddToAnalysis.Text = "Add to Analysis";
            this.btnAddToAnalysis.ToolTipText = "Save this order as a simulated position on the Analyze tab";
            this.btnAddToAnalysis.Click += new System.EventHandler(this.btnAddToAnalysis_Click);
            //
            // chkGtc (off: a Day order, which expires at today's close)
            //
            this.chkGtc.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.chkGtc.Location = new System.Drawing.Point(850, 11);
            this.chkGtc.Name = "chkGtc";
            this.chkGtc.Size = new System.Drawing.Size(70, 24);
            this.chkGtc.TabIndex = 3;
            this.chkGtc.Text = "GTC";
            this.chkGtc.ToolTipText = "Good 'til canceled: the order stays working after today's close (off: a Day order, which expires at the close)";
            //
            // QuantTradeBuilder
            //
            this.ClientSize = new System.Drawing.Size(1200, 800);
            this.Controls.Add(this.gridChain);
            this.Controls.Add(this.panelOrder);
            this.Controls.Add(this.panelChainBar);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantTradeBuilder";
            this.StartPosition = Wisej.Web.FormStartPosition.CenterScreen;
            this.Text = "Build New Trade";
            this.Load += new System.EventHandler(this.QuantTradeBuilder_Load);
            this.panelTop.ResumeLayout(false);
            this.panelChainBar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridChain)).EndInit();
            this.panelOrder.ResumeLayout(false);
            this.panelButtons.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblSymbol;
        private Wisej.Web.TextBox txtSymbol;
        private Wisej.Web.Button btnGo;
        private Wisej.Web.HtmlPanel htmlUnderlying;
        private Wisej.Web.CheckBox chkWeeklies;
        private Wisej.Web.Panel panelChainBar;
        private Wisej.Web.Label lblExp;
        private Wisej.Web.ComboBox cboExp;
        private Wisej.Web.Label lblStrikes;
        private Wisej.Web.ComboBox cboStrikes;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.DataGridView gridChain;
        private Wisej.Web.DataGridViewTextBoxColumn colCallDelta;
        private Wisej.Web.DataGridViewTextBoxColumn colCallIv;
        private Wisej.Web.DataGridViewTextBoxColumn colCallExt;
        private Wisej.Web.DataGridViewTextBoxColumn colPutExt;
        private Wisej.Web.DataGridViewTextBoxColumn colCallBid;
        private Wisej.Web.DataGridViewTextBoxColumn colCallAsk;
        private Wisej.Web.DataGridViewTextBoxColumn colStrike;
        private Wisej.Web.DataGridViewTextBoxColumn colPutBid;
        private Wisej.Web.DataGridViewTextBoxColumn colPutAsk;
        private Wisej.Web.DataGridViewTextBoxColumn colPutIv;
        private Wisej.Web.DataGridViewTextBoxColumn colPutDelta;
        private Wisej.Web.Panel panelOrder;
        private BBP.WIDGET.UI.QuantOrderGrid orderGrid;
        private Wisej.Web.Panel panelButtons;
        private Wisej.Web.Button btnClear;
        private Wisej.Web.Button btnSubmit;
        private Wisej.Web.Button btnAddToAnalysis;
        private Wisej.Web.CheckBox chkGtc;
        private Wisej.Web.Label lblOrder;
    }
}
