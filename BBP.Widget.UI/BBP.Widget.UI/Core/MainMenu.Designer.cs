namespace BBP.WIDGET.UI
{
    partial class MainMenu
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
            this.desktop1 = new Wisej.Web.Desktop();
            this.pbNotifications = new Wisej.Web.PictureBox();
            this.lblVersion = new Wisej.Web.Label();
            this.pbAdmin = new Wisej.Web.PictureBox();
            this.pictureBox1 = new Wisej.Web.PictureBox();
            this.navigationBar1 = new Wisej.Web.Ext.NavigationBar.NavigationBar();
            this.desktop1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pbNotifications)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pbAdmin)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.SuspendLayout();
            // 
            // desktop1
            // 
            this.desktop1.Controls.Add(this.pbNotifications);
            this.desktop1.Controls.Add(this.lblVersion);
            this.desktop1.Controls.Add(this.pbAdmin);
            this.desktop1.Controls.Add(this.pictureBox1);
            this.desktop1.Controls.Add(this.navigationBar1);
            this.desktop1.Location = new System.Drawing.Point(-8, 3);
            this.desktop1.Name = "desktop1";
            this.desktop1.Size = new System.Drawing.Size(1741, 983);
            this.desktop1.Text = "desktop1";
            this.desktop1.Wallpaper = "Images/BBP1024768.png";
            // 
            // pbNotifications
            // 
            this.pbNotifications.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/stack-exchange.svg";
            this.pbNotifications.Location = new System.Drawing.Point(213, 0);
            this.pbNotifications.Name = "pbNotifications";
            this.pbNotifications.Size = new System.Drawing.Size(50, 50);
            this.pbNotifications.SizeMode = Wisej.Web.PictureBoxSizeMode.Cover;
            this.pbNotifications.Click += new System.EventHandler(this.pbNotifications_Click);
            // 
            // lblVersion
            // 
            this.lblVersion.AutoSize = true;
            this.lblVersion.Location = new System.Drawing.Point(269, 6);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(41, 23);
            this.lblVersion.TabIndex = 10;
            this.lblVersion.Text = "v2.1";
            // 
            // pbAdmin
            // 
            this.pbAdmin.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/child.svg";
            this.pbAdmin.Location = new System.Drawing.Point(1115, 519);
            this.pbAdmin.Name = "pbAdmin";
            this.pbAdmin.Size = new System.Drawing.Size(43, 33);
            this.pbAdmin.Click += new System.EventHandler(this.pbAdmin_Click);
            // 
            // pictureBox1
            // 
            this.pictureBox1.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/fire.svg?color=#FF005E";
            this.pictureBox1.Location = new System.Drawing.Point(272, 827);
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.Size = new System.Drawing.Size(43, 33);
            this.pictureBox1.Click += new System.EventHandler(this.pictureBox1_Click);
            // 
            // navigationBar1
            // 
            this.navigationBar1.BackgroundImageLayout = Wisej.Web.ImageLayout.Tile;
            this.navigationBar1.Dock = Wisej.Web.DockStyle.Left;
            this.navigationBar1.Font = new System.Drawing.Font("default", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            this.navigationBar1.Logo = "Images\\bbp0.png";
            this.navigationBar1.Name = "navigationBar1";
            this.navigationBar1.Size = new System.Drawing.Size(266, 935);
            this.navigationBar1.TabIndex = 9;
            this.navigationBar1.Text = "BiblePay Unchained";
            // 
            // MainMenu
            // 
            this.Controls.Add(this.desktop1);
            this.Name = "MainMenu";
            this.Size = new System.Drawing.Size(1843, 991);
            this.desktop1.ResumeLayout(false);
            this.desktop1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pbNotifications)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pbAdmin)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        private Wisej.Web.Desktop desktop1;
        private Wisej.Web.Ext.NavigationBar.NavigationBar navigationBar1;
        private Wisej.Web.PictureBox pictureBox1;
        private Wisej.Web.PictureBox pbAdmin;
        private Wisej.Web.Label lblVersion;
        private Wisej.Web.PictureBox pbNotifications;
    }

}
