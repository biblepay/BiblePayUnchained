namespace BBP.CORE.API.Models.YouTube
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);
    public class Id
    {
        public string kind { get; set; } = String.Empty;
        public string videoId { get; set; } = String.Empty;
    }

    public class YouTubeItem
    {
        public string kind { get; set; } = String.Empty;
        public string etag { get; set; } = String.Empty;
        public YouTubeSnippet snippet { get; set; } = new YouTubeSnippet();
        public Id id { get; set; } = new Id();
    }

    public class PageInfo
    {
        public int totalResults { get; set; }
        public int resultsPerPage { get; set; }
    }
    public class YouTubeThumbnailDetail
    {
        public string url { get; set; } = String.Empty;
    }
    public class YouTubeThumbnail
    {
        public YouTubeThumbnailDetail medium { get; set; } = new YouTubeThumbnailDetail();
        public YouTubeThumbnailDetail high { get; set; } = new YouTubeThumbnailDetail();
        public YouTubeThumbnailDetail Default { get; set; } = new YouTubeThumbnailDetail();

    }
    public class YouTubeSnippet
    {
        public string publishedAt { get; set; } = string.Empty;
        public string channelId { get; set; } = string.Empty;
        public string title { get; set; } = string.Empty;
        public string description { get; set; } = String.Empty;
        public YouTubeThumbnail thumbnails { get; set; } = new YouTubeThumbnail();
        
        public string channelTitle { get; set; } = string.Empty;
    }

    public class YouTubeVideos
    {
        public string kind { get; set; } = String.Empty;
        public string etag { get; set; } = String.Empty;
        public string nextPageToken { get; set; } = String.Empty;
        public string regionCode { get; set; } = String.Empty;
        public PageInfo pageInfo { get; set; } = new PageInfo();
        public List<YouTubeItem> items { get; set; } = new List<YouTubeItem>();
    }


}
