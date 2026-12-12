using BBP.ModelNew.Shared;
using BBPAPI.Interface;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace BiblePayExtensions
{
	public partial class Form1 : Form
	{
		private static Form _frmMain = null;
		public Form1()
		{
			InitializeComponent();
			progressBar1.Maximum = 100;
			_frmMain = this;
			PopulateExtensions();
		}

		private void LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
		{
			LinkLabel l = (LinkLabel)sender;
			ExtensionObject exo = (ExtensionObject)l.Tag;
			string s1 = exo.Name;
		}

		private async void PopulateExtensions()
		{
			// Populate the UI with the RDP account information

			dgvExtensions.Rows.Clear();
			dgvExtensions.Columns.Clear();
			dgvExtensions.ReadOnly = true;
			dgvExtensions.RowHeadersVisible = false;
			dgvExtensions.AllowUserToAddRows = false;
			dgvExtensions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

			dgvExtensions.Columns.Add("ModuleName", "Extension Name");
			dgvExtensions.Columns.Add("Version", "Version");
			dgvExtensions.Columns.Add("Updated", "Last Updated");
			dgvExtensions.Columns.Add("Status", "Status");
			dgvExtensions.Columns.Add("Launch", "Launch");
			for (int i = 0; i < dgvExtensions.Columns.Count; i++)
			{
				dgvExtensions.Columns[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
			}

			WebSession ws = new WebSession();
			BBPAPI.Interface.CoreGlobals.Init(ws);


            List<ExtensionObject> r = await BBPAPI.Interface.PinLogic.GetExtensions();

			foreach (ExtensionObject eo in r)
			{
				if (!eo.Name.ToLower().Contains("biblepayrdp"))
				{
					var index = dgvExtensions.Rows.Add();
					dgvExtensions.Rows[index].Cells["ModuleName"].Value = eo.Name;
					dgvExtensions.Rows[index].Cells["Version"].Value = eo.Version;
					dgvExtensions.Rows[index].Cells["Updated"].Value = eo.Added;
					bool fMatches = BusinessLogic.Logic.MatchesLocalDrive(eo);
					string sNarr = fMatches ? "Installed" : "Upgrading";
					dgvExtensions.Rows[index].Cells["Status"].Value = sNarr;
					DataGridViewButtonCell dgvbcLaunch = new DataGridViewButtonCell();
					dgvbcLaunch.Value = "Launch";
					dgvbcLaunch.Tag = eo;
					dgvExtensions.Rows[index].Cells["Launch"] = dgvbcLaunch;
				}
			}
			System.Threading.Thread tUpgrade = new Thread(Upgrade);
			tUpgrade.Start();
		}


        private static bool fWorking = false;

		private async void Upgrade()
		{
			if (fWorking == true)
				return;

			fWorking = true;

			string sZipPath = String.Empty;
			try
			{
				// If any modules need upgraded, do this in background
				for (int i = 0; i < dgvExtensions.Rows.Count; i++)
				{
					string sStatus = dgvExtensions.Rows[i].Cells["Status"].Value.ToStr();
					if (sStatus == "Upgrading")
					{
						_pbValue = 10;

						System.Threading.Thread.Sleep(1000);

						// 1st, pull it down
						ExtensionObject eo = (ExtensionObject)dgvExtensions.Rows[i].Cells["Launch"].Tag;

						string sPath = BusinessLogic.Logic.GetModulePath(eo.Name);
						sZipPath = Path.Combine(sPath, eo.Name + ".zip");

						if (System.IO.File.Exists(sZipPath))
						{
							System.IO.File.Delete(sZipPath);
						}
                        bool fTask = await BBPAPI.StorjIOReadOnly.StorjDownloadLg(eo.URL, sZipPath);
						if (!fTask)
						{
							MessageBox.Show("Unable to upgrade module.  Please try again later.");
							continue;
						}
						_pbValue = 50;

						// Extract to the module dir
						System.IO.Compression.ZipFile.ExtractToDirectory(sZipPath, sPath, true);
						_pbValue = 99;

						System.Threading.Thread.Sleep(1000);
						_pbValue = 0;
						// change the status
						dgvExtensions.Rows[i].Cells["Status"].Value = "Installed";

					}
				}
			}
			catch (Exception ex)
			{
				_pbValue = 0;

				if (System.IO.File.Exists(sZipPath))
				{
					System.IO.File.Delete(sZipPath);
				}
				MessageBox.Show("Sorry, the module could not be upgraded. (" + ex.Message + ").  Try closing the extension first, then retry the upgrade. ");
			}
			_pbValue = 0;
			fWorking = false;
		}

		private async void dgvExtensions_CellContentClick(object sender, DataGridViewCellEventArgs e)
		{
			try
			{
				DataGridViewCell dgvc = dgvExtensions.Rows[e.RowIndex].Cells[e.ColumnIndex];
				if (dgvc.Value == "Launch")
				{
					string sStatus = dgvExtensions.Rows[e.RowIndex].Cells["Status"].Value.ToStr();


					if (sStatus == "Upgrading")
					{
						MessageBox.Show("Please wait until the module is upgraded.");
						return;
					}
					else
					{
						ExtensionObject r = (ExtensionObject)dgvc.Tag;
                        string sPath = BusinessLogic.Logic.GetModulePath(r.Name);
						string sFile = r.Name + ".EXE";
                        string sFullPath = Path.Combine(sPath, sFile);
                        Process p = new Process();
						p.StartInfo.WorkingDirectory = sPath;
						p.StartInfo.UseShellExecute = true;
						p.StartInfo.FileName = sFile;
						p.StartInfo.WindowStyle = ProcessWindowStyle.Normal;
						p.Start();
					}
				}
			}
			catch (Exception ex)
			{
				BMSCommon.Common.Log(ex.Message);
			}
		}


		private void Form1_Load(object sender, EventArgs e)
		{

		}

		private void backgroundWorker1_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
		{
			Upgrade();
		}

		private static int _pbValue = 0;
		private void timer1_Tick(object sender, EventArgs e)
		{
			if (_pbValue == 0)
			{
				progressBar1.Visible = false;
			}
			else
			{
				progressBar1.Visible = true;
				progressBar1.Value = _pbValue;
				_pbValue += 1;
				if (_pbValue > progressBar1.Maximum - 2)
				{
					_pbValue = progressBar1.Maximum;
				}
				Application.DoEvents();
			}
		}

		private void Form1_FormClosing(object sender, FormClosingEventArgs e)
		{
			System.Environment.Exit(0);
		}
	}
}
