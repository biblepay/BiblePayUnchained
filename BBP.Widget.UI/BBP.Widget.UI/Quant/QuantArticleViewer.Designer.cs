namespace BBP.WIDGET.UI
{
    partial class QuantArticleViewer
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
            this.panelTop = new Wisej.Web.Panel();
            this.lblSource = new Wisej.Web.Label();
            this.btnOpenOriginal = new Wisej.Web.Button();
            this.frame = new Wisej.Web.IFramePanel();
            this.panelTop.SuspendLayout();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.Controls.Add(this.lblSource);
            this.panelTop.Controls.Add(this.btnOpenOriginal);
            this.panelTop.Dock = Wisej.Web.DockStyle.Top;
            this.panelTop.Name = "panelTop";
            this.panelTop.Padding = new Wisej.Web.Padding(10, 4, 10, 4);
            this.panelTop.Size = new System.Drawing.Size(900, 40);
            this.panelTop.TabIndex = 0;
            //
            // lblSource
            //
            this.lblSource.Dock = Wisej.Web.DockStyle.Fill;
            this.lblSource.Name = "lblSource";
            this.lblSource.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // btnOpenOriginal
            //
            this.btnOpenOriginal.Dock = Wisej.Web.DockStyle.Right;
            this.btnOpenOriginal.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/external-link.svg";
            this.btnOpenOriginal.Name = "btnOpenOriginal";
            this.btnOpenOriginal.Size = new System.Drawing.Size(140, 32);
            this.btnOpenOriginal.TabIndex = 1;
            this.btnOpenOriginal.Text = "Open original";
            this.btnOpenOriginal.ToolTipText = "Open the publisher's page in a new browser tab";
            this.btnOpenOriginal.Click += new System.EventHandler(this.btnOpenOriginal_Click);
            //
            // frame
            //
            this.frame.Dock = Wisej.Web.DockStyle.Fill;
            this.frame.Name = "frame";
            this.frame.TabIndex = 2;
            //
            // QuantArticleViewer
            //
            this.ClientSize = new System.Drawing.Size(900, 760);
            this.Controls.Add(this.frame);
            this.Controls.Add(this.panelTop);
            this.Name = "QuantArticleViewer";
            this.StartPosition = Wisej.Web.FormStartPosition.CenterScreen;
            this.Text = "Article";
            this.Load += new System.EventHandler(this.QuantArticleViewer_Load);
            this.panelTop.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private Wisej.Web.Panel panelTop;
        private Wisej.Web.Label lblSource;
        private Wisej.Web.Button btnOpenOriginal;
        private Wisej.Web.IFramePanel frame;
    }
}
