namespace BBP.WIDGET.UI
{
    partial class UserControlConnectToMetaMask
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
            this.btnConnectToMetaMask = new Wisej.Web.Button();
            this.SuspendLayout();
            // 
            // btnConnectToMetaMask
            // 
            this.btnConnectToMetaMask.Location = new System.Drawing.Point(0, 0);
            this.btnConnectToMetaMask.Name = "btnConnectToMetaMask";
            this.btnConnectToMetaMask.Size = new System.Drawing.Size(104, 43);
            this.btnConnectToMetaMask.TabIndex = 0;
            this.btnConnectToMetaMask.Text = "Connect To MetaMask";
            this.btnConnectToMetaMask.Click += new System.EventHandler(this.btnConnectToMetaMask_Click);
            // 
            // UserControlConnectToMetaMask
            // 
            this.Controls.Add(this.btnConnectToMetaMask);
            this.Name = "UserControlConnectToMetaMask";
            this.Size = new System.Drawing.Size(120, 57);
            this.ResumeLayout(false);

        }

        #endregion

        private Wisej.Web.Button btnConnectToMetaMask;
    }
}
