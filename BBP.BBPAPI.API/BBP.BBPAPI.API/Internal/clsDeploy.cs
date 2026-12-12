using bbp.core.api.Controllers;
using BMSCommon;
using BMSCommon.Model;
using System.Net.Http.Headers;
using System.Reflection;
using static BBP.CORE.API.Internal.MoreExtensions2;

namespace BBP.CORE.API.Internal
{
    internal class clsDeploy
    {

        public static string ToStr3(string? o)
        {
            if (o == null) return "";
            return o.ToString();
        }

        //public static double nVersion = 3.1;
        public static bool IsWindows()
        {
            bool fUnix = Environment.OSVersion.Platform == PlatformID.Unix || Environment.OSVersion.Platform == PlatformID.MacOSX;
            return !fUnix;
        }

        private static bool IsLinuxOrMac()
        {
            bool fMac = (Environment.OSVersion.Platform == PlatformID.Unix ||
                    Environment.OSVersion.Platform == PlatformID.MacOSX);
            return fMac;
        }
        private static string GetLinuxHomePath()
        {
            string? sLinuxPath = Environment.GetEnvironmentVariable("HOME");
            return ToStr3(sLinuxPath);
        }

        public static string GetWinHomePath()
        {
            string? sWinPath = Environment.ExpandEnvironmentVariables("%HOMEDRIVE%%HOMEPATH%");
            return sWinPath.ToStr();
        }
        public static string GetHomePath()
        {
            string homePathLinux = IsLinuxOrMac() ? GetLinuxHomePath() : GetWinHomePath();
            homePathLinux += "/biblepay";
            string homePathWin = Environment.ExpandEnvironmentVariables("%APPDATA%") + "\\BiblePay\\BMS";
            homePathWin = "c:\\inetpub\\wwwroot\\bms";
            if (!System.IO.Directory.Exists(homePathWin))
            {
                System.IO.Directory.CreateDirectory(homePathWin);
            }
            return IsWindows() ? homePathWin : homePathLinux;
        }

        public async static Task<UnchainedReply> UploadFileToSanc(string sCDN, string sAPIKey, string sFilePath, string sURL)
        {
            UnchainedReply ur = new UnchainedReply();
            try
            {
                string sEP = sCDN + "pin/bbpingress";
                if (String.IsNullOrEmpty(sAPIKey))
                {
                    sAPIKey = "123";
                }
                HttpContent bytesContent = new ByteArrayContent(System.IO.File.ReadAllBytes(sFilePath));
                using (var httpClient = new System.Net.Http.HttpClient())
                {
                    using (var request = new HttpRequestMessage(new HttpMethod("POST"), sEP))
                    {
                        httpClient.Timeout = new System.TimeSpan(0, 60, 00);
                        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Key", sAPIKey);
                        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("url", sURL);
                        var multipartContent = new MultipartFormDataContent("Upload----" + DateTime.Now.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        multipartContent.Add(bytesContent, "file", System.IO.Path.GetFileName(sFilePath));
                        request.Content = multipartContent;
                        // the following line is not good, but OK for debugging:
                        var oInitialResponse = await httpClient.PostAsync(sEP, multipartContent);
                        string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();

                        string? sOut = Newtonsoft.Json.JsonConvert.DeserializeObject<string>(sJsonResponse);
                        if (sOut == null) throw new Exception("sOut??");
                        ur = Des<UnchainedReply>(sOut);
                        return ur;
                    }
                }
            }
            catch (Exception ex)
            {
                ur.Error = ex.Message;
                return ur;
            }
        }

        public static string GetBaseURL()
        {
            string BaseURL = String.Empty;


            bool fDebugging = System.Diagnostics.Debugger.IsAttached;


            if (fDebugging)
            {
                BaseURL = "http://127.0.0.1:9000/api/";
            }
            else
            {
                BaseURL = "https://api.biblepay.org/api/";
            }
            return BaseURL;
        }


        public static async Task<UploadFileResult> UploadFileWithKey(UploadFileObject u)
        {
            UnchainedReply ur = await UploadFileToSanc( GetBaseURL(),
                u.OverriddenBBPPrivateKey, u.SourceFilePath, u.StorjDestinationPath);
            UploadFileResult ur1 = new UploadFileResult();
            ur1.URL = ur.URL;
            ur1.Error = ur.Error;
            return ur1;
        }

        private static async Task<string> PushUpgradeFile(string sZipPath, string sStorjPath)
        {
            UploadFileObject ufo = new UploadFileObject();
            ufo.SourceFilePath = sZipPath;
            ufo.StorjDestinationPath = sStorjPath;
            string sKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");
            ufo.OverriddenBBPPrivateKey = sKey;
            ufo.User = null;
            string sJson = Newtonsoft.Json.JsonConvert.SerializeObject(ufo);
            //PinController p = new PinController();
            //UploadFileResult ufoOut = await p.UploadFileRetired
            UploadFileResult ufoOut = await UploadFileWithKey(ufo);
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
        public static async Task<bool> DeployModule(string sModuleName, string sPassword)
        {
            try
            {

                string assemblyPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "\\";
                string sDestFile = Path.Combine(GetPath(sModuleName), sModuleName + ".zip");
                if (System.IO.File.Exists(sDestFile))
                {
                    System.IO.File.Delete(sDestFile);
                }
                System.IO.Compression.ZipFile.CreateFromDirectory(assemblyPath, sDestFile);
                ExtensionObject e = new ExtensionObject();
                e.password = sPassword;
                e.Version = BiblePay.BMS.StartupConfig.LOCAL_VERSION;
                e.Name = sModuleName;
                e.Added = DateTime.Now;
                e.id = sModuleName;
                e.Hash = BMSCommon.Common.GetShaOfFile(sDestFile);
                string sStorjPath = sModuleName + "_" + e.Hash + ".zip";
                string sURL = await PushUpgradeFile(sDestFile, sStorjPath);
                e.URL = sURL;

                VideoController v0 = new VideoController();
                string sJson = Newtonsoft.Json.JsonConvert.SerializeObject(e);
                bool f1 = await v0.SaveExtension1(sJson);


                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
