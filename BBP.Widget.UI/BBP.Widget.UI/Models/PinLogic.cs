using BBP.WIDGET.UI.BL;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using static System.Net.WebRequestMethods;

namespace BBP.WIDGET.UI.Models
{
    public class FreshUpload
    {
        public static bool IsAllowableExtension(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            if (ext.Length < 1) return false;
            ext = ext.Substring(1, ext.Length - 1).ToLower();
            string allowed = "jpg;jpeg;gif;bmp;png;mp4";
            string[] vallowed = allowed.Split(";");
            for (int i = 0; i < vallowed.Length; i++)
            {
                if (vallowed[i] == ext)
                    return true;
            }
            return false;
        }

        public bool NotAllowed { get; set; } = false;
        public string BareFileName { get; set; }
        public string FullFileName { get; set; }
        public FileInfo Info { get; set; }
        public string TempFileName { get; set; }
        public string FullDiskFileName { get; set; }
        public string StorjDestinationFull { get; set; } = String.Empty;
        public string AssetURLFull { get; set; } = String.Empty;
        public string StorjDestination { get; set; }
        public string URL { get; set; } = String.Empty;
        public string Error { get; set; } = String.Empty;

        private FileInfo CopyUploadedFileToHostedFolder(HttpPostedFile h)
        {
            string sFile = String.Empty;
            using (var inputStream = h.InputStream)
            {
                sFile = System.IO.Path.Combine(Wisej.Web.Application.MapPath("UploadedFiles"), h.FileName);
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(sFile));
                using (var outputStream = System.IO.File.Create(sFile))
                {
                        inputStream.CopyTo(outputStream);
                }
                FileInfo fi = new FileInfo(sFile);
                return fi;
            }
            return null;           
        }

        public static string GetImageEncodedURLDecision(string sURL)
        {
            if (sURL.StartsWith("/UploadedFiles"))
            {
                return sURL;
            }
            else
            {
                return GetImageEncodedURL(sURL);
            }
        }

        public static string GetImageEncodedURL(string sURL)
        {
            sURL = sURL.ToStr();
            string sURLLow = MyGlobals.sCDNAPI + HexadecimalEncoding.StringToHex(sURL);
            return sURLLow;
        }

        public static string GetExtension(string URL)
        {

            string[] vURL = URL.Split(".");
            if (vURL.Length > 0)
            {
                string sExt = vURL[vURL.Length - 1];
                return "." + sExt;
            }
            else
            {
                return ".dat";
            }
        }

        public static string GetImageEncodedFileName(string URL)
        {
            string sFolder = "c:\\temp\\wells";
            if (!System.IO.Directory.Exists(sFolder))
            {
                System.IO.Directory.CreateDirectory(sFolder);
            }
            string sExt = GetExtension(URL);
            string sURLLow = HexadecimalEncoding.StringToHex(URL) + sExt;
            string sFull = Path.Combine(sFolder, sURLLow);
            return sFull;
        }

        public static string GetImageEncodedFileNameCache(string URL)
        {
            string sFolder1 = System.IO.Path.Combine(Wisej.Web.Application.MapPath("UploadedFiles"), "Cache");
            if (!System.IO.Directory.Exists(sFolder1))
            {
                System.IO.Directory.CreateDirectory(sFolder1);
            }
            string sExt = GetExtension(URL);
            string sURLLow = HexadecimalEncoding.StringToHex(URL) + sExt;
            string sFull = Path.Combine(sFolder1, sURLLow);
            return sFull;
        }



        public FreshUpload(HttpPostedFile h)
        {
            Info = CopyUploadedFileToHostedFolder(h);
            BareFileName = Info.Name;
            FullFileName = Info.FullName;
            bool fAllowed = IsAllowableExtension(Info.FullName);
            Info = new FileInfo(FullFileName);
            TempFileName = Guid.NewGuid().ToString() + Info.Extension;
            FullDiskFileName = Path.Combine(Path.GetTempPath(), TempFileName);
            StorjDestination = "upload/photos/" + TempFileName;
        }

        public async Task<Pin> Upload2()
        {
            Pin p = new Pin();
            string sFDPvKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");
            p = await BBPAPI.Utilities.PinLogic.StoreFileWithPrivKeyAsync(AppSession.User, Info.FullName, StorjDestination, sFDPvKey);
            this.StorjDestinationFull = p.URL;
            this.AssetURLFull = GetImageEncodedURL(p.URL);
            return p;

        }

        /*
        public void UploadToStorj()
        {
            UploadFileObject ufo = new UploadFileObject();
            ufo.SourceFilePath = FullDiskFileName;
            ufo.StorjDestinationPath = StorjDestination;
            ufo.OverriddenBBPPrivateKey = "";// HttpContext.GetCurrentUser().BBPPriveyainNet;
            UploadFileResult ufoOut = BBPAPI.Interface.PinLogic.UploadFile(ufo).Result;
            URL = ufoOut.URL;
            Error = ufoOut.Error;
        }
        */


    }
}

