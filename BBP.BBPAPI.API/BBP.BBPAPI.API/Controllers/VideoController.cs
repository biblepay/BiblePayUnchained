using BBP.CORE.API.Database;
using BBP.CORE.API.Service;
using BBP.CORE.API.Utilities;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using Models;
using static BBP.CORE.API.Internal.BaseApiController;
using static BBP.CORE.API.Internal.MoreExtensions2;
using static BBP.CORE.API.Internal.Utils;
using static BBPAPI.DB;
using static BMSCommon.Encryption;
using static BMSCommon.Model.BitcoinSyncModel;

namespace bbp.core.api.Controllers;

[ApiController]
public class VideoController 
{
    public VideoController()
    {
    }



    [RequireUser]
    [HttpGet]
    [Route("api/video/AExternalVideo")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> AExternalVideo([FromHeader] string body)
    {
        // Call out to youtube-dl, conforming to creative commons, get new video and convert to video2 object.
        Video3 v = new Video3();

        v.id = "Zt_HPic3_Sk";

		bool f1 = await VideoUtils.GetExternalVideo(v.id);
		bool f2 = await VideoUtils.GetVideoCover(v.id);

		string sPath = "c:\\code\\YouTube\\Video";
		YouTubeInfoFile ytif = new YouTubeInfoFile();
		ytif.id = v.id;
		v.cover = v.id + ".jpg";

		string sFullPath = Path.Combine(sPath, v.id + ".info.json");
		string sData = System.IO.File.ReadAllText(sFullPath);

		YouTubeInfoFile? utv = new YouTubeInfoFile();
		utv = Newtonsoft.Json.JsonConvert.DeserializeObject<YouTubeInfoFile>(sData);
		string sDescPath = Path.Combine(sPath, v.id + ".description");
		v.description = System.IO.File.ReadAllText(sDescPath);
		if (utv == null) return "NONE";
		v.title = utv.title;
		string sTranscriptPath = v.id + ".en.vtt";
		v.id = ytif.id;
		v.UserID = "3195abdb-f7b5-4e53-9263-6a2fbcef94fd";
		v.BatchID = "Rob_03052025";
        string sMP4Path = v.id + ".mp4";
		string sFullMP4Path = Path.Combine(sPath, sMP4Path);
		string sDest = "/video/" + sMP4Path;
		string sTranscriptDest = "/video/" + sTranscriptPath;
		string sFullTranscriptPath = Path.Combine(sPath, sTranscriptPath);

		v.url = await StorjIO.StorjUpload(sFullMP4Path, sDest, "_INTERNAL_");
		// upload the transcript file
		v.transcriptfile = await StorjIO.StorjUpload(sFullTranscriptPath, sTranscriptDest, "_INTERNAL_");
		// upload the cover
		string sCoverPath = Path.Combine(sPath, v.id + ".jpg");
		string sCoverDest = "/video/" + v.id + ".jpg";
		v.cover = sCoverDest;
		string sFullCoverPath = Path.Combine(sPath, sCoverPath);

        v.cover = await StorjIO.StorjUpload(sFullCoverPath, sCoverDest, "_INTERNAL_");

        List<Video3> l = new List<Video3>();
		l.Add(v);
        List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<Video3>(l);
		DACResult dac1 = await CoreController.InsertChainObjectsInternal(co01);

        List<Video3> l2 = QuorumUtils.GetDatabaseObjects<Video3>("Video3");

        return "1";

    }


    [RequireAdmin]   // admin content (2026-11-20); only the retired BMS.WEB admin pages called it
    [HttpPost]
    [Route("api/video/SaveVideo")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<string> SaveVideo([FromHeader] string body)
    {
        Video3 v = Des<Video3>(body);
        bool f1 = await BBPAPI.DB.OperationProcs.SaveVideo(v);
        return Ser(f1);
    }


    [RequireUser]
    [HttpPost]
    [Route("api/video/GetVideos")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<Video3> GetVideos([FromHeader] string body)
    {
        GetBusinessObject bo = Des<GetBusinessObject>(body);
        List<Video3> f1 = BBPAPI.DB.OperationProcs.GetVideos(bo.TestNet, bo.ParentID);
		return f1;
    }

    [RequireUser]
    [HttpPost]
    [Route("api/video/GetVideosExt")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public List<YouTubeVideoEmbed> GetVideosExt([FromHeader] string body)
    {
        GetBusinessObject bo = Des<GetBusinessObject>(body);
        List<YouTubeVideoEmbed> f1 = BBPAPI.DB.OperationProcs.GetVideosExt(bo.TestNet, bo.ParentID);
        return f1;
    }


    // Publishing a desktop module. Callers: the API's own clsDeploy (in-process), WIDGET.UI sessions, or a
    // publish tool that signs the request with the FOUNDATION key. The PIN is always required as well.
    [RequireUserOrKey]
    [HttpPost]
    [Route("api/video/SaveExtension1")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<bool> SaveExtension1([FromHeader] string body, [FromHeader(Name = "x-bbp-pubkey")] string? signedPubKey = null)
    {
        ExtensionObject bo = Des<ExtensionObject>(body);
        if (!IsSecretPin(bo.password))
        {
            throw new Exception("401");
        }
        if (!String.IsNullOrEmpty(signedPubKey))
        {
            string sFoundationPub = ERCUtilities.GetPubKeyFromPrivKey(false, BMSCommon.Common.GetConfigKeyValue("foundationprivkey"));
            if (String.IsNullOrEmpty(sFoundationPub) || signedPubKey != sFoundationPub)
            {
                throw new Exception("401");   // only the foundation key may publish modules
            }
        }
        // The PIN only authorizes this save; never store it (extension records are publicly readable).
        bo.password = String.Empty;
        bo.Pin = String.Empty;

        bool f = await QuorumUtils.StoreDataByType3<ExtensionObject>(bo);
        return f;
    }

    // True only if bms.conf SECRET_PIN is set AND matches. (Before this, a missing SECRET_PIN made an empty
    // password match.) Fixed-time compare so the PIN can't be guessed byte by byte from response timing.
    internal static bool IsSecretPin(string? sCandidate)
    {
        string sPin = BMSCommon.Common.GetConfigKeyValue("SECRET_PIN") ?? String.Empty;
        if (String.IsNullOrEmpty(sPin) || String.IsNullOrEmpty(sCandidate)) return false;
        byte[] a = System.Text.Encoding.UTF8.GetBytes(sPin);
        byte[] b = System.Text.Encoding.UTF8.GetBytes(sCandidate);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(a, b);
    }

    // Public copy of an extension record for the desktop updaters: everything except the secrets.
    // (Records saved before 2026-11-18 still hold SECRET_PIN in "password".)
    private static ExtensionObject PublicExtension(ExtensionObject a)
    {
        return new ExtensionObject
        {
            id = a.id,
            Added = a.Added,
            ZipBytes = a.ZipBytes,
            Name = a.Name,
            Version = a.Version,
            Hash = a.Hash,
            URL = a.URL,
            password = String.Empty,
            Pin = String.Empty
        };
    }



    // PutExtension removed 2026-11-22: it was static, so never routed; SaveExtension1 is the live upload path.


    // Intentionally unauthenticated: the desktop tools' updaters call this without a WIDGET.UI session.
    // Returns only public fields (no password / Pin).
    [HttpPost]
	[Route("api/video/GetExtension")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public ExtensionObject? GetExtension([FromHeader] string body)
	{
		ExtensionObject bo = Des<ExtensionObject>(body);
        List<ExtensionObject> l = OperationProcs.RetrieveExtensions();
		l = l.Where(a => a.id == bo.id && a.Name != "DELETED").ToList();
		if (l.Count < 1)
		{
			return null;
		}
		else
		{
			return PublicExtension(l[0]);
		}
	}


    // Intentionally unauthenticated (desktop updaters). Returns only public fields (no password / Pin).
    [HttpPost]
	[Route("api/video/GetExtensions")]
	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public List<ExtensionObject> GetExtensions([FromHeader] string body)
	{
        List<ExtensionObject> l = OperationProcs.RetrieveExtensions();
        // "DELETED" = removed via TestController (the chain db only supports edits, not deletes).
        List<ExtensionObject> lNew = l.Where(a => a.Name != "DELETED" && a.Name != "BBPRDP"
            && a.Name != "ThinkOrSwimMediator" && a.Name != "PortfolioBuilder" && a.Name != "bbp.core.api" && a.Name != "BBPEDrive")
            .Select(PublicExtension).ToList();

        return lNew;
	}


    // Video/TestVideoList removed 2026-11-22: a test hook that let any signed-in user start a 500-video YouTube sync.


    [RequireUser]
    [HttpPost]
    [Route("api/video/GetRumbleVideos")]
    public async Task<string> GetRumbleVideos([FromHeader] string body)
    {
        Searcher s = Des<Searcher>(body);
        List<RumbleVideo> l = VideoProcs.GetVideos(s);
        return SerHex(l);
    }


}
