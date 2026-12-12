using System.Diagnostics;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using BBPDrive.Internal;
using static BBPDrive.Internal.Func;

namespace BBPDrive
{

    public class BBPGlobal
    {
        public static bool RTBChanged = false;
        public static string RTBText = String.Empty;
        public static int UnsentCount { get; set; } = 0;
        public static int TotalCount { get; set; } = 0;

        public static LocalFiles _localFiles = new LocalFiles();

        public static void AppendRTB(string sData)
        {
            RTBText += sData + "\r\n";
            RTBChanged = true;
        }
        public static void ClearRTB()
        {
            RTBText = String.Empty;
            RTBChanged = true;
        }
    }









}
