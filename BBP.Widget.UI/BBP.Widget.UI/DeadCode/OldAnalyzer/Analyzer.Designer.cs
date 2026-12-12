namespace BBP.WIDGET.UI
{
    partial class Analyzer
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

        #region Wisej Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            Wisej.Resources.ComponentResourceManager resources = new Wisej.Resources.ComponentResourceManager(typeof(Analyzer));
            this.tabControl1 = new Wisej.Web.TabControl();
            this.tabPage1 = new Wisej.Web.TabPage();
            this.grpSimulation = new Wisej.Web.GroupBox();
            this.txtULPrice = new Wisej.Web.TextBox();
            this.trackBar1 = new Wisej.Web.TrackBar();
            this.btnGo = new Wisej.Web.Button();
            this.txtSymbol = new Wisej.Web.TextBox();
            this.chkSimulations = new Wisej.Web.CheckBox();
            this.chkShowPositions = new Wisej.Web.CheckBox();
            this.button1 = new Wisej.Web.Button();
            this.chartJS1 = new Wisej.Web.Ext.ChartJS.ChartJS();
            this.panelOrders = new Wisej.Web.Panel();
            this.button2 = new Wisej.Web.Button();
            this.tabPage2 = new Wisej.Web.TabPage();
            this.btnNewTrade = new Wisej.Web.Button();
            this.tabPage3 = new Wisej.Web.TabPage();
            this.dgvPositions = new Wisej.Web.DataGridView();
            this.tabPage4 = new Wisej.Web.TabPage();
            this.dgvSumm = new Wisej.Web.DataGridView();
            this.tabControl1.SuspendLayout();
            this.tabPage1.SuspendLayout();
            this.grpSimulation.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar1)).BeginInit();
            this.panelOrders.SuspendLayout();
            this.tabPage2.SuspendLayout();
            this.tabPage3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPositions)).BeginInit();
            this.tabPage4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSumm)).BeginInit();
            this.SuspendLayout();
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPage1);
            this.tabControl1.Controls.Add(this.tabPage2);
            this.tabControl1.Controls.Add(this.tabPage3);
            this.tabControl1.Controls.Add(this.tabPage4);
            this.tabControl1.Location = new System.Drawing.Point(3, 3);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.PageInsets = new Wisej.Web.Padding(1, 40, 1, 1);
            this.tabControl1.Size = new System.Drawing.Size(2176, 1083);
            this.tabControl1.TabIndex = 9;
            this.tabControl1.SelectedIndexChanged += new System.EventHandler(this.tabControl1_SelectedIndexChanged);
            // 
            // tabPage1
            // 
            this.tabPage1.AutoScroll = true;
            this.tabPage1.BackColor = System.Drawing.Color.FromArgb(0, 0, 0);
            this.tabPage1.Controls.Add(this.grpSimulation);
            this.tabPage1.Controls.Add(this.panelOrders);
            this.tabPage1.Location = new System.Drawing.Point(0, 0);
            this.tabPage1.Name = "tabPage1";
            this.tabPage1.Size = new System.Drawing.Size(2174, 1042);
            this.tabPage1.Text = "Analyzer";
            // 
            // grpSimulation
            // 
            this.grpSimulation.Controls.Add(this.txtULPrice);
            this.grpSimulation.Controls.Add(this.trackBar1);
            this.grpSimulation.Controls.Add(this.btnGo);
            this.grpSimulation.Controls.Add(this.txtSymbol);
            this.grpSimulation.Controls.Add(this.chkSimulations);
            this.grpSimulation.Controls.Add(this.chkShowPositions);
            this.grpSimulation.Controls.Add(this.button1);
            this.grpSimulation.Controls.Add(this.chartJS1);
            this.grpSimulation.Location = new System.Drawing.Point(3, 3);
            this.grpSimulation.Name = "grpSimulation";
            this.grpSimulation.Size = new System.Drawing.Size(1678, 462);
            this.grpSimulation.TabIndex = 9;
            this.grpSimulation.Text = "P&L Simulation";
            // 
            // txtULPrice
            // 
            this.txtULPrice.Location = new System.Drawing.Point(1029, 18);
            this.txtULPrice.Name = "txtULPrice";
            this.txtULPrice.Size = new System.Drawing.Size(98, 30);
            this.txtULPrice.TabIndex = 7;
            this.txtULPrice.Watermark = "UL Price";
            // 
            // trackBar1
            // 
            this.trackBar1.Location = new System.Drawing.Point(607, 22);
            this.trackBar1.Minimum = 1;
            this.trackBar1.Name = "trackBar1";
            this.trackBar1.Size = new System.Drawing.Size(128, 34);
            this.trackBar1.TabIndex = 6;
            this.trackBar1.Text = "1";
            this.trackBar1.Value = 1;
            this.trackBar1.ValueChanged += new System.EventHandler(this.trackBar1_ValueChanged);
            // 
            // btnGo
            // 
            this.btnGo.Location = new System.Drawing.Point(151, 27);
            this.btnGo.Name = "btnGo";
            this.btnGo.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("btnGo.ResponsiveProfiles"))));
            this.btnGo.Size = new System.Drawing.Size(33, 27);
            this.btnGo.TabIndex = 5;
            this.btnGo.Text = "Go";
            this.btnGo.Click += new System.EventHandler(this.btnGo_Click);
            // 
            // txtSymbol
            // 
            this.txtSymbol.Location = new System.Drawing.Point(6, 21);
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(139, 30);
            this.txtSymbol.TabIndex = 4;
            this.txtSymbol.Watermark = "Symbol";
            // 
            // chkSimulations
            // 
            this.chkSimulations.Location = new System.Drawing.Point(375, 14);
            this.chkSimulations.Name = "chkSimulations";
            this.chkSimulations.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("chkSimulations.ResponsiveProfiles"))));
            this.chkSimulations.Size = new System.Drawing.Size(98, 20);
            this.chkSimulations.TabIndex = 3;
            this.chkSimulations.Text = "Simulations";
            // 
            // chkShowPositions
            // 
            this.chkShowPositions.Location = new System.Drawing.Point(262, 14);
            this.chkShowPositions.Name = "chkShowPositions";
            this.chkShowPositions.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("chkShowPositions.ResponsiveProfiles"))));
            this.chkShowPositions.Size = new System.Drawing.Size(83, 20);
            this.chkShowPositions.TabIndex = 2;
            this.chkShowPositions.Text = "Positions";
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(1401, 25);
            this.button1.Name = "button1";
            this.button1.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("button1.ResponsiveProfiles"))));
            this.button1.Size = new System.Drawing.Size(59, 22);
            this.button1.TabIndex = 1;
            this.button1.Text = "Save all Spreads";
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // chartJS1
            // 
            this.chartJS1.Location = new System.Drawing.Point(6, 57);
            this.chartJS1.Name = "chartJS1";
            this.chartJS1.Options.DataLabel.Font = new System.Drawing.Font("@default", 13F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.chartJS1.Options.Legend.Labels.Font = new System.Drawing.Font("@default", 13F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.chartJS1.Options.Title.Font = new System.Drawing.Font("@default", 13F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.chartJS1.Options.Title.FontColor = System.Drawing.Color.FromName("@controlText");
            this.chartJS1.Size = new System.Drawing.Size(1566, 400);
            this.chartJS1.TabIndex = 0;
            this.chartJS1.Text = "chartJS1";
            // 
            // panelOrders
            // 
            this.panelOrders.AutoScroll = true;
            this.panelOrders.Controls.Add(this.button2);
            this.panelOrders.Location = new System.Drawing.Point(3, 471);
            this.panelOrders.Name = "panelOrders";
            this.panelOrders.ShowHeader = true;
            this.panelOrders.Size = new System.Drawing.Size(1575, 465);
            this.panelOrders.TabIndex = 2;
            this.panelOrders.Text = "Orders";
            this.panelOrders.PanelCollapsed += new System.EventHandler(this.panel1_PanelCollapsed);
            // 
            // button2
            // 
            this.button2.Font = new System.Drawing.Font("Microsoft Sans Serif", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.button2.Location = new System.Drawing.Point(1476, 3);
            this.button2.Name = "button2";
            this.button2.ResponsiveProfiles.Add(((Wisej.Base.ResponsiveProfile)(resources.GetObject("button2.ResponsiveProfiles"))));
            this.button2.Size = new System.Drawing.Size(96, 38);
            this.button2.TabIndex = 1;
            this.button2.Text = "Add Trade";
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // tabPage2
            // 
            this.tabPage2.Controls.Add(this.btnNewTrade);
            this.tabPage2.Location = new System.Drawing.Point(0, 0);
            this.tabPage2.Name = "tabPage2";
            this.tabPage2.Size = new System.Drawing.Size(2174, 1042);
            this.tabPage2.Text = "Orders";
            // 
            // btnNewTrade
            // 
            this.btnNewTrade.Location = new System.Drawing.Point(91, 490);
            this.btnNewTrade.Name = "btnNewTrade";
            this.btnNewTrade.Size = new System.Drawing.Size(112, 34);
            this.btnNewTrade.TabIndex = 9;
            this.btnNewTrade.Text = "New Trade";
            this.btnNewTrade.Click += new System.EventHandler(this.btnNewTrade_Click);
            // 
            // tabPage3
            // 
            this.tabPage3.Controls.Add(this.dgvPositions);
            this.tabPage3.Location = new System.Drawing.Point(0, 0);
            this.tabPage3.Name = "tabPage3";
            this.tabPage3.Size = new System.Drawing.Size(2174, 1042);
            this.tabPage3.Text = "Position Details";
            this.tabPage3.PanelCollapsed += new System.EventHandler(this.tabPage3_PanelCollapsed);
            // 
            // dgvPositions
            // 
            this.dgvPositions.Location = new System.Drawing.Point(38, 28);
            this.dgvPositions.Name = "dgvPositions";
            this.dgvPositions.Size = new System.Drawing.Size(1400, 507);
            this.dgvPositions.TabIndex = 0;
            // 
            // tabPage4
            // 
            this.tabPage4.Controls.Add(this.dgvSumm);
            this.tabPage4.Location = new System.Drawing.Point(0, 0);
            this.tabPage4.Name = "tabPage4";
            this.tabPage4.Size = new System.Drawing.Size(2174, 1042);
            this.tabPage4.Text = "Position Summary";
            // 
            // dgvSumm
            // 
            this.dgvSumm.Location = new System.Drawing.Point(40, 26);
            this.dgvSumm.Name = "dgvSumm";
            this.dgvSumm.Size = new System.Drawing.Size(1400, 507);
            this.dgvSumm.TabIndex = 1;
            // 
            // Analyzer
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.Controls.Add(this.tabControl1);
            this.Name = "Analyzer";
            this.Size = new System.Drawing.Size(1877, 1033);
            this.Text = "BBP Wallet";
            this.tabControl1.ResumeLayout(false);
            this.tabPage1.ResumeLayout(false);
            this.grpSimulation.ResumeLayout(false);
            this.grpSimulation.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.trackBar1)).EndInit();
            this.panelOrders.ResumeLayout(false);
            this.tabPage2.ResumeLayout(false);
            this.tabPage3.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPositions)).EndInit();
            this.tabPage4.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSumm)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.TabControl tabControl1;
        private Wisej.Web.TabPage tabPage1;
        private Wisej.Web.TabPage tabPage2;
        private Wisej.Web.GroupBox grpSimulation;
        private Wisej.Web.Ext.ChartJS.ChartJS chartJS1;
        private Wisej.Web.Button button1;
        private Wisej.Web.Button button2;
        private Wisej.Web.Panel panelOrders;
        private Wisej.Web.CheckBox chkShowPositions;
        private Wisej.Web.TextBox txtSymbol;
        private Wisej.Web.CheckBox chkSimulations;
        private Wisej.Web.Button btnGo;
        private Wisej.Web.TrackBar trackBar1;
        private Wisej.Web.TextBox txtULPrice;
        private Wisej.Web.TabPage tabPage3;
        private Wisej.Web.DataGridView dgvPositions;
        private Wisej.Web.TabPage tabPage4;
        private Wisej.Web.DataGridView dgvSumm;
        private Wisej.Web.Button btnNewTrade;
    }
}
