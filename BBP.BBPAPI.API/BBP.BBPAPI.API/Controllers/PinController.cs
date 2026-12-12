using BBP.CORE.API.Internal;
using BBP.CORE.API.Service;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Reflection;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BMSCommon.Encryption;
using static BMSShared.GenericTypeManipulation;

namespace bbp.core.api.Controllers;

[ApiController]
public class PinController 
{
    public PinController()
    {
    }

    // Publishes THIS running API build as the "bbp.core.api" extension so other temples can upgrade from it.
    // Requires SECRET_PIN, sent the same way as SaveExtension1: body header = ExtensionObject JSON with "password" set.
    // (Body header rather than a query-string arg so the PIN never lands in IIS / proxy logs.)
    // The PIN is checked BEFORE anything is zipped or uploaded.
    // (api/Deploy/TestUpgrade, which launched the retired BBPAPIUpgrader.exe, was removed 2026-11-19.)
    [RequireUser]
    [HttpPost]
    [Route("api/Deploy/DeployAPI")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> DeployAPI([FromHeader] string body)
    {
        ExtensionObject? req = Newtonsoft.Json.JsonConvert.DeserializeObject<ExtensionObject>(body ?? String.Empty);
        if (req == null || !VideoController.IsSecretPin(req.password))
        {
            throw new Exception("401");
        }
        bool f1 = await clsDeploy.DeployModule("bbp.core.api", req.password);
        return f1.ToString();
    }

    // BBPDrive: issues Storj read/write access for the caller's OWN key prefix.
    // The request must be signed with that key, and the key pair in the body must match it.
    [RequireKeySignature]
    [HttpPost]
    [Route("api/storjio/GetRWMacaroon")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<BBPKeyPair> GetRWMacaroon([FromHeader] string body, [FromHeader(Name = "x-bbp-pubkey")] string? signedPubKey)
    {
        BBPKeyPair? bpk = Newtonsoft.Json.JsonConvert.DeserializeObject<BBPKeyPair>(body);
        if (bpk == null) throw new Exception("?kp");
        string sDerived = ERCUtilities.GetPubKeyFromPrivKey(false, bpk.PrivKey ?? String.Empty);
        if (String.IsNullOrEmpty(signedPubKey) || sDerived != signedPubKey || bpk.PubKey != signedPubKey)
        {
            throw new Exception("401");   // key pair doesn't belong to the signer
        }
        bpk.Access = await StorjIO.UplinkWriteAccessCreate(bpk);
        return bpk;
    }


    // api/pin/TestUpload removed 2026-11-22: it let any signed-in user trigger CloudFlare.ChangeARecord() (a live DNS
    // change). The CloudFlare code is kept for possible future DNS automation.

    [RequireUser]
    [HttpPost]
    [Route("api/pin/GetPinsByHash")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Pin> GetPinsByHash([FromHeader] string body)
    {
        HashPath v = Des<HashPath>(body);
        List<Pin> f1 = PinLogic.GetPinsByHash(v.Hash, v.Path);
        return f1;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/pin/GetPinsByUserId")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Pin> GetPinsByUserId([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        // Only the signed-in user's own pins (the user id in the body is ignored).
        List<Pin> f1 = PinLogic.GetPinsByUserID(SessionTokens.CallerId(sTok));
        return f1;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/pin/DbSavePin")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> DbSavePin([FromHeader] string body, [FromHeader(Name = "x-user-id")] string sTok)
    {
        Pin v = Des<Pin>(body);
        v.UserID = SessionTokens.CallerId(sTok);   // owner is the signed-in user, not the body
        bool f1 = await PinLogic.DbSavePin(v);
        return Ser(f1);
    }

    [RequireUser]
    [HttpPost]
    [Route("api/pin/UploadFileRetired")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> UploadFileRetired([FromHeader] string body)
    {
        UploadFileObject v = Des<UploadFileObject>(body);
        string sTempPath = System.IO.Path.GetTempPath();
        string sTempFN = System.Guid.NewGuid().ToString() + ".dat";
        string sFullPath = Path.Combine(sTempPath, sTempFN);
        System.IO.File.WriteAllBytes(sFullPath, v.FileBytes);
        string url = await StorjIO.StorjUpload(sFullPath, v.StorjDestinationPath, v.OverriddenBBPPrivateKey);
        UploadFileResult r1 = new UploadFileResult();
        r1.URL = url;
        if (System.IO.File.Exists(sFullPath))
        {
            System.IO.File.Delete(sFullPath);
        }
        return Ser(r1);
    }

    [RequireUser]
    [Route("api/pin/getnft/{filename}")]
    [HttpGet]
    [ResponseCache(Duration = 86400 * 7, Location = ResponseCacheLocation.Any, NoStore = false)]

    public async Task<IActionResult> getnft(string filename)
    {
        string sFileName = "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM/nft/" + filename;
        string sNFT = HexadecimalEncoding.StringToHex(sFileName);
        return await getdata(sNFT);
	}


    [RequireUser]
    [Route("api/getpng/{filename}")]
	[HttpGet]
	[ResponseCache(Duration = 86400 * 7, Location = ResponseCacheLocation.Any, NoStore = false)]

	public async Task<IActionResult> getpng(string filename)
	{
		// Use storj 
		string sFileName = "BFjZ9eMmjCNZCBrtvBZSYqxvwhSPwxLBCT/png/" + filename;
		string sNFT = HexadecimalEncoding.StringToHex(sFileName);
		return await getdata(sNFT);
	}

    // Anonymous because picture box calls this with no user. (See NFT View, and Profile Avatar - View).
    // Per-IP limit (bms.conf "pinlimitperminute", default 300/min; see Internal/ClientIp.cs).
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(BBP.CORE.API.Utilities.DriveRateLimit.PinPolicyName)]
    [Route("api/pin/getdata/{filename}")]
    [HttpGet]
	[ResponseCache(Duration = 86400*7, Location = ResponseCacheLocation.Any, NoStore = false)]

	public async Task<IActionResult> getdata(string filename)
    {
        // Use storj instead
        string sourcepath = Encryption.FromHexString(filename);
		string sTempDir = System.IO.Path.GetTempPath();
		string sTempFN = Encryption.GetSha256HashI(sourcepath) + ".dat";
        string sTP = Path.Combine(sTempDir, sTempFN);
		FileInfo fi = new System.IO.FileInfo(sTP);
        if (fi.Exists == false)
        {
            bool fSucc = await StorjIO.StorjDownloadLg(sourcepath, sTP);
        }
		fi = new System.IO.FileInfo(sTP);
        if (fi.Exists)
        {
            string sMime = Utils.GetMimeType(sourcepath);
            var stream = new FileStream(sTP, FileMode.Open, FileAccess.Read);
            return new InlineFileStreamResult(stream, sMime)
            {
                FileDownloadName = filename
            };
        }
        else
        {
            throw new Exception("??file");
        }
	}


    // Upload into the uploader's own folder. WIDGET.UI calls it with a session; desktop tools (BBPDrive,
    // module publishing) sign the request with the same key they upload with.
    [RequireUserOrKey]
    [Route("api/pin/bbpingress")]
    [HttpPost]
    [RequestSizeLimit(455000000)]
    [RequestFormLimits(MultipartBodyLengthLimit = Int32.MaxValue)]
    public async Task<string> Index(List<IFormFile> file, [FromHeader] string key, [FromHeader] string url,
        [FromHeader(Name = "x-bbp-pubkey")] string? signedPubKey)
    {
        UnchainedReply u = new UnchainedReply();
        try
        {
            double nBal = 0;
            string sDestinationURL = string.Empty;
            string sSaveURL = String.Empty;
            string sDestFolder = String.Empty;
            string sPubKey = ERCUtilities.GetPubKeyFromPrivKey(false,key);
            if (!String.IsNullOrEmpty(signedPubKey) && sPubKey != signedPubKey)
            {
                throw new Exception("Upload key does not match the request signature.");
            }
            sDestinationURL = sPubKey + "/" + url;
            if (url == String.Empty)
            {
                throw new Exception("Header [url] is empty.");
            }

            string sTempDir = System.IO.Path.GetTempPath();
            string sTempFN = Guid.NewGuid().ToString() + ".dat";
            string sFullDest = Path.Combine(sTempDir, sTempFN);
            if (sFullDest.Contains("..") || sDestinationURL.Contains(".."))
            {
                throw new Exception("IO Corruption error 03232022::" + sFullDest + "::" + sDestinationURL);
            }

            // Uploads into ingress
            if (file.Count == 0)
            {
                u.Error = "You must post a file.";
                u.Result = -1;
                u.URL = String.Empty;
                string sJson = Newtonsoft.Json.JsonConvert.SerializeObject(u);
                return Ser(u);
            }

            var postedFile = file[0];
            // (Never log "key": it is the uploader's private key.)
            BMSCommon.Common.Log("Ingress::PubKey = " + sPubKey + ",URL = " + sDestinationURL + ", DestFiles=" + sFullDest);

            // Write the temp file to the temp dir
            using (var stream = new FileStream(sFullDest, System.IO.FileMode.Create))
            {
                await postedFile.CopyToAsync(stream);
            }

            System.IO.FileInfo fi = new FileInfo(sFullDest);
            BMSCommon.Common.Log("BBPIngress_2::Writing " + sFullDest + ", sz = " + fi.Length.ToString());
            if (fi.Length > 0)
            {
                // Store the file in Storj:
                UploadFileObject ufo = new UploadFileObject();
                ufo.SourceFilePath = sFullDest;
                ufo.StorjDestinationPath = sDestinationURL;
                ufo.OverriddenBBPPrivateKey = key;
                string sURLResult = await StorjIO.StorjUpload(ufo.SourceFilePath, ufo.StorjDestinationPath, key);
                u.URL = sURLResult;
            }
            u.version = 1.4;
            return Ser(u);
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("BBPIngress:Bad file post error::" + ex.Message);
            u.Error = "Ingress::BadFileError::" + ex.Message;
            return Ser(u);
        }
    }


    private bool ExecuteAction(string sAction, string sFullPath)
    {
        BMSCommon.Common.Log("Executing " + sAction);
        if (sAction == "UPGRADE_API")
        {
            // unzip it into the api directory; then the user has to restart the api
            string sDestDir = "/bbpcoreapi/publish/";
            System.IO.File.Copy(sFullPath, Path.Combine(sDestDir, "bbpcoreapi.zip"),true);
            BMSCommon.Common.Log("Done unzipping");
        }
        else if (sAction == "UPGRADE_WEB")
        {
			// unzip it into the api directory; then the user has to restart the api
			string sDestDir = "/bmsweb/publish/";
			System.IO.File.Copy(sFullPath, Path.Combine(sDestDir, "bmsweb.zip"),true);
			BMSCommon.Common.Log("Done unzipping");
		}
		return true;
	}
}
