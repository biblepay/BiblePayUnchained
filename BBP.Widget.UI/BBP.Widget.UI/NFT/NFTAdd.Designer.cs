namespace BBP.WIDGET.UI
{
    partial class NFTAdd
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
            this.cmbCategory = new Wisej.Web.ComboBox();
            this.txtDescription = new Wisej.Web.TextBox();
            this.label2 = new Wisej.Web.Label();
            this.txtBuyItNowAmount = new Wisej.Web.TextBox();
            this.txtName = new Wisej.Web.TextBox();
            this.label1 = new Wisej.Web.Label();
            this.pictureBox1 = new Wisej.Web.PictureBox();
            this.upload1 = new Wisej.Web.Upload();
            this.groupBox1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // btnSend
            // 
            this.btnSend.Location = new System.Drawing.Point(41, 426);
            this.btnSend.Name = "btnSend";
            this.btnSend.Size = new System.Drawing.Size(188, 59);
            this.btnSend.TabIndex = 4;
            this.btnSend.Text = "Create NFT";
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.cmbCategory);
            this.groupBox1.Controls.Add(this.txtDescription);
            this.groupBox1.Controls.Add(this.label2);
            this.groupBox1.Controls.Add(this.txtBuyItNowAmount);
            this.groupBox1.Controls.Add(this.txtName);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Controls.Add(this.pictureBox1);
            this.groupBox1.Controls.Add(this.upload1);
            this.groupBox1.Controls.Add(this.btnSend);
            this.groupBox1.Location = new System.Drawing.Point(27, 36);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(1163, 491);
            this.groupBox1.TabIndex = 8;
            this.groupBox1.Text = "NFT Add";
            // 
            // cmbCategory
            // 
            this.cmbCategory.LabelText = "Category:";
            this.cmbCategory.Location = new System.Drawing.Point(41, 353);
            this.cmbCategory.Name = "cmbCategory";
            this.cmbCategory.Size = new System.Drawing.Size(444, 50);
            this.cmbCategory.TabIndex = 16;
            // 
            // txtDescription
            // 
            this.txtDescription.AcceptsReturn = true;
            this.txtDescription.AcceptsTab = true;
            this.txtDescription.AutoSize = false;
            this.txtDescription.Location = new System.Drawing.Point(534, 136);
            this.txtDescription.Multiline = true;
            this.txtDescription.Name = "txtDescription";
            this.txtDescription.Size = new System.Drawing.Size(450, 85);
            this.txtDescription.TabIndex = 2;
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(534, 106);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(73, 15);
            this.label2.TabIndex = 13;
            this.label2.Text = "Description:";
            // 
            // txtBuyItNowAmount
            // 
            this.txtBuyItNowAmount.LabelText = "Buy It Now Amount:";
            this.txtBuyItNowAmount.Location = new System.Drawing.Point(534, 252);
            this.txtBuyItNowAmount.Multiline = true;
            this.txtBuyItNowAmount.Name = "txtBuyItNowAmount";
            this.txtBuyItNowAmount.Size = new System.Drawing.Size(450, 54);
            this.txtBuyItNowAmount.TabIndex = 3;
            // 
            // txtName
            // 
            this.txtName.LabelText = "Name:";
            this.txtName.Location = new System.Drawing.Point(534, 30);
            this.txtName.Multiline = true;
            this.txtName.Name = "txtName";
            this.txtName.Size = new System.Drawing.Size(450, 60);
            this.txtName.TabIndex = 1;
            this.txtName.TextChanged += new System.EventHandler(this.textBox1_TextChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(41, 30);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(80, 15);
            this.label1.TabIndex = 8;
            this.label1.Text = "Asset Image:";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            // 
            // pictureBox1
            // 
            this.pictureBox1.ImageSource = "Images\\showroom1.png";
            this.pictureBox1.Location = new System.Drawing.Point(41, 51);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(444, 238);
            this.pictureBox1.SizeMode = Wisej.Web.PictureBoxSizeMode.StretchImage;
            // 
            // upload1
            // 
            this.upload1.Location = new System.Drawing.Point(41, 295);
            this.upload1.Name = "upload1";
            this.upload1.Size = new System.Drawing.Size(444, 41);
            this.upload1.TabIndex = 7;
            this.upload1.Text = "Upload Image";
            this.upload1.Uploaded += new Wisej.Web.UploadedEventHandler(this.upload1_Uploaded);
            // 
            // NFTAdd
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1227, 644);
            this.Controls.Add(this.groupBox1);
            this.LiveResize = true;
            this.Name = "NFTAdd";
            this.Text = "Add New NFT";
            this.Load += new System.EventHandler(this.MintWallet_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.Button btnSend;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Upload upload1;
        private Wisej.Web.PictureBox pictureBox1;
        private Wisej.Web.Label label1;
        private Wisej.Web.TextBox txtName;
        private Wisej.Web.TextBox txtBuyItNowAmount;
        private Wisej.Web.TextBox txtDescription;
        private Wisej.Web.Label label2;
        private Wisej.Web.ComboBox cmbCategory;
    }
}
