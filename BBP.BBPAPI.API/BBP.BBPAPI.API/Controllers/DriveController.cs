using BBPAPI;
using Microsoft.AspNetCore.Mvc;



namespace bbp.core.api.Controllers;

[ApiController]
// Per-IP limit on every public Drive route (bms.conf "drivelimitperminute", default 60/min; see Internal/ClientIp.cs).
[Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(BBP.CORE.API.Utilities.DriveRateLimit.PolicyName)]
public class DriveController : Controller
{
    public DriveController()
    {
    }

        private static string GetMimeTypeByWindowsRegistry(string fileNameOrExtension)
        {
            #pragma warning disable
            string mimeType = "application/octet-stream";
            string ext = (fileNameOrExtension.Contains(".")) ? System.IO.Path.GetExtension(fileNameOrExtension).ToLower() : "." + fileNameOrExtension;
            #pragma warning disable 1416
            Microsoft.Win32.RegistryKey? regKey = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(ext);
            if (regKey != null && regKey.GetValue("Content Type") != null) mimeType = regKey.GetValue("Content Type").ToString();
            return mimeType;
        }

        // (2026-11-22) The API keeps its own records in the same bucket under "database/<table>/<key>.dat" (no user
        // prefix): BBPDrive access tokens, the old encrypted BBPDrive private keys, usage, etc. These public routes take
        // the first path segment as a pubkey PREFIX (short URLs for users), so without this check
        // Drive/database/accesstoken_owner/<pubkey>.dat or Drive/GetDirectory/database/... served them to anyone.
        private static bool IsInternalPath(string sKey)
        {
            string s = (sKey ?? String.Empty).Replace("\\", "/");
            while (s.Contains("//")) s = s.Replace("//", "/");
            s = s.TrimStart('/');
            int i = s.IndexOf('/');
            string sFirst = i < 0 ? s : s.Substring(0, i);
            return String.Equals(sFirst.Trim(), "database", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<IActionResult> ReturnTheFile(string sSourceKey)
        {
            if (IsInternalPath(sSourceKey))
            {
                BMSCommon.Common.Log("BBPDRIVE::BLOCKED_INTERNAL::" + sSourceKey + " from " + BBP.CORE.API.Utilities.ClientIp.Get(HttpContext));
                return NotFound();
            }
            Stream s = await BBPAPI.StorjIO.StorjDownloadStream(sSourceKey);
            string[] vExt = sSourceKey.Split(".");
            string sExt = vExt[vExt.Length - 1];
            string sMimeType = GetMimeTypeByWindowsRegistry(sExt);
            BMSCommon.Common.Log("BBPDRIVE::RETURNTHEFILE::" + sSourceKey + " from " + BBP.CORE.API.Utilities.ClientIp.Describe(HttpContext));
            return File(s, sMimeType, enableRangeProcessing: true);
        }

        private async Task<IActionResult> GetDirectoryContents(string sPubKey, string sPath)
        {
            if (IsInternalPath(sPath))
            {
                BMSCommon.Common.Log("BBPDRIVE::BLOCKED_INTERNAL_DIR::" + sPath + " from " + BBP.CORE.API.Utilities.ClientIp.Get(HttpContext));
                return NotFound();
            }
            var o = await StorjIO.StorjGetObjects("bbp0", sPath, true);
            string sHTML = "<html><table border=1><tr><tr><th colspan=2><img src='https://forum.biblepay.org/180180.png' width=50 height=50 ></img>&nbsp;Biblepay Decentralized File System</th></tr><tr><th>File<th>Size</tr>";
            for (int i = 0; i < o.Items.Count; i++)
            {
                var item = o.Items[i];
                string sTarg = "https://api.biblepay.org/Drive/" + item.Key;
                string sKey = item.Key;
                sKey = sKey.Replace(sPubKey + "/", "");
                string sAnchor = "<a href='" + sTarg + "'>" + sKey + "</a>";
                string sRow = "<tr><td>" + sAnchor + "<td>" + item.SystemMetadata.ContentLength.ToString() + "</tr>";
                sHTML += sRow;
            }
            sHTML += "</table></html>";
            ContentResult cr = new ContentResult();
            cr.Content = sHTML;
            cr.ContentType = "text/html";
            BMSCommon.Common.Log("GetDirectoryContents::" + sPath + " from " + BBP.CORE.API.Utilities.ClientIp.Get(HttpContext));

            return cr;
        }


        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 3600)]
        [Route("Drive/GetDirectory/{BBPPubKey}/{Folder1}/{Folder2}/{Folder3}")]
        public async Task<IActionResult> BBPDriveGetDirectory(string BBPPubKey, string Folder1, string Folder2, string Folder3)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/" + Folder2 + "/" + Folder3 + "/";
            return await GetDirectoryContents(BBPPubKey, sSourceKey);
        }

        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 3600)]
        [Route("Drive/GetDirectory/{BBPPubKey}/{Folder1}/{Folder2}")]
        public async Task<IActionResult> BBPDriveGetDirectory(string BBPPubKey, string Folder1, string Folder2)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/" + Folder2 + "/";
            return await GetDirectoryContents(BBPPubKey, sSourceKey);
        }

        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 3600)]
        [Route("Drive/GetDirectory/{BBPPubKey}/{Folder1}")]
        public async Task<IActionResult> BBPDriveGetDirectory(string BBPPubKey, string Folder1)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/";
            return await GetDirectoryContents(BBPPubKey, sSourceKey);
        }


        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 259200)]
        [Route("Drive/{BBPPubKey}/{FileName}")]
        public async Task<IActionResult> BBPDrive(string BBPPubKey, string FileName)
        {
            string sSourceKey = BBPPubKey + "/" + FileName;
            return await ReturnTheFile(sSourceKey);
        }

        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 259200)]
        [Route("Drive/{BBPPubKey}/{Folder1}/{FileName}")]
        public async Task<IActionResult> BBPDrive(string BBPPubKey, string Folder1, string FileName)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/" + FileName;
            return await ReturnTheFile(sSourceKey);
        }

        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 259200)]
        [Route("Drive/{BBPPubKey}/{Folder1}/{Folder2}/{FileName}")]
        public async Task<IActionResult> BBPDrive(string BBPPubKey, string Folder1, string Folder2, string FileName)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/" + Folder2 + "/" + FileName;
            return await ReturnTheFile(sSourceKey);
        }

        [HttpGet]
        [Microsoft.AspNetCore.Mvc.ResponseCache(Duration = 259200)]
        [Route("Drive/{BBPPubKey}/{Folder1}/{Folder2}/{Folder3}/{FileName}")]
        public async Task<IActionResult> BBPDrive(string BBPPubKey, string Folder1, string Folder2, string Folder3, string FileName)
        {
            string sSourceKey = BBPPubKey + "/" + Folder1 + "/" + Folder2 + "/" + Folder3 + "/" + FileName;
            return await ReturnTheFile(sSourceKey);
        }
}


