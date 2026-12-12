namespace BBP.WIDGET.UI
{
    partial class NewOrder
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
            this.panelOrder = new Wisej.Web.Panel();
            this.btnAddLeg = new Wisej.Web.Button();
            this.txtSymbol = new Wisej.Web.TextBox();
            this.button1 = new Wisej.Web.Button();
            this.button2 = new Wisej.Web.Button();
            this.txtULPrice = new Wisej.Web.TextBox();
            this.SuspendLayout();
            // 
            // panelOrder
            // 
            this.panelOrder.Location = new System.Drawing.Point(22, 94);
            this.panelOrder.Name = "panelOrder";
            this.panelOrder.ShowHeader = true;
            this.panelOrder.Size = new System.Drawing.Size(1560, 478);
            this.panelOrder.TabIndex = 0;
            this.panelOrder.Text = "New Order";
            // 
            // btnAddLeg
            // 
            this.btnAddLeg.Location = new System.Drawing.Point(1389, 594);
            this.btnAddLeg.Name = "btnAddLeg";
            this.btnAddLeg.Size = new System.Drawing.Size(162, 37);
            this.btnAddLeg.TabIndex = 1;
            this.btnAddLeg.Text = "Add Leg";
            this.btnAddLeg.Click += new System.EventHandler(this.btnAddLeg_Click);
            // 
            // txtSymbol
            // 
            this.txtSymbol.Label.Position = Wisej.Web.LabelPosition.Left;
            this.txtSymbol.LabelText = "Symbol";
            this.txtSymbol.Location = new System.Drawing.Point(22, 40);
            this.txtSymbol.Name = "txtSymbol";
            this.txtSymbol.Size = new System.Drawing.Size(344, 30);
            this.txtSymbol.TabIndex = 2;
            this.txtSymbol.TextChanged += new System.EventHandler(this.textBox1_TextChanged);
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(1389, 672);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(100, 37);
            this.button1.TabIndex = 3;
            this.button1.Text = "Save";
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // button2
            // 
            this.button2.Location = new System.Drawing.Point(1385, 745);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(156, 51);
            this.button2.TabIndex = 4;
            this.button2.Text = "Refresh price";
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // txtULPrice
            // 
            this.txtULPrice.Label.Position = Wisej.Web.LabelPosition.Left;
            this.txtULPrice.LabelText = "UL Price:";
            this.txtULPrice.Location = new System.Drawing.Point(676, 40);
            this.txtULPrice.Name = "txtULPrice";
            this.txtULPrice.Size = new System.Drawing.Size(131, 30);
            this.txtULPrice.TabIndex = 5;
            // 
            // NewOrder
            // 
            this.ClientSize = new System.Drawing.Size(1711, 1002);
            this.Controls.Add(this.txtULPrice);
            this.Controls.Add(this.button2);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.txtSymbol);
            this.Controls.Add(this.btnAddLeg);
            this.Controls.Add(this.panelOrder);
            this.Name = "NewOrder";
            this.Text = "NewOrder";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Wisej.Web.Panel panelOrder;
        private Wisej.Web.Button btnAddLeg;
        private Wisej.Web.TextBox txtSymbol;
        private Wisej.Web.Button button1;
        private Wisej.Web.Button button2;
        private Wisej.Web.TextBox txtULPrice;
    }
}
