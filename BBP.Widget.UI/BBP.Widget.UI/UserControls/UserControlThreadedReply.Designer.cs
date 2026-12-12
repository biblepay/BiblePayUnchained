namespace BBP.WIDGET.UI
{
    partial class UserControlThreadedReply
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
            this.htmlPanel1 = new Wisej.Web.HtmlPanel();
            this.SuspendLayout();
            // 
            // htmlPanel1
            // 
            this.htmlPanel1.Focusable = false;
            this.htmlPanel1.Location = new System.Drawing.Point(3, 9);
            this.htmlPanel1.Name = "htmlPanel1";
            this.htmlPanel1.Size = new System.Drawing.Size(1387, 393);
            this.htmlPanel1.TabIndex = 0;
            this.htmlPanel1.TabStop = false;
            // 
            // UserControlThreadedReply
            // 
            this.Controls.Add(this.htmlPanel1);
            this.Name = "UserControlThreadedReply";
            this.Size = new System.Drawing.Size(1402, 412);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Button btnConnectToMetaMask;
        private Wisej.Web.HtmlPanel htmlPanel1;
    }
}
