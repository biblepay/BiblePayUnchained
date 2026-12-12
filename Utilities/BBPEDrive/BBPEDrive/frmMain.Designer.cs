namespace BBPDrive
{
    partial class frmMain
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmMain));
            rtb = new RichTextBox();
            timer1 = new System.Windows.Forms.Timer(components);
            btnDeploy = new Button();
            btnRefresh = new Button();
            progressBar1 = new ProgressBar();
            SuspendLayout();
            // 
            // rtb
            // 
            rtb.Location = new Point(31, 32);
            rtb.Margin = new Padding(4);
            rtb.Name = "rtb";
            rtb.Size = new Size(953, 445);
            rtb.TabIndex = 0;
            rtb.Text = "";
            // 
            // timer1
            // 
            timer1.Enabled = true;
            timer1.Interval = 1000;
            timer1.Tick += timer1_Tick;
            // 
            // btnDeploy
            // 
            btnDeploy.Location = new Point(900, 498);
            btnDeploy.Margin = new Padding(4);
            btnDeploy.Name = "btnDeploy";
            btnDeploy.Size = new Size(85, 35);
            btnDeploy.TabIndex = 1;
            btnDeploy.Text = "Deploy";
            btnDeploy.UseVisualStyleBackColor = true;
            btnDeploy.Click += btnDeploy_Click;
            // 
            // btnRefresh
            // 
            btnRefresh.Location = new Point(31, 498);
            btnRefresh.Margin = new Padding(4);
            btnRefresh.Name = "btnRefresh";
            btnRefresh.Size = new Size(85, 35);
            btnRefresh.TabIndex = 2;
            btnRefresh.Text = "Refresh";
            btnRefresh.UseVisualStyleBackColor = true;
            btnRefresh.Click += btnRefresh_Click;
            // 
            // progressBar1
            // 
            progressBar1.Location = new Point(140, 513);
            progressBar1.Name = "progressBar1";
            progressBar1.Size = new Size(746, 15);
            progressBar1.TabIndex = 3;
            progressBar1.Visible = false;
            // 
            // frmMain
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1000, 562);
            Controls.Add(progressBar1);
            Controls.Add(btnRefresh);
            Controls.Add(btnDeploy);
            Controls.Add(rtb);
            Icon = (Icon)resources.GetObject("$this.Icon");
            Margin = new Padding(4);
            Name = "frmMain";
            Text = "BBP Drive 1.557";
            ResumeLayout(false);
        }

        #endregion

        private RichTextBox rtb;
        private System.Windows.Forms.Timer timer1;
        private Button btnDeploy;
        private Button btnRefresh;
        private ProgressBar progressBar1;
    }
}
