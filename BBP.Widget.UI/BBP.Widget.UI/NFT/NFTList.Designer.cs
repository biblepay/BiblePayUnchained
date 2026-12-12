namespace BBP.WIDGET.UI
{
    partial class NFTList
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
            this.userControlImageGallery1 = new BBP.WIDGET.UI.UserControlImageGallery();
            this.SuspendLayout();
            // 
            // userControlImageGallery1
            // 
            this.userControlImageGallery1.Location = new System.Drawing.Point(3, -9);
            this.userControlImageGallery1.Name = "userControlImageGallery1";
            this.userControlImageGallery1.Size = new System.Drawing.Size(1124, 665);
            this.userControlImageGallery1.TabIndex = 0;
            // 
            // NFTList
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = Wisej.Web.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1166, 673);
            this.Controls.Add(this.userControlImageGallery1);
            this.LiveResize = true;
            this.Name = "NFTList";
            this.Text = "NFT List";
            this.ResumeLayout(false);

        }

        #endregion

        private UserControlImageGallery userControlImageGallery1;
    }
}
