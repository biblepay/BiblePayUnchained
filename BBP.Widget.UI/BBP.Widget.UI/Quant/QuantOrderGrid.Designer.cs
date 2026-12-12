namespace BBP.WIDGET.UI
{
    partial class QuantOrderGrid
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
            this.grid = new Wisej.Web.DataGridView();
            this.colInclude = new Wisej.Web.DataGridViewCheckBoxColumn();
            this.colNet = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSpread = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colSide = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colQty = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colExp = new Wisej.Web.DataGridViewComboBoxColumn();
            this.colStrike = new Wisej.Web.DataGridViewComboBoxColumn();
            this.colType = new Wisej.Web.DataGridViewComboBoxColumn();
            this.colBid = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colAsk = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colMark = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colDelta = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colRemove = new Wisej.Web.DataGridViewImageColumn();
            this.panelSummary = new Wisej.Web.Panel();
            this.lblNat = new Wisej.Web.Label();
            this.lblLimit = new Wisej.Web.Label();
            this.txtPrice = new Wisej.Web.TextBox();
            this.lblEffect = new Wisej.Web.Label();
            this.lblTotal = new Wisej.Web.Label();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.panelSummary.SuspendLayout();
            this.SuspendLayout();
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.AllowUserToResizeRows = false;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colInclude,
            this.colSpread,
            this.colNet,
            this.colSide,
            this.colQty,
            this.colExp,
            this.colStrike,
            this.colType,
            this.colBid,
            this.colAsk,
            this.colMark,
            this.colDelta,
            this.colRemove});
            this.grid.Dock = Wisej.Web.DockStyle.Fill;
            this.grid.EditMode = Wisej.Web.DataGridViewEditMode.EditOnEnter;
            this.grid.Location = new System.Drawing.Point(0, 0);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 26;
            this.grid.Size = new System.Drawing.Size(1000, 160);
            this.grid.TabIndex = 0;
            this.grid.CellClick += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellClick);
            this.grid.CellEndEdit += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellEndEdit);
            this.grid.CellValueChanged += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellValueChanged);
            //
            // colInclude (multi-order mode: include this order in the analysis)
            //
            this.colInclude.HeaderText = "On";
            this.colInclude.Name = "colInclude";
            this.colInclude.ReadOnly = true;
            this.colInclude.ToolTipText = "Include this order in the P&L and Greeks";
            this.colInclude.Visible = false;
            this.colInclude.Width = 40;
            //
            // colNet (multi-order mode: the order's net mid price)
            //
            this.colNet.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colNet.HeaderText = "Net Mid";
            this.colNet.Name = "colNet";
            this.colNet.ReadOnly = true;
            this.colNet.Visible = false;
            this.colNet.Width = 85;
            //
            // colSpread
            //
            this.colSpread.HeaderText = "Spread";
            this.colSpread.Name = "colSpread";
            this.colSpread.ReadOnly = true;
            this.colSpread.Width = 150;
            //
            // colSide (click to flip BUY / SELL)
            //
            this.colSide.HeaderText = "Side";
            this.colSide.Name = "colSide";
            this.colSide.ReadOnly = true;
            this.colSide.ToolTipText = "Click to switch between BUY and SELL";
            this.colSide.Width = 60;
            //
            // colQty (editable: a leading - sells, + buys)
            //
            this.colQty.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colQty.HeaderText = "Qty";
            this.colQty.MaxInputLength = 6;
            this.colQty.Name = "colQty";
            this.colQty.ToolTipText = "Type a quantity: -10 sells, +10 buys";
            this.colQty.Width = 60;
            //
            // colExp
            //
            this.colExp.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.colExp.HeaderText = "Exp";
            this.colExp.Name = "colExp";
            this.colExp.ToolTipText = "Pick another expiration (keeps the nearest strike)";
            this.colExp.Width = 140;
            //
            // colStrike
            //
            this.colStrike.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colStrike.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.colStrike.HeaderText = "Strike";
            this.colStrike.Name = "colStrike";
            this.colStrike.ToolTipText = "Pick another strike";
            this.colStrike.Width = 95;
            //
            // colType
            //
            this.colType.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.colType.HeaderText = "Type";
            this.colType.Items.AddRange(new object[] {
            "CALL",
            "PUT"});
            this.colType.Name = "colType";
            this.colType.ToolTipText = "Switch between CALL and PUT";
            this.colType.Width = 80;
            //
            // colBid
            //
            this.colBid.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colBid.HeaderText = "Bid";
            this.colBid.Name = "colBid";
            this.colBid.ReadOnly = true;
            this.colBid.Width = 70;
            //
            // colAsk
            //
            this.colAsk.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colAsk.HeaderText = "Ask";
            this.colAsk.Name = "colAsk";
            this.colAsk.ReadOnly = true;
            this.colAsk.Width = 70;
            //
            // colMark
            //
            this.colMark.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colMark.HeaderText = "Mark";
            this.colMark.Name = "colMark";
            this.colMark.ReadOnly = true;
            this.colMark.Width = 70;
            //
            // colDelta
            //
            this.colDelta.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colDelta.HeaderText = "Delta";
            this.colDelta.Name = "colDelta";
            this.colDelta.ReadOnly = true;
            this.colDelta.Width = 65;
            //
            // colRemove
            //
            this.colRemove.CellImageSource = "resource.wx/Wisej.Ext.FontAwesome/trash-o.svg";
            this.colRemove.HeaderText = " ";
            this.colRemove.Name = "colRemove";
            this.colRemove.ToolTipText = "Remove this leg";
            this.colRemove.Width = 44;
            //
            // panelSummary
            //
            this.panelSummary.Controls.Add(this.lblTotal);
            this.panelSummary.Controls.Add(this.lblEffect);
            this.panelSummary.Controls.Add(this.txtPrice);
            this.panelSummary.Controls.Add(this.lblLimit);
            this.panelSummary.Controls.Add(this.lblNat);
            this.panelSummary.Dock = Wisej.Web.DockStyle.Bottom;
            this.panelSummary.Location = new System.Drawing.Point(0, 160);
            this.panelSummary.Name = "panelSummary";
            this.panelSummary.Size = new System.Drawing.Size(1000, 40);
            this.panelSummary.TabIndex = 1;
            //
            // lblNat
            //
            this.lblNat.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblNat.AutoEllipsis = true;
            this.lblNat.Location = new System.Drawing.Point(6, 10);
            this.lblNat.Name = "lblNat";
            this.lblNat.Size = new System.Drawing.Size(540, 20);
            this.lblNat.TabIndex = 0;
            //
            // lblLimit
            //
            this.lblLimit.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblLimit.Location = new System.Drawing.Point(560, 10);
            this.lblLimit.Name = "lblLimit";
            this.lblLimit.Size = new System.Drawing.Size(70, 20);
            this.lblLimit.TabIndex = 1;
            this.lblLimit.Text = "Limit price";
            //
            // txtPrice
            //
            this.txtPrice.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.txtPrice.Location = new System.Drawing.Point(634, 5);
            this.txtPrice.Name = "txtPrice";
            this.txtPrice.Size = new System.Drawing.Size(90, 30);
            this.txtPrice.TabIndex = 2;
            this.txtPrice.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.txtPrice.ToolTipText = "Limit price per spread; follows the mid until you type your own";
            this.txtPrice.TextChanged += new System.EventHandler(this.txtPrice_TextChanged);
            //
            // lblEffect
            //
            this.lblEffect.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblEffect.Location = new System.Drawing.Point(730, 10);
            this.lblEffect.Name = "lblEffect";
            this.lblEffect.Size = new System.Drawing.Size(60, 20);
            this.lblEffect.TabIndex = 3;
            this.lblEffect.Cursor = Wisej.Web.Cursors.Hand;
            this.lblEffect.ToolTipText = "Click to switch between DEBIT and CREDIT (or type a negative limit for a credit)";
            this.lblEffect.Click += new System.EventHandler(this.lblEffect_Click);
            //
            // lblTotal
            //
            this.lblTotal.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.lblTotal.Location = new System.Drawing.Point(796, 10);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(198, 20);
            this.lblTotal.TabIndex = 4;
            this.lblTotal.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // QuantOrderGrid
            //
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelSummary);
            this.Name = "QuantOrderGrid";
            this.Size = new System.Drawing.Size(1000, 200);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.panelSummary.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewCheckBoxColumn colInclude;
        private Wisej.Web.DataGridViewTextBoxColumn colNet;
        private Wisej.Web.DataGridViewTextBoxColumn colSpread;
        private Wisej.Web.DataGridViewTextBoxColumn colSide;
        private Wisej.Web.DataGridViewTextBoxColumn colQty;
        private Wisej.Web.DataGridViewComboBoxColumn colExp;
        private Wisej.Web.DataGridViewComboBoxColumn colStrike;
        private Wisej.Web.DataGridViewComboBoxColumn colType;
        private Wisej.Web.DataGridViewTextBoxColumn colBid;
        private Wisej.Web.DataGridViewTextBoxColumn colAsk;
        private Wisej.Web.DataGridViewTextBoxColumn colMark;
        private Wisej.Web.DataGridViewTextBoxColumn colDelta;
        private Wisej.Web.DataGridViewImageColumn colRemove;
        private Wisej.Web.Panel panelSummary;
        private Wisej.Web.Label lblNat;
        private Wisej.Web.Label lblLimit;
        private Wisej.Web.TextBox txtPrice;
        private Wisej.Web.Label lblEffect;
        private Wisej.Web.Label lblTotal;
    }
}
