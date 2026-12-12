using BBPEDrive.Internal;
using BBPDrive.Internal;

namespace BBPDrive
{

    public partial class frmMain : Form
    {
        public frmMain()
        {
            InitializeComponent();
            Init();
        }

        private static BBPDriveWatcher watcher = null;
        public async void Init()
        {
            this.Text = "BBP Drive v" + clsDeploy.nVersion.ToString();

            if (!System.Diagnostics.Debugger.IsAttached)
            {
                btnDeploy.Visible = false;
            }

            watcher = new BBPDriveWatcher();
            bool fSuccess = await watcher.Init();
            if (!fSuccess)
            {
                Environment.Exit(0);
            }

            return;

        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (BBPGlobal.RTBChanged)
            {
                BBPGlobal.RTBChanged = false;
                rtb.Text = BBPGlobal.RTBText;
                rtb.SelectionStart = rtb.Text.Length;
                // Scroll to the caret position
                rtb.ScrollToCaret();
                
            }

            if (BBPGlobal.UnsentCount > 0)
            {
                try
                {
                    progressBar1.Maximum = BBPGlobal.TotalCount;
                    progressBar1.Value = BBPGlobal.UnsentCount;
                    progressBar1.Visible = true;
                }
                catch(Exception ex)
                {
                    BMSCommon.Common.Log(ex.Message);
                }
            }
            else
            {
                progressBar1.Visible = false;
            }
        }

        private async void btnDeploy_Click(object sender, EventArgs e)
        {
            await clsDeploy.DeployModule("BBPDrive");
            MessageBox.Show("Done");
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await watcher.CacheBaseFiles();
        }
    }

}
