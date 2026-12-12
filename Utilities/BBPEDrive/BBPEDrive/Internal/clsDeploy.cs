using BMSCommon.Model;
using Microsoft.VisualBasic;
using System.Reflection;

namespace BBPDrive.Internal
{
    internal class clsDeploy
    {
        public static double nVersion = 1.64;
        public static bool IsWindows()
        {
            bool fUnix = Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX;
            return !fUnix;
        }
        public static string GetHomePath()
        {
            string homePathLinux = (Environment.OSVersion.Platform == PlatformID.Unix ||
                   Environment.OSVersion.Platform == PlatformID.MacOSX)
                    ? Environment.GetEnvironmentVariable("HOME")
                    : Environment.ExpandEnvironmentVariables("%HOMEDRIVE%%HOMEPATH%");
            homePathLinux += "/biblepay";
            string homePathWin = Environment.ExpandEnvironmentVariables("%APPDATA%") + "\\BiblePay\\BMS";
            homePathWin = "c:\\inetpub\\wwwroot\\bms";

            if (!System.IO.Directory.Exists(homePathWin))
            {
                System.IO.Directory.CreateDirectory(homePathWin);
            }
            return IsWindows() ? homePathWin : homePathLinux;
        }
        private static async Task<string> PushUpgradeFile(string sZipPath, string sStorjPath)
        {
            UploadFileObject ufo = new UploadFileObject();
            ufo.SourceFilePath = sZipPath;
            ufo.StorjDestinationPath = sStorjPath;
            string sKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");
            ufo.OverriddenBBPPrivateKey = sKey;
            ufo.User = null;
            UploadFileResult ufoOut = await BBPAPI.Interface.PinLogic.UploadFileWithKey(ufo);
            return ufoOut.URL;
        }


        public static string GetPath(string sModuleName)
        {

            string sHomeDir = GetHomePath();

            string sModulePath = Path.Combine(sHomeDir, "Extensions", sModuleName);
            if (!System.IO.Directory.Exists(sModulePath))
            {
                System.IO.Directory.CreateDirectory(sModulePath);
            }
            return sModulePath;
        }
        public static async Task<bool> DeployModule(string sModuleName)
        {
            try
            {

                string assemblyPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "";
                string sDestFile = Path.Combine(GetPath(sModuleName), sModuleName + ".zip");
                if (System.IO.File.Exists(sDestFile))
                {
                    System.IO.File.Delete(sDestFile);
                }
                System.IO.Compression.ZipFile.CreateFromDirectory(assemblyPath, sDestFile);
                ExtensionObject e = new ExtensionObject();
                e.password = Interaction.InputBox("Enter PW", "Get", "", -1, -1);
                e.Version = nVersion;
                e.Name = sModuleName;
                e.Added = DateTime.Now;
                e.id = sModuleName;
                e.Hash = BMSCommon.Common.GetShaOfFile(sDestFile);
                string sStorjPath = sModuleName + "_" + e.Hash + ".zip";
                string sURL = await PushUpgradeFile(sDestFile, sStorjPath);
                e.URL = sURL;
                // Publishing must be signed with the foundation key (the API checks it, plus the PIN).
                string sPrevSigningKey = BBPAPI.Interface.CoreGlobals.SigningKey;
                BBPAPI.Interface.CoreGlobals.SigningKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");
                bool f1;
                try
                {
                    f1 = await BBPAPI.Interface.PinLogic.SaveExtension(e);
                }
                finally
                {
                    BBPAPI.Interface.CoreGlobals.SigningKey = sPrevSigningKey;
                }
                System.IO.File.Delete(sDestFile);
                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("clsDeploy::" + ex.Message);
                return false;
            }
        }
    }
}
