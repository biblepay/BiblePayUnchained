using System;
using System.Collections.Generic;

namespace Models
{


    public class RumbleVideo
    {
        public string thumbnail_url { get; set; } = String.Empty;
        public string title { get; set; } = String.Empty;
        public string description { get; set; } = String.Empty;

        public string html { get; set; } = String.Empty;
        public string author_name { get; set; } = String.Empty;
        public string embed { get; set; } = String.Empty;
        public string provider { get; set; } = String.Empty;
        public string genre { get; set; } = String.Empty;
        public DateTime publishedAt { get; set; } = DateTime.MinValue;
        public string duration { get; set;  }  = String.Empty;
        public string channelName { get; set;  }  = String.Empty;
        public string embed_URL { get; set; } = String.Empty;
    }


    public class Channel
    {
        public string name { get; set; }
        public string url { get; set; }
        public string handle { get; set; }
    }

    public class ScrapeCreatorRootRumble
    {
        public bool success { get; set; }
        public int credits_remaining { get; set; }
        public int credits_charged { get; set; }
        public Channel channel { get; set; }
        public List<ScrapeVideo> videos { get; set; }
        public List<object> shorts { get; set; }
        public int cursor { get; set; }
    }

    public class ScrapeVideo
    {
        public string id { get; set; }
        public string url { get; set; }
        public string title { get; set; }
        public string thumbnail { get; set; }
        public string duration { get; set; }
        public DateTime publishedAt { get; set; }
        public object publishedText { get; set; }
        public string viewCountText { get; set; }
        public int viewCountInt { get; set; }
        public Channel channel { get; set; }
        public string type { get; set; }
    }


}
