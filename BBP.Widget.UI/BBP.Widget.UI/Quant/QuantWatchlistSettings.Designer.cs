namespace BBP.WIDGET.UI
{
    partial class QuantWatchlistSettings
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
            this.lblList = new Wisej.Web.Label();
            this.cboLists = new Wisej.Web.ComboBox();
            this.btnDelete = new Wisej.Web.Button();
            this.lblName = new Wisej.Web.Label();
            this.txtName = new Wisej.Web.TextBox();
            this.btnNew = new Wisej.Web.Button();
            this.btnRename = new Wisej.Web.Button();
            this.lblHint = new Wisej.Web.Label();
            this.btnClose = new Wisej.Web.Button();
            this.grpOrder = new Wisej.Web.GroupBox();
            this.grpSummary = new Wisej.Web.GroupBox();
            this.chkNetLiq = new Wisej.Web.CheckBox();
            this.chkOptionBp = new Wisej.Web.CheckBox();
            this.lblMaxCap = new Wisej.Web.Label();
            this.numMaxCap = new Wisej.Web.NumericUpDown();
            this.lblStep = new Wisej.Web.Label();
            this.numStep = new Wisej.Web.NumericUpDown();
            this.lblInterval = new Wisej.Web.Label();
            this.numInterval = new Wisej.Web.NumericUpDown();
            this.lblOrderHint = new Wisej.Web.Label();
            this.grpOrder.SuspendLayout();
            this.SuspendLayout();
            //
            // grpOrder (the user's order-level settings, saved on Close)
            //
            this.grpOrder.Controls.Add(this.lblOrderHint);
            this.grpOrder.Controls.Add(this.numInterval);
            this.grpOrder.Controls.Add(this.lblInterval);
            this.grpOrder.Controls.Add(this.numStep);
            this.grpOrder.Controls.Add(this.lblStep);
            this.grpOrder.Controls.Add(this.numMaxCap);
            this.grpOrder.Controls.Add(this.lblMaxCap);
            this.grpOrder.Location = new System.Drawing.Point(12, 186);
            this.grpOrder.Name = "grpOrder";
            this.grpOrder.Size = new System.Drawing.Size(416, 200);
            this.grpOrder.TabIndex = 9;
            this.grpOrder.Text = "Order settings";
            //
            // lblMaxCap
            //
            this.lblMaxCap.Location = new System.Drawing.Point(12, 34);
            this.lblMaxCap.Name = "lblMaxCap";
            this.lblMaxCap.Size = new System.Drawing.Size(270, 20);
            this.lblMaxCap.TabIndex = 0;
            this.lblMaxCap.Text = "Auto-work max price move (%)";
            //
            // numMaxCap
            //
            this.numMaxCap.DecimalPlaces = 1;
            this.numMaxCap.Location = new System.Drawing.Point(296, 28);
            this.numMaxCap.Maximum = new decimal(new int[] { 500, 0, 0, 0 });
            this.numMaxCap.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numMaxCap.Name = "numMaxCap";
            this.numMaxCap.Size = new System.Drawing.Size(100, 30);
            this.numMaxCap.TabIndex = 1;
            this.numMaxCap.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.numMaxCap.Value = new decimal(new int[] { 25, 0, 0, 0 });
            //
            // lblStep
            //
            this.lblStep.Location = new System.Drawing.Point(12, 74);
            this.lblStep.Name = "lblStep";
            this.lblStep.Size = new System.Drawing.Size(270, 20);
            this.lblStep.TabIndex = 2;
            this.lblStep.Text = "Price step: Give / Take and auto-work (%)";
            //
            // numStep
            //
            this.numStep.DecimalPlaces = 1;
            this.numStep.Increment = new decimal(new int[] { 5, 0, 0, 65536 });
            this.numStep.Location = new System.Drawing.Point(296, 68);
            this.numStep.Maximum = new decimal(new int[] { 10, 0, 0, 0 });
            this.numStep.Minimum = new decimal(new int[] { 1, 0, 0, 65536 });
            this.numStep.Name = "numStep";
            this.numStep.Size = new System.Drawing.Size(100, 30);
            this.numStep.TabIndex = 3;
            this.numStep.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.numStep.Value = new decimal(new int[] { 1, 0, 0, 0 });
            //
            // lblInterval
            //
            this.lblInterval.Location = new System.Drawing.Point(12, 114);
            this.lblInterval.Name = "lblInterval";
            this.lblInterval.Size = new System.Drawing.Size(270, 20);
            this.lblInterval.TabIndex = 4;
            this.lblInterval.Text = "Auto-work pause between steps (sec)";
            //
            // numInterval
            //
            this.numInterval.Increment = new decimal(new int[] { 5, 0, 0, 0 });
            this.numInterval.Location = new System.Drawing.Point(296, 108);
            this.numInterval.Maximum = new decimal(new int[] { 3600, 0, 0, 0 });
            this.numInterval.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
            this.numInterval.Name = "numInterval";
            this.numInterval.Size = new System.Drawing.Size(100, 30);
            this.numInterval.TabIndex = 5;
            this.numInterval.TextAlign = Wisej.Web.HorizontalAlignment.Right;
            this.numInterval.Value = new decimal(new int[] { 10, 0, 0, 0 });
            //
            // lblOrderHint
            //
            this.lblOrderHint.ForeColor = System.Drawing.Color.Gray;
            this.lblOrderHint.Location = new System.Drawing.Point(12, 148);
            this.lblOrderHint.Name = "lblOrderHint";
            this.lblOrderHint.Size = new System.Drawing.Size(392, 40);
            this.lblOrderHint.TabIndex = 6;
            this.lblOrderHint.Text = "Give moves toward the market: up on a buy (debit), down on a sell (credit). Auto-work never moves more than the max from the order's price when it starts.";
            //
            // lblList
            //
            this.lblList.Location = new System.Drawing.Point(12, 12);
            this.lblList.Name = "lblList";
            this.lblList.Size = new System.Drawing.Size(200, 20);
            this.lblList.TabIndex = 0;
            this.lblList.Text = "Show watchlist";
            //
            // cboLists
            //
            this.cboLists.DropDownStyle = Wisej.Web.ComboBoxStyle.DropDownList;
            this.cboLists.Location = new System.Drawing.Point(12, 34);
            this.cboLists.Name = "cboLists";
            this.cboLists.Size = new System.Drawing.Size(308, 30);
            this.cboLists.TabIndex = 1;
            this.cboLists.SelectedIndexChanged += new System.EventHandler(this.cboLists_SelectedIndexChanged);
            //
            // btnDelete
            //
            this.btnDelete.Location = new System.Drawing.Point(328, 34);
            this.btnDelete.Name = "btnDelete";
            this.btnDelete.Size = new System.Drawing.Size(100, 30);
            this.btnDelete.TabIndex = 2;
            this.btnDelete.Text = "Delete List";
            this.btnDelete.Click += new System.EventHandler(this.btnDelete_Click);
            //
            // lblName
            //
            this.lblName.Location = new System.Drawing.Point(12, 76);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(200, 20);
            this.lblName.TabIndex = 3;
            this.lblName.Text = "List name";
            //
            // txtName
            //
            this.txtName.Location = new System.Drawing.Point(12, 98);
            this.txtName.MaxLength = 60;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(200, 30);
            this.txtName.TabIndex = 4;
            this.txtName.Watermark = "List name";
            //
            // btnNew
            //
            this.btnNew.Location = new System.Drawing.Point(220, 98);
            this.btnNew.Name = "btnNew";
            this.btnNew.Size = new System.Drawing.Size(100, 30);
            this.btnNew.TabIndex = 5;
            this.btnNew.Text = "New List";
            this.btnNew.Click += new System.EventHandler(this.btnNew_Click);
            //
            // btnRename
            //
            this.btnRename.Location = new System.Drawing.Point(328, 98);
            this.btnRename.Name = "btnRename";
            this.btnRename.Size = new System.Drawing.Size(100, 30);
            this.btnRename.TabIndex = 6;
            this.btnRename.Text = "Rename";
            this.btnRename.Click += new System.EventHandler(this.btnRename_Click);
            //
            // lblHint
            //
            this.lblHint.ForeColor = System.Drawing.Color.Gray;
            this.lblHint.Location = new System.Drawing.Point(12, 140);
            this.lblHint.Name = "lblHint";
            this.lblHint.Size = new System.Drawing.Size(416, 40);
            this.lblHint.TabIndex = 7;
            this.lblHint.Text = "Symbols: type one in the empty row at the bottom of the list to add it; clear a symbol to remove it.";
            //
            // grpSummary (Summary tab: which account balances to show; off unless turned on, saved on Close)
            //
            this.grpSummary.Controls.Add(this.chkOptionBp);
            this.grpSummary.Controls.Add(this.chkNetLiq);
            this.grpSummary.Location = new System.Drawing.Point(12, 394);
            this.grpSummary.Name = "grpSummary";
            this.grpSummary.Size = new System.Drawing.Size(416, 96);
            this.grpSummary.TabIndex = 10;
            this.grpSummary.Text = "Summary tab (account balances)";
            //
            // chkNetLiq
            //
            this.chkNetLiq.Location = new System.Drawing.Point(12, 22);
            this.chkNetLiq.Name = "chkNetLiq";
            this.chkNetLiq.Size = new System.Drawing.Size(390, 26);
            this.chkNetLiq.TabIndex = 0;
            this.chkNetLiq.Text = "Show Net Liquidation Value";
            this.chkNetLiq.ToolTipText = "Show each account's net liquidation value on the Summary tab. Off: it isn't even sent to this page.";
            //
            // chkOptionBp
            //
            this.chkOptionBp.Location = new System.Drawing.Point(12, 52);
            this.chkOptionBp.Name = "chkOptionBp";
            this.chkOptionBp.Size = new System.Drawing.Size(390, 26);
            this.chkOptionBp.TabIndex = 1;
            this.chkOptionBp.Text = "Show Option Buying Power";
            this.chkOptionBp.ToolTipText = "Show each account's option (derivative) buying power on the Summary tab. Off: it isn't even sent to this page.";
            //
            // btnClose
            //
            this.btnClose.Location = new System.Drawing.Point(328, 500);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(100, 30);
            this.btnClose.TabIndex = 8;
            this.btnClose.Text = "Close";
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            //
            // QuantWatchlistSettings
            //
            this.CancelButton = this.btnClose;
            this.ClientSize = new System.Drawing.Size(440, 542);
            this.Controls.Add(this.grpSummary);
            this.Controls.Add(this.grpOrder);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.lblHint);
            this.Controls.Add(this.btnRename);
            this.Controls.Add(this.btnNew);
            this.Controls.Add(this.txtName);
            this.Controls.Add(this.lblName);
            this.Controls.Add(this.btnDelete);
            this.Controls.Add(this.cboLists);
            this.Controls.Add(this.lblList);
            this.FormBorderStyle = Wisej.Web.FormBorderStyle.Fixed;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "QuantWatchlistSettings";
            this.StartPosition = Wisej.Web.FormStartPosition.CenterParent;
            this.Text = "Quant Settings";
            this.Load += new System.EventHandler(this.QuantWatchlistSettings_Load);
            this.FormClosing += new Wisej.Web.FormClosingEventHandler(this.QuantWatchlistSettings_FormClosing);
            this.grpOrder.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Label lblList;
        private Wisej.Web.ComboBox cboLists;
        private Wisej.Web.Button btnDelete;
        private Wisej.Web.Label lblName;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.Button btnNew;
        private Wisej.Web.Button btnRename;
        private Wisej.Web.Label lblHint;
        private Wisej.Web.Button btnClose;
        private Wisej.Web.GroupBox grpOrder;
        private Wisej.Web.Label lblMaxCap;
        private Wisej.Web.NumericUpDown numMaxCap;
        private Wisej.Web.Label lblStep;
        private Wisej.Web.NumericUpDown numStep;
        private Wisej.Web.Label lblInterval;
        private Wisej.Web.NumericUpDown numInterval;
        private Wisej.Web.Label lblOrderHint;
        private Wisej.Web.GroupBox grpSummary;
        private Wisej.Web.CheckBox chkNetLiq;
        private Wisej.Web.CheckBox chkOptionBp;
    }
}
