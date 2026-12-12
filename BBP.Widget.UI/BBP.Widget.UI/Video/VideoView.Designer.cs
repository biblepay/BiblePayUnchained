namespace BBP.WIDGET.UI
{
    partial class VideoView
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
            this.userControlThreadedReply1 = new BBP.WIDGET.UI.UserControlThreadedReply();
            this.iFramePanel1 = new Wisej.Web.IFramePanel();
            this.btnComment = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // userControlThreadedReply1
            // 
            this.userControlThreadedReply1.Location = new System.Drawing.Point(10, 528);
            this.userControlThreadedReply1.Name = "userControlThreadedReply1";
            this.userControlThreadedReply1.Size = new System.Drawing.Size(1125, 181);
            this.userControlThreadedReply1.TabIndex = 1;
            // 
            // iFramePanel1
            // 
            this.iFramePanel1.Location = new System.Drawing.Point(10, -35);
            this.iFramePanel1.Name = "iFramePanel1";
            this.iFramePanel1.Size = new System.Drawing.Size(1125, 548);
            this.iFramePanel1.TabIndex = 2;
            this.iFramePanel1.Text = "iFramePanel1";
            // 
            // btnComment
            // 
            this.btnComment.Location = new System.Drawing.Point(10, 715);
            this.btnComment.Name = "btnComment";
            this.btnComment.Size = new System.Drawing.Size(83, 23);
            this.btnComment.TabIndex = 3;
            this.btnComment.Text = "Comment";
            this.btnComment.Click += new System.EventHandler(this.btnComment_Click);
            // 
            // VideoView
            // 
            this.ClientSize = new System.Drawing.Size(1175, 748);
            this.Controls.Add(this.btnComment);
            this.Controls.Add(this.iFramePanel1);
            this.Controls.Add(this.userControlThreadedReply1);
            this.Name = "VideoView";
            this.Text = "Video View";
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Button btnBEP20Wallet;
        private Wisej.Web.Button btnExchange;
        private Wisej.Web.Button btnBBPWallet;
        private Wisej.Web.Button btnMintCoins;
        private Wisej.Web.GroupBox groupBox1;
        private Wisej.Web.Label label2;
        private Wisej.Web.Label label1;
        private Wisej.Web.Button button1;
        private Wisej.Web.TaskBar taskBar1;
        private Wisej.Web.Button btnPortfolioBuilder;
        private Wisej.Web.Button btnOptionTools;
        private UserControlConnectToMetaMask userControlConnectToMetaMask1;
        private Wisej.Web.TextBox txtMessage;
        private UserControlThreadedReply userControlThreadedReply1;
        private Wisej.Web.IFramePanel iFramePanel1;
        private Wisej.Web.Button btnComment;
    }

}
