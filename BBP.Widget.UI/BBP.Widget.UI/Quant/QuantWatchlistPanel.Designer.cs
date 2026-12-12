namespace BBP.WIDGET.UI
{
    partial class QuantWatchlistPanel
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
            this.btnSettings = new Wisej.Web.Button();
            this.grid = new Wisej.Web.DataGridView();
            this.colSymbol = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colLast = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colChange = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colChangePct = new Wisej.Web.DataGridViewTextBoxColumn();
            this.colVolume = new Wisej.Web.DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();
            //
            // lblList
            //
            this.lblList.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblList.AutoEllipsis = true;
            this.lblList.Font = new System.Drawing.Font("@defaultBold", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
            this.lblList.Location = new System.Drawing.Point(4, 4);
            this.lblList.Name = "lblList";
            this.lblList.Size = new System.Drawing.Size(256, 26);
            this.lblList.TabIndex = 0;
            this.lblList.Text = "Watchlist";
            //
            // btnSettings
            //
            this.btnSettings.Anchor = ((Wisej.Web.AnchorStyles)((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Right)));
            this.btnSettings.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/cog.svg";
            this.btnSettings.Location = new System.Drawing.Point(268, 2);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Size = new System.Drawing.Size(30, 30);
            this.btnSettings.TabIndex = 1;
            this.btnSettings.ToolTipText = "Watchlist settings";
            this.btnSettings.Click += new System.EventHandler(this.btnSettings_Click);
            //
            // grid
            //
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.Anchor = ((Wisej.Web.AnchorStyles)((((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Bottom)
            | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.grid.ColumnHeadersHeight = 28;
            this.grid.Columns.AddRange(new Wisej.Web.DataGridViewColumn[] {
            this.colSymbol,
            this.colLast,
            this.colChange,
            this.colChangePct,
            this.colVolume});
            this.grid.EditMode = Wisej.Web.DataGridViewEditMode.EditOnKeystrokeOrF2;
            this.grid.Font = new System.Drawing.Font("default", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.grid.Location = new System.Drawing.Point(0, 36);
            this.grid.MultiSelect = false;
            this.grid.Name = "grid";
            this.grid.RowHeadersVisible = false;
            this.grid.RowTemplate.Height = 24;
            this.grid.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            this.grid.Size = new System.Drawing.Size(300, 720);
            this.grid.TabIndex = 2;
            this.grid.CellDoubleClick += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellDoubleClick);
            this.grid.CellEndEdit += new Wisej.Web.DataGridViewCellEventHandler(this.grid_CellEndEdit);
            this.grid.SelectionChanged += new System.EventHandler(this.grid_SelectionChanged);
            //
            // colSymbol (the only editable column: type to add, clear to remove)
            //
            this.colSymbol.CharacterCasing = Wisej.Web.CharacterCasing.Upper;
            this.colSymbol.HeaderText = "Symbol";
            this.colSymbol.MaxInputLength = 10;
            this.colSymbol.Name = "colSymbol";
            this.colSymbol.Width = 60;
            //
            // colLast
            //
            this.colLast.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colLast.HeaderText = "Last";
            this.colLast.Name = "colLast";
            this.colLast.ReadOnly = true;
            this.colLast.Width = 62;
            //
            // colChange
            //
            this.colChange.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colChange.HeaderText = "Chg";
            this.colChange.Name = "colChange";
            this.colChange.ReadOnly = true;
            this.colChange.Width = 52;
            //
            // colChangePct
            //
            this.colChangePct.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colChangePct.HeaderText = "Chg %";
            this.colChangePct.Name = "colChangePct";
            this.colChangePct.ReadOnly = true;
            this.colChangePct.Width = 58;
            //
            // colVolume
            //
            this.colVolume.DefaultCellStyle.Alignment = Wisej.Web.DataGridViewContentAlignment.MiddleRight;
            this.colVolume.HeaderText = "Vol";
            this.colVolume.Name = "colVolume";
            this.colVolume.ReadOnly = true;
            this.colVolume.Width = 52;
            //
            // QuantWatchlistPanel
            //
            this.Controls.Add(this.grid);
            this.Controls.Add(this.btnSettings);
            this.Controls.Add(this.lblList);
            this.Name = "QuantWatchlistPanel";
            this.Size = new System.Drawing.Size(300, 756);
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Label lblList;
        private Wisej.Web.Button btnSettings;
        private Wisej.Web.DataGridView grid;
        private Wisej.Web.DataGridViewTextBoxColumn colSymbol;
        private Wisej.Web.DataGridViewTextBoxColumn colLast;
        private Wisej.Web.DataGridViewTextBoxColumn colChange;
        private Wisej.Web.DataGridViewTextBoxColumn colChangePct;
        private Wisej.Web.DataGridViewTextBoxColumn colVolume;
    }
}
