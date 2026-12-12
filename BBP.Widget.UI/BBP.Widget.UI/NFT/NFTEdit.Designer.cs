namespace BBP.WIDGET.UI
{
    partial class NFTEdit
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
            this.btnSend = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.chkDeleted = new Wisej.Web.CheckBox();
            this.chkMarketable = new Wisej.Web.CheckBox();
            this.txtDescription = new Wisej.Web.TextBox();
            this.label2 = new Wisej.Web.Label();
            this.txtBuyItNowAmount = new Wisej.Web.TextBox();
            this.txtName = new Wisej.Web.TextBox();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnSend
            // 
            this.btnSend.Location = new System.Drawing.Point(41, 404);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(188, 59);
            this.btnSend.TabIndex = 6;
            this.btnSend.Text = "Edit NFT";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.chkDeleted);
            this.groupBox1.Controls.Add(this.chkMarketable);
            this.groupBox1.Controls.Add(this.txtDescription);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.txtBuyItNowAmount);
            this.groupBox1.Controls.Add(this.txtName);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Location = new System.Drawing.Point(27, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(1163, 491);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "Edit";
            // 
            // chkDeleted
            // 
            this.chkDeleted.Location = new System.Drawing.Point(45, 352);
            this.chkDeleted.Name = "chkDeleted";
            this.chkDeleted.Size = new System.Drawing.Size(83, 20);
            this.chkDeleted.TabIndex = 16;
            this.chkDeleted.Text = "Deleted?";
            // 
            // chkMarketable
            // 
            this.chkMarketable.Location = new System.Drawing.Point(45, 316);
            this.chkMarketable.Name = "chkMarketable";
            this.chkMarketable.Size = new System.Drawing.Size(102, 20);
            this.chkMarketable.TabIndex = 15;
            this.chkMarketable.Text = "Marketable?";
            // 
            // txtDescription
            // 
            this.txtDescription.AcceptsReturn = true;
            this.txtDescription.AcceptsTab = true;
            this.txtDescription.AutoSize = false;
            this.txtDescription.Location = new System.Drawing.Point(41, 142);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.ReadOnly = true;
            this.txtDescription.Size = new System.Drawing.Size(450, 85);
            this.txtDescription.TabIndex = 14;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(41, 121);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(73, 15);
            this.label2.TabIndex = 13;
            this.label2.Text = "Description:";
            // 
            // txtBuyItNowAmount
            // 
            this.txtBuyItNowAmount.LabelText = "Buy It Now Amount:";
            this.txtBuyItNowAmount.Location = new System.Drawing.Point(41, 233);
            this.txtBuyItNowAmount.Multiline = true;
            this.txtBuyItNowAmount.Name = "txtBuyItNowAmount";
            this.txtBuyItNowAmount.Size = new System.Drawing.Size(450, 54);
            this.txtBuyItNowAmount.TabIndex = 11;
            // 
            // txtName
            // 
            this.txtName.LabelText = "Name:";
            this.txtName.Location = new System.Drawing.Point(41, 55);
            this.txtName.Multiline = true;
            this.txtName.Name = "txtName";
            this.txtName.ReadOnly = true;
            this.txtName.Size = new System.Drawing.Size(450, 60);
            this.txtName.TabIndex = 9;
            // 
            // NFTEdit
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1227, 644);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "NFTEdit";
            this.Text = "Edit NFT";
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.Button btnSend;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.TextBox txtBuyItNowAmount;
        private Wisej.Web.TextBox txtDescription;
        private Wisej.Web.Label label2;
        private Wisej.Web.CheckBox chkMarketable;
        private Wisej.Web.CheckBox chkDeleted;
    }
}
