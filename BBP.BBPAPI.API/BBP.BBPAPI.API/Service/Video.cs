using bbp.core.api.Controllers;
using BBP.CORE.API.Database;
using BBP.CORE.API.Models.YouTube;
using BBP.CORE.API.Utilities;
using BBPAPI;
using BMSCommon.Model;
using Microsoft.AspNetCore.Components.Forms;
using System;
using System.Diagnostics;
using uplink.NET.Models;
using static BMSCommon.Model.BitcoinSyncModel;

namespace BBP.CORE.API.Service
{
    public class VideoUtils
    {

        public static async Task<bool> SyncUnsyncedSearchTerms()
        {
            try
            {
                YouTubeVideo ytv = new YouTubeVideo();
                Sidechain.CreateView(ytv);
                YouTubeQueue ytq = new YouTubeQueue();
                Sidechain.CreateView(ytq);
                List<YouTubeQueue> lQueue = QuorumUtils.GetDatabaseObjects<YouTubeQueue>("YouTubeQueue");
                lQueue = lQueue.Where(a => a.processed == 0).ToList();
                for (int i = 0; i < lQueue.Count(); i++)
                {
                    YouTubeQueue q = lQueue[i];
                    q.processed = 1;
                    string sUpsert0 = Sidechain.ScriptUpsertObject(q);
                    Sidechain.ExecuteNonQuery(sUpsert0);
                    await SyncYouTubeSearchTerm(q.SearchTerm, q.DesiredResults, q.After);
                }
                return true;
            }
            catch(Exception)
            {
                return false;
            }
		}


        private static void DeleteOldFiles(string sPath, string Prefix)
        {
            if (Prefix.Length < 3)
            {
                return;
            }
			try
			{
				var directoryInfo = new DirectoryInfo(sPath);
			    var files = directoryInfo.GetFiles();

				foreach (var file in files)
				{
                    FileInfo fi = new FileInfo(file.FullName);
                    if (fi.Name.StartsWith(Prefix))
                    {
                        fi.Delete();
                    }
        		}
			}
			catch (Exception ex)
			{
				BMSCommon.Common.Log($"An error occurred: {ex.Message}");
			}
		}
	

        private static string msYouTubePath = "c:\\code\\YouTube\\Video";

        private static bool mbWorkingOnVideo = false;
        public static async void EndToEndGetVideo(object? oUTV)
        {
            try
            {
                #pragma warning disable
                YouTubeVideo utv0 = (YouTubeVideo)(oUTV);
				mbWorkingOnVideo = true;
                // Call out to youtube-dl, conforming to creative commons, get new video and convert to video2 object.
                Video3 v = new Video3();
                v.id = utv0.id;
                bool f1 = await VideoUtils.GetExternalVideo(v.id);
                bool f2 = await VideoUtils.GetVideoCover(v.id);
                YouTubeInfoFile ytif = new YouTubeInfoFile();
                ytif.id = v.id;
                v.cover = v.id + ".jpg";
                string sFullPath = Path.Combine(msYouTubePath, v.id + ".info.json");
                string sData = System.IO.File.ReadAllText(sFullPath);
                YouTubeInfoFile utv = new YouTubeInfoFile();
                utv = Newtonsoft.Json.JsonConvert.DeserializeObject<YouTubeInfoFile>(sData);
                string sDescPath = Path.Combine(msYouTubePath, v.id + ".description");
                v.description = System.IO.File.ReadAllText(sDescPath);
                v.title = utv.title;
                string sTranscriptPath = v.id + ".en.vtt";
                v.id = ytif.id;
                v.UserID = "3195abdb-f7b5-4e53-9263-6a2fbcef94fd";
                v.BatchID = "Rob_" + DateTime.Now.ToString("MMddYYYY");
                string sMP4Path = v.id + ".mp4";
                string sFullMP4Path = Path.Combine(msYouTubePath, sMP4Path);
                string sDest = "/video/" + sMP4Path;
                string sTranscriptDest = "/video/" + sTranscriptPath;
                string sFullTranscriptPath = Path.Combine(msYouTubePath, sTranscriptPath);
                v.url = await StorjIO.StorjUpload(sFullMP4Path, sDest, "_INTERNAL_");
                // upload the transcript file
                v.transcriptfile = await StorjIO.StorjUpload(sFullTranscriptPath, sTranscriptDest, "_INTERNAL_");
                // upload the cover
                string sCoverPath = Path.Combine(msYouTubePath, v.id + ".jpg");
                string sCoverDest = "/video/" + v.id + ".jpg";
                v.cover = sCoverDest;
                string sFullCoverPath = Path.Combine(msYouTubePath, sCoverPath);
                v.cover = await StorjIO.StorjUpload(sFullCoverPath, sCoverDest, "_INTERNAL_");
                List<Video3> l = new List<Video3>();
                l.Add(v);
                List<ChainObject> co01 = await QuorumUtils.ConvertObjectsToChainObjects<Video3>(l);
                DACResult dac1 = await CoreController.InsertChainObjectsInternal(co01);
                BMSCommon.Common.Log("EndToEndGetVideo::Processed " + sFullTranscriptPath);
                DeleteOldFiles(msYouTubePath, v.id);
                mbWorkingOnVideo = false;
            }
            catch(Exception)
            {
                mbWorkingOnVideo = false;
            }
		}

		public static async Task<bool> ProcessUnprocessedVideo()
        {
            try
            {
                if (mbWorkingOnVideo)
                {
                    return false;
                }

                await SyncUnsyncedSearchTerms();
                List<YouTubeVideo> lQueue = QuorumUtils.GetDatabaseObjects<YouTubeVideo>("YouTubeVideo");
                lQueue = lQueue.Where(a => a.processed == 0).ToList();

                for (int i = 0; i < lQueue.Count(); i++)
                {
                    YouTubeVideo q = lQueue[i];
                    q.processed = 1;
                    string sUpsert0 = Sidechain.ScriptUpsertObject(q);
                    Sidechain.ExecuteNonQuery(sUpsert0);
                    System.Threading.Thread t = new Thread(new ParameterizedThreadStart(EndToEndGetVideo));
                    t.Start(q);
                    // just do 1 to preserve server.
                    break;
                }
                return true;
            }catch(Exception ex)
            {
                BMSCommon.Common.Log("VIDEO::" + ex.StackTrace);
                return false;
            }
		}

		public static async Task<string> GetHTTPPage(string sURL)
        {
            HttpClient client = new HttpClient();

            using (HttpResponseMessage response = await client.GetAsync(sURL))
            {
                using (HttpContent content = response.Content)
                {
                    string result = await content.ReadAsStringAsync();
                    return result;
                }
            }
        }

        public static async Task<bool> SyncYouTubeSearchTermForEmbedding(string sQuery, int nMaxResults, DateTime dtAfter)
        {
            YouTubeVideoEmbed ytv = new YouTubeVideoEmbed();
            Sidechain.CreateView(ytv);
            // Order by can also be "Relevance"
            string isoAfter = dtAfter.ToString("yyyy-MM-ddTHH:mm:ssZ");
            string sYouTubeKey = BMSCommon.Common.GetConfigKeyValue("youtubekey");

            string sURL = "https://www.googleapis.com/youtube/v3/search?key=" + sYouTubeKey + "&relevanceLanguage=en&"
                + "part=snippet&q=" + sQuery + "&type=video"
                + "&publishedAfter=" + isoAfter + "&order=Relevance"
                + "&maxResults=" + nMaxResults.ToString();

            YouTubeVideos? lastUTV = null;
            int iBreakout = 0;
            while (1 == 1)
            {
                string sFullURL = sURL;
                if (lastUTV != null && lastUTV.nextPageToken.Length > 1)
                {
                    sFullURL = sURL + "&pageToken=" + lastUTV.nextPageToken;
                }
                string sData = await GetHTTPPage(sFullURL);
                lastUTV = Newtonsoft.Json.JsonConvert.DeserializeObject<YouTubeVideos>(sData);
                if (lastUTV != null)
                {
                    // insert the suggas
                    for (int i = 0; i < lastUTV.items.Count && i < nMaxResults; i++)
                    {
                        var v = lastUTV.items[i];
                        YouTubeVideoEmbed v0 = new YouTubeVideoEmbed();
                        v0.id = v.id.videoId;
                        v0.Added = DateTime.Now;
                        v0.search = sQuery;
                        v0.Description = v.snippet.description;
                        v0.Title = v.snippet.title;
                        v0.InfoBox = v.snippet.channelTitle;
                        v0.cover = v.snippet.thumbnails.medium.url;
                        string sUpsert0 = Sidechain.ScriptUpsertObject(v0);
                        bool f2 = Sidechain.ExecuteNonQuery(sUpsert0);
                        iBreakout++;
                        if (iBreakout >= nMaxResults) break;
                    }
                }
                if (lastUTV == null || lastUTV.nextPageToken == String.Empty)
                {
                    break;
                }
                iBreakout++;
                if (iBreakout > nMaxResults) break;
            }
            return true;
        }


        public static async Task<bool> SyncYouTubeSearchTerm(string sQuery, int nMaxResults, DateTime dtAfter)
        {
            string sYouTubeKey = BMSCommon.Common.GetConfigKeyValue("youtubekey");
            string isoAfter = dtAfter.ToString("yyyy-MM-ddTHH:mm:ssZ");
			string sURL = "https://www.googleapis.com/youtube/v3/search?key=" + sYouTubeKey + "&relevanceLanguage=en&videoDuration=long&"
                + "videolicense=creativeCommon&q=" + sQuery + "&type=video"
                + "&publishedAfter=" + isoAfter + "&order=viewCount"
                + "&maxResults=" + nMaxResults.ToString();

            YouTubeVideos? lastUTV = null;
            int iBreakout = 0;
            while (1 == 1)
            {
                string sFullURL = sURL;
                if (lastUTV != null && lastUTV.nextPageToken.Length > 1)
                {
                    sFullURL = sURL + "&pageToken=" + lastUTV.nextPageToken;
                }
                string sData = await GetHTTPPage(sFullURL);
                lastUTV = Newtonsoft.Json.JsonConvert.DeserializeObject<YouTubeVideos>(sData);
                if (lastUTV != null)
                {
                    // insert the suggas
                    for (int i = 0; i < lastUTV.items.Count && i < nMaxResults; i++)
                    {
                        var v = lastUTV.items[i];
                        YouTubeVideo v0 = new YouTubeVideo();
                        v0.id = v.id.videoId;
                        v0.Added = DateTime.Now;
                        v0.search = sQuery;
                        string sUpsert0 = Sidechain.ScriptUpsertObject(v0);
                        bool f2 = Sidechain.ExecuteNonQuery(sUpsert0);
                        iBreakout++;
                        if (iBreakout >= nMaxResults) break;
                    }
                }
                if (lastUTV == null || lastUTV.nextPageToken == String.Empty)
                {
                    break;
                }
                iBreakout++;
                if (iBreakout > nMaxResults) break;
            }
            return true;
        }

        //ffmpeg -ss 10 -i ImcANSwR1Mk.mp4 -qscale:v 4 -frames:v 1 ImcANS.jpg
        public static async Task<bool> GetVideoCover(string sYoutubeID)
        {
            //yt-dlp ytsearchdate500:"Trump News" --dateafter 20250306 --match-filters "license=Creative Commons Attribution license (reuse allowed)" --max-downloads 50 -f "bestideo[ext=mp4][height<=]+bestaudio[ext=mp4]/mp4" --write-description --sub-lang "en.*" --write-subs --write-auto-sub
            string sOutputDir = msYouTubePath + "\\" + sYoutubeID + ".mp4";
            string sEXEPath = "c:\\code\\youtube\\ffmpeg.exe";
            string sJpgDir = msYouTubePath + "\\" + sYoutubeID + ".jpg";
            if (System.IO.File.Exists(sJpgDir))
            {
                return true;
            }
            string sParams = "-ss 10 -i " + sOutputDir + " -qscale:v 4 -frames:v 1 " + sJpgDir;
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.CreateNoWindow = false;
            startInfo.UseShellExecute = false;
            startInfo.FileName = sEXEPath;
            startInfo.WindowStyle = ProcessWindowStyle.Normal;
            startInfo.Arguments = sParams;
            try
            {
                using (Process exeProcess = Process.Start(startInfo))
                {
                    exeProcess.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                // Log error.
                BMSCommon.Common.Log("GetExVideo::" + ex.Message);
                return false;
            }
            return true;
        }


        // Get External Video
        public static async Task<bool> GetExternalVideo(string sYoutubeID)
        {
            //yt-dlp ytsearchdate500:"Trump News" --dateafter 20250306 --match-filters "license=Creative Commons Attribution license (reuse allowed)" --max-downloads 50 -f "bestideo[ext=mp4][height<=]+bestaudio[ext=mp4]/mp4" --write-description --sub-lang "en.*" --write-subs --write-auto-sub
            string sOutputDir = msYouTubePath + "\\" + sYoutubeID + ".mp4";
            string sEXEPath = "c:\\code\\youtube\\yt-dlp.exe";
            string sParams = sYoutubeID + " -o " + sOutputDir  + " -f \"bestvideo[ext=mp4][height<=800]+bestaudio[ext=mp4]/mp4\" "
                + "--write-description --sub-lang \"en.*\" --write-subs --write-auto-sub --write-info-json";
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.CreateNoWindow = false;
            startInfo.UseShellExecute = false;
            startInfo.FileName = sEXEPath;
            startInfo.WindowStyle = ProcessWindowStyle.Normal;
            startInfo.Arguments = sParams;
            try
            {
                #pragma warning disable 8600        
                #pragma warning disable 8602
                using (Process exeProcess = Process.Start(startInfo))
                {
                    exeProcess.WaitForExit();
                }
            }
            catch(Exception ex)
            {
                // Log error.
                BMSCommon.Common.Log("GetExVideo::" + ex.Message);
                return false;
            }
            return true;
        }

        public static async Task<bool> SearchForVideos(string sSearchTerm, string sAfterDate)
        {
            //yt-dlp ytsearchdate500:"Trump News" --dateafter 20250306 --match-filters "license=Creative Commons Attribution license (reuse allowed)" --max-downloads 50 -f "bestideo[ext=mp4][height<=]+bestaudio[ext=mp4]/mp4" --write-description --sub-lang "en.*" --write-subs --write-auto-sub
            string sOutputDir = msYouTubePath + "\\{title}.mp4";
            string sEXEPath = "c:\\code\\youtube\\yt-dlp.exe";
            string sCC = "--match-filters " + "\"license=Creative Commons Attribution license (reuse allowed)\"";
            string sParams = "ytsearchdate100:\"" + sSearchTerm + "\" --dateafter " + sAfterDate + " -o " + sOutputDir + " -f \"bestvideo[ext=mp4][height<=800]+bestaudio[ext=mp4]/mp4\" "
                + "--write-description --sub-lang \"en.*\" --max-downloads 50 --write-subs --write-auto-sub --write-info-json " + sCC;

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.CreateNoWindow = false;
            startInfo.UseShellExecute = false;
            startInfo.FileName = sEXEPath;
            startInfo.WindowStyle = ProcessWindowStyle.Normal;
            startInfo.Arguments = sParams;
            try
            {
                if (startInfo == null)
                {
                    throw new Exception("?exe");
                }
                #pragma warning disable 8600
                #pragma warning disable 8602

                using (Process exeProcess = Process.Start(startInfo))
                {
                    exeProcess.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                // Log error.
                BMSCommon.Common.Log("GetExVideo::" + ex.Message);
                return false;
            }
            return true;
        }
    }
}
