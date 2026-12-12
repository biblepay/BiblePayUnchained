namespace BBP.WIDGET.UI
{
    partial class QuantChartPanel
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
            this.timerRefresh = new Wisej.Web.Timer(this.components);
            this.flowRanges = new Wisej.Web.FlowLayoutPanel();
            this.lblStatus = new Wisej.Web.Label();
            this.chart = new Wisej.Web.Widget();
            this.SuspendLayout();
            //
            // timerRefresh (reloads the chart history once a minute)
            //
            this.timerRefresh.Enabled = true;
            this.timerRefresh.Interval = 60000;
            this.timerRefresh.Tick += new System.EventHandler(this.timerRefresh_Tick);
            //
            // flowRanges
            //
            this.flowRanges.Location = new System.Drawing.Point(0, 0);
            this.flowRanges.Name = "flowRanges";
            this.flowRanges.Size = new System.Drawing.Size(380, 32);
            this.flowRanges.TabIndex = 0;
            //
            // lblStatus
            //
            this.lblStatus.Anchor = ((Wisej.Web.AnchorStyles)(((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.lblStatus.AutoEllipsis = true;
            this.lblStatus.ForeColor = System.Drawing.Color.Gray;
            this.lblStatus.Location = new System.Drawing.Point(390, 6);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(210, 20);
            this.lblStatus.TabIndex = 1;
            //
            // chart
            //
            this.chart.Anchor = ((Wisej.Web.AnchorStyles)((((Wisej.Web.AnchorStyles.Top | Wisej.Web.AnchorStyles.Bottom)
            | Wisej.Web.AnchorStyles.Left)
            | Wisej.Web.AnchorStyles.Right)));
            this.chart.Location = new System.Drawing.Point(0, 38);
            this.chart.Name = "chart";
            this.chart.Size = new System.Drawing.Size(600, 412);
            this.chart.TabIndex = 2;
            //
            // QuantChartPanel
            //
            this.Controls.Add(this.chart);
            this.Controls.Add(this.lblStatus);
            this.Controls.Add(this.flowRanges);
            this.Name = "QuantChartPanel";
            this.Size = new System.Drawing.Size(600, 450);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Timer timerRefresh;
        private Wisej.Web.FlowLayoutPanel flowRanges;
        private Wisej.Web.Label lblStatus;
        private Wisej.Web.Widget chart;
    }
}
