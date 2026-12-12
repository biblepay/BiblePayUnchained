namespace BBP.WIDGET.UI
{
    partial class QuantHistoryPanel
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
            this.cboDays = new Wisej.Web.ComboBox();
            this.txtSymbol = new Wisej.Web.TextBox();
            this.btnRefresh = new Wisej.Web.Button();
            this.chkOpenOnly = new Wisej.Web.CheckBox();
            this.lblStatus = new Wisej.Web.Label();
            this.grid = new Wisej.Web.DataGridView();
            this.colFilled = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSymbol = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colOrder = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colOpenClose = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colPrice = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colAccount = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSource = new Wisej.Web.DataGridViewTextBoxColumn();
            this.lblEmpty = new Wisej.Web.Label();
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.lblStatus);
            this.panelTop.Controls.Add(this.chkOpenOnly);
            this.panelTop.Controls.Add(this.btnRefresh);
            this.panelTop.Controls.Add(this.txtSymbol);
            this.panelTop.Controls.Add(this.cboDays);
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
            this.lblTitle.Size = new System.Drawing.Size(130, 22);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Filled Orders";
            //
            // cboDays
            //
            this.cboDays.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboDays.Location = new System.Drawing.Point(146, 7);
            this.cboDays.Name = "cboDays";
            this.cboDays.Size = new System.Drawing.Size(110, 30);
            this.cboDays.TabIndex = 1;
            this.cboDays.SelectedIndexChanged += new System.EventHandler(this.cboDays_SelectedIndexChanged);
            //
            // txtSymbol (optional filter; Enter or Refresh to apply)
            //
            this.txtSymbol.CharacterCasing = Wisej.Web.CharacterCasing.Upper;
            this.txtSymbol.Location = new System.Drawing.Point(264, 7);
            this.txtSymbol.MaxLength = 10;
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(110, 30);
            this.txtSymbol.TabIndex = 2;
            this.txtSymbol.Watermark = "All symbols";
            this.txtSymbol.KeyDown += new Wisej.Web.KeyEventHandler(this.txtSymbol_KeyDown);
            //
            // btnRefresh
            //
            this.btnRefresh.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/refresh.svg";
            this.btnRefresh.Location = new System.Drawing.Point(382, 7);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(30, 30);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.ToolTipText = "Load again from TastyTrade";
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // chkOpenOnly (hide closing orders and trades no longer held)
            //
            this.chkOpenOnly.Checked = true;
            this.chkOpenOnly.Location = new System.Drawing.Point(424, 9);
            this.chkOpenOnly.Name = "chkOpenOnly";
            this.chkOpenOnly.Size = new System.Drawing.Size(196, 26);
            this.chkOpenOnly.TabIndex = 4;
            this.chkOpenOnly.Text = "Show open positions only";
            this.chkOpenOnly.ToolTipText = "Only orders that opened options the account still holds";
            this.chkOpenOnly.CheckedChanged += new System.EventHandler(this.chkOpenOnly_CheckedChanged);
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(630, 12);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(560, 20);
            this.lblStatus.TabIndex = 5;
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToResizeRows = false;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colFilled,
            this.colSymbol,
            this.colOrder,
            this.colOpenClose,
            this.colPrice,
            this.colAccount,
            this.colSource});
            this.grid.Dock = Wisej.Web.DockStyle.Fill;
            this.grid.Location = new System.Drawing.Point(0, 44);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.ReadOnly = true;
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 26;
            this.grid.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            this.grid.Size = new System.Drawing.Size(1200, 556);
            this.grid.TabIndex = 1;
            //
            // colFilled (Central)
            //
            this.colFilled.HeaderText = "Filled (CT)";
            this.colFilled.Name = "colFilled";
            this.colFilled.Width = 130;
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
            this.colOrder.ToolTipText = "Hover for the legs. Right-click: Enter Closing Order, or Max Quantity";
            //
            // colOpenClose
            //
            this.colOpenClose.HeaderText = "Open / Close";
            this.colOpenClose.Name = "colOpenClose";
            this.colOpenClose.Width = 100;
            //
            // colPrice
            //
            this.colPrice.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colPrice.HeaderText = "Price";
            this.colPrice.Name = "colPrice";
            this.colPrice.ToolTipText = "The order's limit price";
            this.colPrice.Width = 90;
            //
            // colAccount
            //
            this.colAccount.HeaderText = "Account";
            this.colAccount.Name = "colAccount";
            this.colAccount.Width = 100;
            //
            // colSource
            //
            this.colSource.HeaderText = "Sent from";
            this.colSource.Name = "colSource";
            this.colSource.Width = 120;
            //
            // lblEmpty
            //
            this.lblEmpty.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblEmpty.ForeColor = System.Drawing.Color.Gray;
            this.lblEmpty.Location = new System.Drawing.Point(20, 90);
            this.lblEmpty.Name = "lblEmpty";
            this.lblEmpty.Size = new System.Drawing.Size(900, 24);
            this.lblEmpty.TabIndex = 2;
            this.lblEmpty.Text = "No filled option orders in this period.";
            this.lblEmpty.Visible = false;
            //
            // QuantHistoryPanel
            //
            this.Controls.Add(this.lblEmpty);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantHistoryPanel";
            this.Size = new System.Drawing.Size(1200, 600);
            this.panelTop.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblTitle;
        private Wisej.Web.ComboBox cboDays;
        private Wisej.Web.TextBox txtSymbol;
        private Wisej.Web.Button btnRefresh;
        private Wisej.Web.CheckBox chkOpenOnly;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewTextBoxColumn colFilled;
        private Wisej.Web.DataGridViewTextBoxColumn colSymbol;
        private Wisej.Web.DataGridViewTextBoxColumn colOrder;
        private Wisej.Web.DataGridViewTextBoxColumn colOpenClose;
        private Wisej.Web.DataGridViewTextBoxColumn colPrice;
        private Wisej.Web.DataGridViewTextBoxColumn colAccount;
        private Wisej.Web.DataGridViewTextBoxColumn colSource;
        private Wisej.Web.Label lblEmpty;
    }
}
