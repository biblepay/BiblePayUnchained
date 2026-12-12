namespace BBP.WIDGET.UI
{
    partial class ProposalAdd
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
            this.btnAdd = new Wisej.Web.Button();
            this.groupBox1 = new Wisej.Web.GroupBox();
            this.txtURL = new Wisej.Web.TextBox();
            this.txtAddress = new Wisej.Web.TextBox();
            this.txtAmount = new Wisej.Web.TextBox();
            this.txtName = new Wisej.Web.TextBox();
            this.cmbCategory = new Wisej.Web.ComboBox();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnAdd
            // 
            this.btnAdd.Location = new System.Drawing.Point(26, 519);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(188, 59);
            this.btnAdd.TabIndex = 4;
            this.btnAdd.Text = "Add Proposal";
            this.btnAdd.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.cmbCategory);
            this.groupBox1.Controls.Add(this.txtURL);
            this.groupBox1.Controls.Add(this.txtAddress);
            this.groupBox1.Controls.Add(this.txtAmount);
            this.groupBox1.Controls.Add(this.txtName);
            this.groupBox1.Controls.Add(this.btnAdd);
            this.groupBox1.Location = new System.Drawing.Point(27, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(1163, 605);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "Add Proposal";
            // 
            // txtURL
            // 
            this.txtURL.LabelText = "URL:";
            this.txtURL.Location = new System.Drawing.Point(26, 208);
            this.txtURL.Multiline = true;
            this.txtURL.Name = "txtURL";
            this.txtURL.Size = new System.Drawing.Size(450, 60);
            this.txtURL.TabIndex = 6;
            // 
            // txtAddress
            // 
            this.txtAddress.LabelText = "Receive Address:";
            this.txtAddress.Location = new System.Drawing.Point(26, 123);
            this.txtAddress.Multiline = true;
            this.txtAddress.Name = "txtAddress";
            this.txtAddress.Size = new System.Drawing.Size(450, 60);
            this.txtAddress.TabIndex = 5;
            // 
            // txtAmount
            // 
            this.txtAmount.LabelText = "Amount:";
            this.txtAmount.Location = new System.Drawing.Point(26, 299);
            this.txtAmount.Multiline = true;
            this.txtAmount.Name = "txtAmount";
            this.txtAmount.Size = new System.Drawing.Size(450, 54);
            this.txtAmount.TabIndex = 3;
            // 
            // txtName
            // 
            this.txtName.LabelText = "Name:";
            this.txtName.Location = new System.Drawing.Point(26, 37);
            this.txtName.Multiline = true;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(450, 60);
            this.txtName.TabIndex = 1;
            // 
            // cmbCategory
            // 
            this.cmbCategory.LabelText = "Category:";
            this.cmbCategory.Location = new System.Drawing.Point(26, 409);
            this.cmbCategory.Name = "cmbCategory";
            this.cmbCategory.Size = new System.Drawing.Size(444, 58);
            this.cmbCategory.TabIndex = 17;
            // 
            // ProposalAdd
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(11F, 23F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1227, 644);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "ProposalAdd";
            this.Text = "Add Proposal";
            this.Load += new System.EventHandler(this.MintWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.Button btnAdd;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.TextBox txtAmount;
        private Wisej.Web.TextBox txtURL;
        private Wisej.Web.TextBox txtAddress;
        private Wisej.Web.ComboBox cmbCategory;
    }
}
