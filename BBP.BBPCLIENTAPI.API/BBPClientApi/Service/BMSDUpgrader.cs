using BMSCommon;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace BBPAPI
{
	internal class BMSDUpgrader
    {

        public static string GetRIDForPlatform()
        {
            string sRID = String.Empty;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                sRID = "osx-x64";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                sRID = "win-x64";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))

            {
                sRID = "linux-x64";
            }
            return sRID;
        }

        private static int nLastUpgradeChecked = 0;
        public static bool fWebDeployMatches = false;

        public static async Task<bool> UpgradeBMSD()
        {
            bool fPrimary = BBPAPI.Service.IsPrimary();
            if (fPrimary)
            { return false; }


            try
            {
                int nAge = BMSCommon.Common.UnixTimestamp() - nLastUpgradeChecked;
                if (nAge < 60 * 30)
                {
                    return false;
                }
                nLastUpgradeChecked = BMSCommon.Common.UnixTimestamp();
                string programFilesX86 = Environment.ExpandEnvironmentVariables("%ProgramFiles(x86)%");
                string programFiles = Environment.ExpandEnvironmentVariables("%ProgramW6432%");
                string sBBPProgramDir = Path.Combine(programFiles, "biblepaycore");
                // Start of ZIP (Web upgrade process)
                string sHomeDir = BMSCommon.Common.GetHomePath();
                string sRID = GetRIDForPlatform();
                string sWebZipFileName = "BMS_" + sRID + ".zip";
                string sPrefix = "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM";
                string sRemotePathZip = sPrefix + "/binaries/" + sWebZipFileName;
                string sRemotePathHashWeb = sRemotePathZip + ".hash";
                string sRemoteHashValueWeb = await BBPAPI.StorjIOReadOnly.StorjDownloadString(null, sRemotePathHashWeb);
                string sLocalZipFile = Path.Combine(sHomeDir, sWebZipFileName);
                string sLocalHashWeb = Common.GetShaOfFile(sLocalZipFile);
                string sBBPDir = Path.Combine(sHomeDir, "biblepay");
                string sFileNameBin = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "BMSD.exe" : "BMSD";
                string sFullEXEPath = Path.Combine(sBBPProgramDir, sFileNameBin);
                fWebDeployMatches = (sLocalHashWeb == sRemoteHashValueWeb);
                if (fWebDeployMatches)
                {
                    return true;
                }
                Common.Log("BMSD_HASH_LOCAL_WEB::" + sLocalHashWeb + " , remotehash=" + sRemoteHashValueWeb);
                if (!String.IsNullOrEmpty(sLocalHashWeb)  && !String.IsNullOrEmpty(sRemoteHashValueWeb) && sRemoteHashValueWeb != sLocalHashWeb)
                {
                    Common.Log("Node needs upgraded... Launching BMSD...");
                    if (System.IO.File.Exists(sFullEXEPath))
                    {
                        ProcessStartInfo start = new ProcessStartInfo();
                        start.FileName = sFullEXEPath;
                        start.WindowStyle = ProcessWindowStyle.Hidden;
                        start.CreateNoWindow = true;
                        Process.Start(start);
                        System.Environment.Exit(0);
                        return true;
                    }
                }

                // (Upgrading the BMSD binary itself isn't possible here: it lives under Program Files, which we can't write.)
                return false; //not upgraded
            }
            catch(Exception ex1)
            {
                Common.Log("Unable to upgrade node..." + ex1.Message);
                return false;
            }

        }
    }
}

