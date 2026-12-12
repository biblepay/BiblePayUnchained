namespace BBP.WIDGET.UI
{
    partial class UserControlNotifications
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
            this.htmlPanel1 = new Wisej.Web.HtmlPanel();
            this.timerCloser = new Wisej.Web.Timer(this.components);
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
            this.htmlPanel1.ElementClick += new Wisej.Web.HtmlPanelElementClickHandler(this.htmlPanel1_ElementClick);
            this.htmlPanel1.MouseLeave += new System.EventHandler(this.htmlPanel1_MouseLeave);
            // 
            // timerCloser
            // 
            this.timerCloser.Interval = 2000;
            this.timerCloser.Tick += new System.EventHandler(this.timerCloser_Tick);
            // 
            // UserControlNotifications
            // 
            this.Controls.Add(this.htmlPanel1);
            this.Name = "UserControlNotifications";
            this.Size = new System.Drawing.Size(1402, 412);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Button btnConnectToMetaMask;
        private Wisej.Web.HtmlPanel htmlPanel1;
        private Wisej.Web.Timer timerCloser;
    }
}
