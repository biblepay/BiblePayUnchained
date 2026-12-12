using BBP.ModelNew.Shared;
using BBPAPI;
using BBPDrive;
using BBPDrive.Internal;
using System.Diagnostics;
using System.Timers;
using static BMSCommon.Encryption;

namespace BBPEDrive.Internal
{
    public class BBPDriveWatcher
    {
        private static string CPath = "c:\\inetpub\\wwwroot\\BBPDrive";
        private static uplink.NET.Models.ObjectList lCloudCache = null;
        private static string sWKey = "";
        private static string sPrefix = "ZZZZ";
        private List<Task> lUnsent = new List<Task>();

        private System.Timers.Timer _timer = null;


        public async Task CacheBaseFiles()
        {
            for (int i = 0; i < 5; i++)
            {
                
                bool fMatches = await ReplicateLocalFilesToCloud();
                if (fMatches)
                {
                    lUnsent.Clear();

                    break;
                }
            }
        }

        public async Task<bool> Init()
        {

            BBPKeyPair bpk = new BBPKeyPair();
            //bpk.PrivKey = sPrivKey;

            string sPath = "c:\\inetpub\\wwwroot\\BMS\\Extensions\\BBPDrive\\settings.txt";
            bpk.PrivKey = BMSCommon.Common.GetConfigKeyValue("privkey", sPath);

            // Initialize BBPAPI
            WebSession ws = new WebSession();
            ws.SessionID = Guid.NewGuid().ToString();
            BBPAPI.Interface.CoreGlobals.Init(ws);
            // Sign every API request with this user's key (BBPDrive has no WIDGET.UI session).
            BBPAPI.Interface.CoreGlobals.SigningKey = bpk.PrivKey;
            // End of BBPAPI initialization.
            try
            {
                bpk.PubKey = await BBPAPI.Interface.Repository.GETPUBKEY(false, bpk.PrivKey);
            }
            catch(Exception ex)
            {
                BMSCommon.Common.Log("BBPDRIVEERR::" + ex.Message);
            }
            if (bpk.PubKey.Length < 6)
            {
                MessageBox.Show("Unable to retrieve private key from settings.txt.  "
                    +" You must set privkey=privkey in c:\\inetpub\\wwwroot\\bms\\Extensions\\BBPDrive\\settings.txt");
                return false;
            }

            sPrefix = bpk.PubKey.Substring(0, 6).ToUpper();

            bpk = await BBPAPI.Interface.PinLogic.StorjAccessRWCreate(bpk);
            sWKey = bpk.Access;

            // This is the count that exists before the sync.
            await CacheBaseFiles();

            string sTotalPath = Path.Combine(CPath, sPrefix);

            if (!System.IO.Directory.Exists(sTotalPath))
            {
                System.IO.Directory.CreateDirectory(sTotalPath);
            }
            watch();

            // Launch Windows Explorer
            Process.Start("explorer.exe", sTotalPath);

            // Create a timer with the specified interval
            int intervalMs = 4000;
            _timer = new System.Timers.Timer(intervalMs);

            // Set to auto-reset (repeats after each interval)
            _timer.AutoReset = true;
            _timer.Elapsed += OnTimedEvent;
            _timer.Start();

            return true;
        }

        private DateTime dtSending = DateTime.MinValue;
        private bool fStarted = false;

        private void PruneSent()
        {
            for (int i = 0; i < lUnsent.Count; i++)
            {
                Task t = lUnsent[i];
                if (t.IsCompleted)
                {
                    lUnsent.RemoveAt(i);
                    i--;
                }
            }
        }

        private int GetUnfinishedPct()
        {
            int nUnsent = 0;
            for (int i = 0; i < lUnsent.Count; i++)
            {
                Task t = lUnsent[i];
                if (!t.IsCompleted)
                {
                    nUnsent++;
                }
            }
            return nUnsent;
        }

        
        private async void OnTimedEvent(object sender, ElapsedEventArgs e)
        {

            TimeSpan tsElapsed = DateTime.Now - dtSending;
            int nCurUnsentCount = lUnsent.Count - GetUnfinishedPct();

            bool fStagnating = (BBPGlobal.UnsentCount == nCurUnsentCount) && BBPGlobal.UnsentCount > 0;

            if (fStarted && lUnsent.Count > 0 && tsElapsed.TotalSeconds > 300 && fStagnating)
            {
                // hung.
                lUnsent.Clear();
                fStarted = false;
                BBPGlobal.AppendRTB("Restarting Hung.");
                // todo here - Call the refresh
                await CacheBaseFiles();
            }


            BBPGlobal.UnsentCount = nCurUnsentCount;
            BBPGlobal.TotalCount = lUnsent.Count;

            if (lUnsent.Count > 0 && !fStarted)
            {
                fStarted = true;
                dtSending = DateTime.Now;
                await Task.WhenAll(lUnsent);
                PruneSent();
                //lUnsent.Clear();
                BBPGlobal.AppendRTB("Caught up");
                fStarted = false;
            }
        }
        // cache the local drive in the list
        public static void CacheLocalFiles()
        {
            BBPGlobal._localFiles.Files.Clear();
            string sFullPath = Path.Combine(CPath, sPrefix);
            if (!System.IO.Directory.Exists(sFullPath))
            {
                System.IO.Directory.CreateDirectory(sFullPath);
            }
            string[] files = Directory.GetFiles(sFullPath, "*.*", SearchOption.AllDirectories);

            foreach (string file in files)
            {
                FileInfo fi = new FileInfo(file);
                FileItem fit = new FileItem();
                fit.Modified = fi.LastWriteTime;
                fit.Size = fi.Length;
                fit.FullName = fi.FullName;
                BBPGlobal._localFiles.Files.Add(fit);
            }
            BBPGlobal.AppendRTB("Local Files=" + BBPGlobal._localFiles.Files.Count);
        }

        private static uplink.NET.Models.Object ExistsInCloud(string sPath)
        {
            if (sPath.StartsWith("/"))
            {
                sPath = sPath.Substring(1, sPath.Length - 1);
            }
            for (int i = 0; i < lCloudCache.Items.Count; i++)
            {
                uplink.NET.Models.Object o = lCloudCache.Items[i];
                if (o.Key == sPath)
                {
                    return o;
                }
            }
            return null;
        }

        private static string GetStorjPath(FileInfo fi)
        {
            string sPartialPath = fi.FullName.Replace(CPath, "");
            sPartialPath = sPartialPath.Replace("\\", "/");
            if (sPartialPath.StartsWith("/"))
            {
                sPartialPath = sPartialPath.Substring(1, sPartialPath.Length - 1);
            }
            return sPartialPath;
        }


        private static async Task PushFromLocalToCloud(FileInfo fi)
        {
            string sPartialPath = GetStorjPath(fi);
            //shoot to cloud
            string sDest = "" + sPartialPath;
            // Add as a cloud object
            uplink.NET.Models.Object oNew = new uplink.NET.Models.Object();
            oNew.Key = sPartialPath;
            lCloudCache.Items.Add(oNew);
            await StorjIOReadOnly.StorjUploadAsync2(sWKey, fi.FullName, sDest);
        }

  
        private static async Task<bool> ReplicateLocalFilesToCloud()
        {
            try
            {
                lCloudCache = await StorjIOReadOnly.StorjGetObjects("bbp0", sPrefix + "/", true);

                CacheLocalFiles();

                // Returns if the local file count matches the cloud file count.
                List<Task> lPushers = new List<Task>();
                for (int i = 0; i < BBPGlobal._localFiles.Files.Count; i++)
                {
                    FileItem fit = BBPGlobal._localFiles.Files[i];
                    FileInfo fi = new FileInfo(fit.FullName);
                    string sPartialPath = GetStorjPath(fi);
                    uplink.NET.Models.Object o = ExistsInCloud(sPartialPath);
                    if (o == null)
                    {
                        Task tGoing = PushFromLocalToCloud(fi);
                        lPushers.Add(tGoing);

                    }
                }

                await Task.WhenAll(lPushers);
                List<Task> lPullers = new List<Task>();

                // Exists in Cloud but not in local
                for (int i = 0; i < lCloudCache.Items.Count; i++)
                {
                    uplink.NET.Models.Object o = lCloudCache.Items[i];
                    string sFullPath = Path.Combine(CPath, o.Key);
                    sFullPath = sFullPath.Replace("/", "\\");
                    FileInfo fiLocal = ExistsLocally(sFullPath);
                    if (fiLocal == null)
                    {
                        //in cloud but not in local, pull down
                        Task tPulling = StorjIOReadOnly.StorjDownloadLgNoPrefixAsync(o.Key, sFullPath);
                        lPullers.Add(tPulling);
                    }
                }
                await Task.WhenAll(lPullers);
                BBPGlobal.AppendRTB("Cloud Files=" + lCloudCache.Items.Count + ", LocalFiles=" + BBPGlobal._localFiles.Files.Count.ToString());

                bool fMatches = BBPGlobal._localFiles.Files.Count == lCloudCache.Items.Count;
                return fMatches;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
      

        private static FileInfo ExistsLocally(string sFullPath)
        {
            if (System.IO.File.Exists(sFullPath))
            {
                FileInfo fi = new FileInfo(sFullPath);
                return fi;
            }
            else
            {
                return null;
            }
        }



        private bool IsFolder(string sPath)
        {
            try
            {
                FileAttributes attributes = File.GetAttributes(sPath);
                if (attributes.HasFlag(FileAttributes.Directory))
                {
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                FileInfo fiTemp = new FileInfo(sPath);
                if (fiTemp.Extension == String.Empty)
                {
                    // This happens when they delete a directory, and it no longer exists.
                    // C# cannot detect a directory is Going to be deleted ahead of time.
                    return true;
                }
                return false;
            }
        }


        private void DeleteEntireCloudFolder(string sPath)
        {
            // Used on Folder Delete.
            FileInfo fi = new FileInfo(sPath);
            string sPartialPath = GetStorjPath(fi) + "/";
            for (int i = 0; i < lCloudCache.Items.Count; i++)
            {
                uplink.NET.Models.Object o = lCloudCache.Items[i];
                if (o.Key.StartsWith(sPartialPath))
                {
                    Task t = StorjIOReadOnly.StorjDelete(sWKey, o.Key);
                    lUnsent.Add(t);
                    BBPGlobal.AppendRTB("Folder Delete::" + o.Key);
                }
            }
        }


        private async void OnRenamed(object source, RenamedEventArgs e)
        {
            bool bFolder = IsFolder(e.FullPath);
            FileInfo fi = new FileInfo(e.FullPath);
            if (e.ChangeType.ToString() == "Renamed")
            {
                if (bFolder)
                {
                    // dont worry about Directory Changes in this case.
                    return;
                }
                // Need to delete the old renamed file
                FileInfo fiDeleted = new FileInfo(e.OldFullPath);
                string sDelePath = GetStorjPath(fiDeleted);
                Task tDel = StorjIOReadOnly.StorjDelete(sWKey, sDelePath);
                lUnsent.Add(tDel);
                BBPGlobal.AppendRTB("Rename-Deleted " + fiDeleted.FullName);
                if (System.IO.File.Exists(fi.FullName))
                {
                    Task tUp = PushFromLocalToCloud(fi);
                    lUnsent.Add(tUp);
                    BBPGlobal.AppendRTB("Renamed " + fi.FullName);
                }
            }
        }

        private async void OnChanged(object source, FileSystemEventArgs e)
        {
            bool bFolder = IsFolder(e.FullPath);
            FileInfo fi = new FileInfo(e.FullPath);
            if (e.ChangeType.ToString()=="Deleted")
            {
                if (bFolder)
                {
                    // need to delete the entire storj folder instead.
                    DeleteEntireCloudFolder(e.FullPath);
                    return;
                }

                string sPartialPath = GetStorjPath(fi);
                try
                {
                    Task tDel = StorjIOReadOnly.StorjDelete(sWKey, sPartialPath);
                    lUnsent.Add(tDel);
                    BBPGlobal.AppendRTB("Deleted " + fi.FullName);
                }
                catch(Exception ex)
                {
                    BBPGlobal.AppendRTB("ERROR! Cannot Delete " + fi.FullName);
                }
                return;
            }

            else if (e.ChangeType.ToString() == "Changed")
            {
                if (bFolder)
                {
                    // dont worry about Directory Changes in this case.
                    return;
                }

                if (System.IO.File.Exists(fi.FullName))
                {
                    // It was edited, or the timestamp was changed.
                    Task tUp = PushFromLocalToCloud(fi);
                    lUnsent.Add(tUp);
                    BBPGlobal.AppendRTB("Edited " + fi.FullName);
                }
            }

            if (e.ChangeType.ToString() == "Created")
            {
                if (bFolder)
                {
                    BBPGlobal.AppendRTB("Skipping directory change " + fi.FullName);
                    return;
                }
                // this file was added - shoot up to cloud
                Task tUp2 = PushFromLocalToCloud(fi);
                lUnsent.Add(tUp2);
                BBPGlobal.AppendRTB("Adding " + fi.FullName);
            }
        }



        FileSystemWatcher watcher = new FileSystemWatcher();
        private void watch()
        {
            watcher.Path = Path.Combine(CPath, sPrefix);
            watcher.InternalBufferSize = 256000;

            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
            watcher.Filter = "*.*";
            watcher.Changed += new FileSystemEventHandler(OnChanged);
            watcher.Created += new FileSystemEventHandler(OnChanged);
            watcher.Deleted += new FileSystemEventHandler(OnChanged);
            watcher.Renamed += new RenamedEventHandler(OnRenamed);
            watcher.Error += new ErrorEventHandler(OnError);
            watcher.IncludeSubdirectories = true;
            watcher.EnableRaisingEvents = true;
        }


        private void OnError(object source, ErrorEventArgs e)
        {
            if (e.GetException().GetType() == typeof(InternalBufferOverflowException))
            {
                BBPGlobal.AppendRTB("Error: File System Watcher internal buffer overflow at " + DateTime.Now);
            }
            else
            {
                BBPGlobal.AppendRTB("Error: Watched directory not accessible at " + DateTime.Now );
            }
            NotAccessibleError(watcher, e);
        }

        static void NotAccessibleError(FileSystemWatcher source, ErrorEventArgs e)
        {
            source.EnableRaisingEvents = false;
            int iMaxAttempts = 120;
            int iTimeOut = 30000;
            int i = 0;
            while (source.EnableRaisingEvents == false && i < iMaxAttempts)
            {
                i += 1;
                try
                {
                    source.EnableRaisingEvents = true;
                }
                catch
                {
                    source.EnableRaisingEvents = false;
                    System.Threading.Thread.Sleep(iTimeOut);
                }
            }

        }

    }
}
