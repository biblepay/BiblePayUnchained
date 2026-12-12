using bbp.core.api.Controllers;
using BBP.CORE.API.Database;
using BBP.CORE.API.Internal;
using BBP.CORE.API.Service.BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities.CryptoExchange;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Models;
using System.Diagnostics.Eventing.Reader;

namespace BBP.CORE.API.Service
{
    public static class PortfolioBuilder
    {
        // GetAltcoinBalance (XLM/XRP/DOGE/BBP) removed 2026-11-22: no callers; its DOGE path used BlockCypher (exchange 1.0).
        
        

        public static async Task<bool> ProcessForumNotifications()
        {
            try
            {
                bool fLatch = NVRAM.IsGreaterThanElapsedTime("FORUMNOTIFICATIONS", 60 * 60 * 8);
                if (!fLatch) return false;
                WebRPCController.NotifySMFUsers();
                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("ProcessPortfolioBuilder()::" + ex.Message);
                return false;
            }
        }

        public static async Task<RumbleVideo> GetVideoFromMetadata(string sData)
        {
            RumbleVideo rv = new();
            try
            {
                HttpClient client = new HttpClient();
                string sAPI = "https://wn0.rumble.com/api/Media/oembed.json?url=" + sData;
                string responseBody = await client.GetStringAsync(sAPI);
                rv = Newtonsoft.Json.JsonConvert.DeserializeObject<RumbleVideo>(responseBody);
                rv.embed = BMSCommon.Common.ExtractXML(rv.html, "embed/", "\"");
                rv.embed_URL = "https://rumble.com/embed/" + rv.embed;
                return rv;
            }
            catch (Exception ex)
            {
                return rv;
            }
        }

        public static async Task<bool> ProcessDailyStockReport()
        {
            bool fLatch = NVRAM.IsGreaterThanElapsedTime("StockReport", 60 * 60 * 24);
            if (!fLatch) return false;
            await AI.GrabRandomStockReport();
            return true;
        }

        public static async Task<bool> ProcessDailyRumbleScrape()
        {
            bool fLatch = NVRAM.IsGreaterThanElapsedTime("RumbleScrape", 60 * 60 * 24);
            
            if (!fLatch) return false;

            bool f1 = await ProcessDailyRumbleScrapeInternal("rumble", "channel/videos", "HGTV", "the war report", "");
            bool f2 = await ProcessDailyRumbleScrapeInternal("rumble", "channel/videos", "HGTV", "green", "");
            bool f3 = await ProcessDailyYouTubeScrapeInternal("youtube", "channel-videos", "declaringyourdestiny", "", "");
            bool f4 = await ProcessDailyYouTubeScrapeInternal("youtube", "channel-videos", "firepointenergy", "", "");
            bool f5 = await ProcessDailyYouTubeScrapeInternal("youtube", "channel-videos", "LordsGloryWLori", "", "");


            return f1 && f2 && f3;
        }

        public static async Task<bool> ProcessDailyRumbleScrapeInternal(string sProvider, string sURLAction, string sChannel, string Search1, string Search2)
        {
            try
            {
                List<RumbleVideo> l = new List<RumbleVideo>();

                BMSCommon.Common.Log("Processing Rumble Scrape");
                HttpClient client = new HttpClient();
                string sPass = BMSCommon.Common.GetConfigKeyValue("scrapecreators");
                client.DefaultRequestHeaders.TryAddWithoutValidation("x-api-key", sPass);
                string URL2 = "https://api.scrapecreators.com/v1/" + sProvider + "/" + sURLAction + "?handle=" + sChannel;
                string responseBody = await client.GetStringAsync(URL2);
                ScrapeCreatorRootRumble scr = Newtonsoft.Json.JsonConvert.DeserializeObject<ScrapeCreatorRootRumble>(responseBody);

                foreach (ScrapeVideo v in scr.videos)
                {
                    bool f1 = (Search1.Length == 0 || v.title.ToLower().Contains(Search1.ToLower()) == true);
                    bool f2 = (Search2.Length == 0 || (Search2.Length > 0 && v.title.ToLower().Contains(Search2.ToLower())==true));
                    bool fHit = (Search2.Length == 0 && f1) || (Search2.Length > 0 && f1 && f2);

                    if (fHit)
                    {
                        RumbleVideo rvDummy = await GetVideoFromMetadata(v.url);
                        rvDummy.description = v.channel.name;
                        rvDummy.duration = v.duration;
                        rvDummy.publishedAt = v.publishedAt;
                        rvDummy.channelName = v.channel.name;
                        rvDummy.provider = "rumble";
                        l.Add(rvDummy);
                    }
                }
                //return l;
                // Upsert these into the db.
                foreach (RumbleVideo rv in l)
                {
                    VideoProcs.UpsertVideo(rv);
                }


                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("DRSCrp()::" + ex.Message);
                return false;
            }
        }



        public static async Task<bool> ProcessDailyYouTubeScrapeInternal(string sProvider, 
            string sURLAction, string sChannel, string Search1, string Search2)
        {
            try
            {
                List<RumbleVideo> l = new List<RumbleVideo>();
                HttpClient client = new HttpClient();
                string sPass = BMSCommon.Common.GetConfigKeyValue("scrapecreators");

                client.DefaultRequestHeaders.TryAddWithoutValidation("x-api-key", sPass);
                string URL2 = "https://api.scrapecreators.com/v1/" + sProvider + "/" 
                    + sURLAction + "?handle=" + sChannel;
                string responseBody = await client.GetStringAsync(URL2);
                ScrapeCreatorRootYouTube scr = Newtonsoft.Json.JsonConvert.DeserializeObject
                    <ScrapeCreatorRootYouTube>(responseBody);

                foreach (VideoYouTube v in scr.videos)
                {
                    bool f1 = (Search1.Length == 0 || v.title.ToLower().Contains(Search1.ToLower()) == true);
                    bool f2 = (Search2.Length == 0 || (Search2.Length > 0 && v.title.ToLower().Contains(Search2.ToLower()) == true));
                    bool fHit = (Search2.Length == 0 && f1) || (Search2.Length > 0 && f1 && f2);

                    if (fHit)
                    {
                        RumbleVideo rvDummy = new RumbleVideo();
                        //await GetVideoFromMetadata(v.url);
                        rvDummy.description = v.description;

                        rvDummy.duration = v.durationFormatted == null ? "" : v.durationFormatted.ToString();


                        rvDummy.publishedAt = v.publishDate.ToDateTime();
                        rvDummy.channelName = v.channel.handle;
                        rvDummy.provider = "youtube";
                        rvDummy.thumbnail_url = v.thumbnail;
                        rvDummy.embed = v.id;
                        rvDummy.embed_URL = v.url;

                        rvDummy.embed_URL = "https://www.youtube.com/embed/" + rvDummy.embed;


                        rvDummy.genre = v.genre;
                        rvDummy.html = v.url;
                        rvDummy.author_name = v.channel.handle;
                        rvDummy.title = v.title;

                        //embed code?
                        l.Add(rvDummy);
                    }
                }
                //return l;
                // Upsert these into the db.
                foreach (RumbleVideo rv in l)
                {
                    VideoProcs.UpsertVideo(rv);
                }


                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("DRSCrp()::" + ex.Message);
                return false;
            }
        }


        // Pushes the BBP/USD price and the APR to the staker contract once per hour.
        // (Previously done on every GetStaker page view.)
        public static async Task<bool> ProcessStakerPriceAndAPR()
        {
            try
            {
                bool fLatch = NVRAM.IsGreaterThanElapsedTime("StakerPriceAPR", 60 * 60);
                if (!fLatch) return false;
                BMSCommon.Encryption.BBPKeyPair bkpFound = Ethereum.GetFoundationERC20KeyPair();

                // The APR is a constant: set it whether or not the order book gives a usable price.
                await PortfolioBuilderBEP20.SetAPR(bkpFound, new System.Numerics.BigInteger(1100));

                // BBP/USD comes from the router v2 order-book midpoint x Chainlink SHIB/USD.
                // The staker stores it in whole units of $0.00000001 (price x 10^8). Round to the nearest unit, and never
                // write 0: a zero price makes everyone's BBP worth $0 at the next snapshot, so staking rewards drop to 0.
                // (2026-11-20: test orders at ~0.0004 SHIBA/BBP gave $1.6E-09 -> 0.16 -> truncated to 0.)
                OrderResult orBBPPrice = await PricingService.GetPriceQuote("BBP/USD");
                double nScaled = Math.Round(orBBPPrice.Price * 100000000, MidpointRounding.AwayFromZero);
                if (orBBPPrice.Price <= 0 || nScaled < 1)
                {
                    BMSCommon.Common.Log("ProcessStakerPriceAndAPR()::BBP price unavailable or below $0.00000001 (" + orBBPPrice.Price.ToString("E3")
                        + "); keeping the staker's current price.");
                    return false;
                }
                await PortfolioBuilderBEP20.SetBBPPrice(bkpFound, new System.Numerics.BigInteger(nScaled));
                return true;
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("ProcessStakerPriceAndAPR()::" + ex.Message);
                return false;
            }
        }

        public static async Task<bool> ProcessPortfolioBuilder()
        {
            try
            {
                bool fLatch = NVRAM.IsGreaterThanElapsedTime("PB", 60 * 60 * 12);
                if (!fLatch) return false;
                BMSCommon.Common.Log("Processing PortfolioBuilder");
                await PortfolioBuilderBEP20.StakeEveryoneOncePerDay();
                return true;
            }
            catch(Exception ex)
            {
                BMSCommon.Common.Log("ProcessPortfolioBuilder()::" + ex.Message);
                return false;
            }
        }

    }
}
