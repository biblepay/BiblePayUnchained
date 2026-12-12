namespace BBP.WIDGET.UI
{
    partial class QuantWorkingOrdersPanel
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
            this.chkShowDone = new Wisej.Web.CheckBox();
            this.lblStatus = new Wisej.Web.Label();
            this.grid = new Wisej.Web.DataGridView();
            this.colTime = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSymbol = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colOrder = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPrice = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colNat = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colStatus = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colAccount = new Wisej.Web.DataGridViewTextBoxColumn();
            this.lblEmpty = new Wisej.Web.Label();
            this.panelEdit = new Wisej.Web.Panel();
            this.lblSelected = new Wisej.Web.Label();
            this.lblNatural = new Wisej.Web.Label();
            this.lblTakeEnd = new Wisej.Web.Label();
            this.trackPrice = new Wisej.Web.TrackBar();
            this.lblGiveEnd = new Wisej.Web.Label();
            this.txtNewPrice = new Wisej.Web.TextBox();
            this.lblGive = new Wisej.Web.Label();
            this.lblNewEffect = new Wisej.Web.Label();
            this.btnReplace = new Wisej.Web.Button();
            this.btnCancelOrder = new Wisej.Web.Button();
            this.btnAuto = new Wisej.Web.Button();
            this.timerRefresh = new Wisej.Web.Timer(this.components);
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.panelEdit.SuspendLayout();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.lblStatus);
            this.panelTop.Controls.Add(this.chkShowDone);
            this.panelTop.Controls.Add(this.btnRefresh);
            this.panelTop.Controls.Add(this.lblTitle);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1200, 44);
            this.panelTop.TabIndex = 0;
            //
            // lblTitle
            //
            this.lblTitle.Font = new System.Drawing.Font("@defaultBold", 15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblTitle.Location = new System.Drawing.Point(10, 11);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(140, 22);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Working Orders";
            //
            // btnRefresh
            //
            this.btnRefresh.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            this.btnRefresh.Location = new System.Drawing.Point(156, 7);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(30, 30);
            this.btnRefresh.TabIndex = 1;
            this.btnRefresh.ToolTipText = "Refresh from the broker";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // chkShowDone
            //
            this.chkShowDone.Checked = true;
            this.chkShowDone.Location = new System.Drawing.Point(200, 10);
            this.chkShowDone.Name = "chkShowDone";
            this.chkShowDone.Size = new System.Drawing.Size(230, 24);
            this.chkShowDone.TabIndex = 2;
            this.chkShowDone.Text = "Show filled / cancelled (24 h)";
            this.chkShowDone.CheckedChanged += new System.EventHandler(this.chkShowDone_CheckedChanged);
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(440, 12);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(750, 20);
            this.lblStatus.TabIndex = 3;
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToResizeRows = false;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colTime,
            this.colSymbol,
            this.colOrder,
            this.colPrice,
            this.colNat,
            this.colStatus,
            this.colAccount});
            this.grid.Dock = Wisej.Web.DockStyle.Fill;
            this.grid.Location = new System.Drawing.Point(0, 44);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.ReadOnly = true;
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 26;
            this.grid.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            this.grid.Size = new System.Drawing.Size(1200, 456);
            this.grid.TabIndex = 1;
            this.grid.SelectionChanged += new System.EventHandler(this.grid_SelectionChanged);
            //
            // colTime (Central)
            //
            this.colTime.HeaderText = "Placed (CT)";
            this.colTime.Name = "colTime";
            this.colTime.Width = 120;
            //
            // colSymbol
            //
            this.colSymbol.HeaderText = "Symbol";
            this.colSymbol.Name = "colSymbol";
            this.colSymbol.Width = 70;
            //
            // colOrder
            //
            this.colOrder.AutoSizeMode = Wisej.Web.DataGridViewAutoSizeColumnMode.Fill;
            this.colOrder.HeaderText = "Order";
            this.colOrder.Name = "colOrder";
            this.colOrder.ToolTipText = "Hover for the legs. Right-click a working order: Give 1%, Take 1%, Cancel";
            //
            // colPrice
            //
            this.colPrice.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPrice.HeaderText = "Limit";
            this.colPrice.Name = "colPrice";
            this.colPrice.Width = 90;
            //
            // colNat
            //
            this.colNat.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleCenter;
            this.colNat.HeaderText = "Bid / Mid / Ask";
            this.colNat.Name = "colNat";
            this.colNat.ToolTipText = "The spread's live natural prices, in the order's own terms (debit or credit)";
            this.colNat.Width = 150;
            //
            // colStatus
            //
            this.colStatus.HeaderText = "Status";
            this.colStatus.Name = "colStatus";
            this.colStatus.Width = 380;
            //
            // colAccount
            //
            this.colAccount.HeaderText = "Account";
            this.colAccount.Name = "colAccount";
            this.colAccount.Width = 100;
            //
            // lblEmpty
            //
            this.lblEmpty.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblEmpty.ForeColor = System.Drawing.Color.Gray;
            this.lblEmpty.Location = new System.Drawing.Point(20, 90);
            this.lblEmpty.Name = "lblEmpty";
            this.lblEmpty.Size = new System.Drawing.Size(900, 24);
            this.lblEmpty.TabIndex = 3;
            this.lblEmpty.Text = "No orders. Build one on the Trade tab, then Submit to review and send it.";
            this.lblEmpty.Visible = false;
            //
            // panelEdit (the selected order: slider from take to give, then Replace)
            //
            this.panelEdit.Controls.Add(this.btnAuto);
            this.panelEdit.Controls.Add(this.btnCancelOrder);
            this.panelEdit.Controls.Add(this.btnReplace);
            this.panelEdit.Controls.Add(this.lblGive);
            this.panelEdit.Controls.Add(this.lblNewEffect);
            this.panelEdit.Controls.Add(this.txtNewPrice);
            this.panelEdit.Controls.Add(this.lblGiveEnd);
            this.panelEdit.Controls.Add(this.trackPrice);
            this.panelEdit.Controls.Add(this.lblTakeEnd);
            this.panelEdit.Controls.Add(this.lblNatural);
            this.panelEdit.Controls.Add(this.lblSelected);
            this.panelEdit.Dock = Wisej.Web.DockStyle.Bottom;
            this.panelEdit.Location = new System.Drawing.Point(0, 500);
            this.panelEdit.Name = "panelEdit";
            this.panelEdit.Size = new System.Drawing.Size(1200, 96);
            this.panelEdit.TabIndex = 2;
            //
            // lblSelected
            //
            this.lblSelected.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblSelected.AutoEllipsis = true;
            this.lblSelected.Font = new System.Drawing.Font("@defaultBold", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblSelected.Location = new System.Drawing.Point(10, 8);
            this.lblSelected.Name = "lblSelected";
            this.lblSelected.Size = new System.Drawing.Size(860, 20);
            this.lblSelected.TabIndex = 0;
            //
            // lblNatural
            //
            this.lblNatural.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblNatural.ForeColor = System.Drawing.Color.Gray;
            this.lblNatural.Location = new System.Drawing.Point(880, 8);
            this.lblNatural.Name = "lblNatural";
            this.lblNatural.Size = new System.Drawing.Size(310, 20);
            this.lblNatural.TabIndex = 1;
            this.lblNatural.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblTakeEnd
            //
            this.lblTakeEnd.ForeColor = System.Drawing.Color.FromArgb(30, 142, 62);
            this.lblTakeEnd.Location = new System.Drawing.Point(10, 50);
            this.lblTakeEnd.Name = "lblTakeEnd";
            this.lblTakeEnd.Size = new System.Drawing.Size(40, 20);
            this.lblTakeEnd.TabIndex = 2;
            this.lblTakeEnd.Text = "Take";
            //
            // trackPrice (left = take a better price, right = give more to get filled)
            //
            this.trackPrice.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.trackPrice.Location = new System.Drawing.Point(52, 38);
            this.trackPrice.Name = "trackPrice";
            this.trackPrice.Size = new System.Drawing.Size(520, 44);
            this.trackPrice.TabIndex = 3;
            this.trackPrice.ToolTipText = "Drag left to take a better price, right to give more and fill sooner; then Replace";
            this.trackPrice.ValueChanged += new System.EventHandler(this.trackPrice_ValueChanged);
            //
            // lblGiveEnd
            //
            this.lblGiveEnd.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblGiveEnd.ForeColor = System.Drawing.Color.FromArgb(217, 48, 37);
            this.lblGiveEnd.Location = new System.Drawing.Point(578, 50);
            this.lblGiveEnd.Name = "lblGiveEnd";
            this.lblGiveEnd.Size = new System.Drawing.Size(40, 20);
            this.lblGiveEnd.TabIndex = 4;
            this.lblGiveEnd.Text = "Give";
            //
            // txtNewPrice
            //
            this.txtNewPrice.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.txtNewPrice.Location = new System.Drawing.Point(626, 45);
            this.txtNewPrice.Name = "txtNewPrice";
            this.txtNewPrice.Size = new System.Drawing.Size(90, 30);
            this.txtNewPrice.TabIndex = 5;
            this.txtNewPrice.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.txtNewPrice.ToolTipText = "New limit price per spread";
            this.txtNewPrice.TextChanged += new System.EventHandler(this.txtNewPrice_TextChanged);
            //
            // lblNewEffect (CR / DR of the price typed, so it's clear what it means)
            //
            this.lblNewEffect.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblNewEffect.Font = new System.Drawing.Font("@defaultBold", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblNewEffect.Location = new System.Drawing.Point(720, 50);
            this.lblNewEffect.Name = "lblNewEffect";
            this.lblNewEffect.Size = new System.Drawing.Size(32, 20);
            this.lblNewEffect.TabIndex = 6;
            //
            // lblGive
            //
            this.lblGive.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblGive.Location = new System.Drawing.Point(756, 50);
            this.lblGive.Name = "lblGive";
            this.lblGive.Size = new System.Drawing.Size(90, 20);
            this.lblGive.TabIndex = 6;
            //
            // btnReplace
            //
            this.btnReplace.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnReplace.Location = new System.Drawing.Point(940, 45);
            this.btnReplace.Name = "btnReplace";
            this.btnReplace.Size = new System.Drawing.Size(110, 30);
            this.btnReplace.TabIndex = 7;
            this.btnReplace.Text = "Replace";
            this.btnReplace.ToolTipText = "Cancel-replace the order at the new price (a real order change)";
            this.btnReplace.Click += new System.EventHandler(this.btnReplace_Click);
            //
            // btnCancelOrder
            //
            this.btnCancelOrder.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnCancelOrder.Location = new System.Drawing.Point(1060, 45);
            this.btnCancelOrder.Name = "btnCancelOrder";
            this.btnCancelOrder.Size = new System.Drawing.Size(130, 30);
            this.btnCancelOrder.TabIndex = 8;
            this.btnCancelOrder.Text = "Cancel Order";
            this.btnCancelOrder.Click += new System.EventHandler(this.btnCancelOrder_Click);
            //
            // btnAuto (auto-work: the API steps the price toward a fill, up to a cap)
            //
            this.btnAuto.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnAuto.Location = new System.Drawing.Point(820, 45);
            this.btnAuto.Name = "btnAuto";
            this.btnAuto.Size = new System.Drawing.Size(110, 30);
            this.btnAuto.TabIndex = 9;
            this.btnAuto.Text = "Auto-work...";
            this.btnAuto.ToolTipText = "Step the price toward a fill every few seconds, up to your cap";
            this.btnAuto.Click += new System.EventHandler(this.btnAuto_Click);
            //
            // timerRefresh (while the tab is shown)
            //
            this.timerRefresh.Interval = 5000;
            this.timerRefresh.Tick += new System.EventHandler(this.timerRefresh_Tick);
            //
            // QuantWorkingOrdersPanel
            //
            this.Controls.Add(this.lblEmpty);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelEdit);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantWorkingOrdersPanel";
            this.Size = new System.Drawing.Size(1200, 596);
            this.panelTop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.panelEdit.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblTitle;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.CheckBox chkShowDone;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewTextBoxColumn colTime;
        private Wisej.Web.DataGridViewTextBoxColumn colSymbol;
        private Wisej.Web.DataGridViewTextBoxColumn colOrder;
        private Wisej.Web.DataGridViewTextBoxColumn colPrice;
        private Wisej.Web.DataGridViewTextBoxColumn colNat;
        private Wisej.Web.DataGridViewTextBoxColumn colStatus;
        private Wisej.Web.DataGridViewTextBoxColumn colAccount;
        private Wisej.Web.Label lblEmpty;
        private Wisej.Web.Panel panelEdit;
        private Wisej.Web.Label lblSelected;
        private Wisej.Web.Label lblNatural;
        private Wisej.Web.Label lblTakeEnd;
        private Wisej.Web.TrackBar trackPrice;
        private Wisej.Web.Label lblGiveEnd;
        private Wisej.Web.TextBox txtNewPrice;
        private Wisej.Web.Label lblGive;
        private Wisej.Web.Label lblNewEffect;
        private Wisej.Web.Button btnReplace;
        private Wisej.Web.Button btnCancelOrder;
        private Wisej.Web.Button btnAuto;
        private Wisej.Web.Timer timerRefresh;
    }
}
