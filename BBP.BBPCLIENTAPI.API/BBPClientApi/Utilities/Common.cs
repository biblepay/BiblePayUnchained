using BMSCommon;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPAPI.Utilities
{
    public static class Comm
    {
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
            homePathWin = "c:\\inetpub\\wwwroot";
            return IsWindows() ? homePathWin : homePathLinux;
        }
        public static string GetPathDelimiter()
        {
            string sPathDelimiter = (Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX) ? "/" : "\\";
            return sPathDelimiter;
        }


        public static string GetFolder(string sType)
        {
            string sHomePath = GetHomePath();// BiblePay.BMSD.Common..DSQL.Comm  Common.GetHome GetHomePath() GetRootFolder();
            string sPathDelimiter = GetPathDelimiter();
            sHomePath += sPathDelimiter ;

            string s1 = sHomePath;
            if (sType != "")
                s1 += sPathDelimiter + sType;

            string sSqlPath = Path.Combine(s1);
            if (!Directory.Exists(sSqlPath))
                Directory.CreateDirectory(sSqlPath);
            return sSqlPath;
        }
        private static string BMS_CONFIG_FILE_NAME = "bms.conf";
        public static string GetConfigKeyValue(string _Key, string sPath = "")
        {
            try
            {
                if (sPath == String.Empty)
                {
                    sPath = Path.Combine(GetFolder("bms"), BMS_CONFIG_FILE_NAME);
                }

                if (!System.IO.File.Exists(sPath))
                {
                    return "";
                }

                string sData = System.IO.File.ReadAllText(sPath);
                string[] vData = sData.Split("\n");
                for (int i = 0; i < vData.Length; i++)
                {
                    string sEntry = vData[i];
                    sEntry = sEntry.Replace("\r", "");
                    string[] vRow = sEntry.Split("=");
                    if (vRow.Length >= 2)
                    {
                        string sKey = vRow[0];
                        string sValue = vRow[1];
                        if (sKey.ToLower() == _Key.ToLower())
                            return sValue;
                    }

                }
                return string.Empty;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("LOGIT::" + ex.StackTrace);
                return "";
            }
        }

        public static string GetRootFolder()
        {
            bool fUnix = Environment.OSVersion.Platform == PlatformID.Unix ||
                Environment.OSVersion.Platform == PlatformID.MacOSX;
            string sPath = fUnix ? "/" : "c:\\";
            return sPath;
        }
    }
}
