using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBP.ModelNew.Shared
{
    public class Channel
    {
        public string id { get; set; }
        public string title { get; set; }
        public string handle { get; set; }
        public string thumbnail { get; set; }
    }

    public class ScrapeCreatorRootYouTube
    {
        public bool success { get; set; }
        public int credits_remaining { get; set; }
        public int credits_charged { get; set; }
        public List<VideoYouTube> videos { get; set; }
        public List<object> channels { get; set; }
        public List<object> playlists { get; set; }
        public List<object> shorts { get; set; }
        public List<object> shelves { get; set; }
        public List<object> lives { get; set; }
        public string continuationToken { get; set; }
    }

    public class VideoYouTube
    {
        public string type { get; set; }
        public string id { get; set; }
        public string url { get; set; }
        public string title { get; set; }
        public string thumbnail { get; set; }
        public Channel channel { get; set; }
        public string viewCountText { get; set; }
        public int? viewCountInt { get; set; }
        public string publishedTimeText { get; set; }
        public DateTime? publishedTime { get; set; }
        public string lengthText { get; set; }
        public int? lengthSeconds { get; set; }
        public List<object> badges { get; set; }
        public string description { get; set; }
        public string commentCountText { get; set; }
        public int? commentCountInt { get; set; }
        public int? likeCountInt { get; set; }
        public string likeCountText { get; set; }
        public DateTime? publishDate { get; set; }
        public string genre { get; set; }
        public int? durationMs { get; set; }
        public string durationFormatted { get; set; }
    }


}
