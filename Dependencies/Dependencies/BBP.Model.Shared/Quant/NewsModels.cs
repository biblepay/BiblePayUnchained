using System;
using System.Collections.Generic;

namespace BBPModelShared.Quant
{
	// Headlines for a symbol (Quant Home news widget).
	public class QuantNewsItem
	{
		public string Title { get; set; } = "";
		public string Link { get; set; } = "";
		public DateTime? Published { get; set; }     // UTC
		public string Summary { get; set; } = "";
		public string Source { get; set; } = "";
	}

	public class QuantNewsRequest
	{
		public string Symbol { get; set; } = "";
		public string Url { get; set; } = "";        // GetArticle: one of the links GetNews returned
	}

	public class QuantNewsResponse
	{
		public string Symbol { get; set; } = "";
		public List<QuantNewsItem> Items { get; set; } = new List<QuantNewsItem>();
		public string Error { get; set; } = "";
	}

	// A readable copy of one article, captured by the API (most news sites refuse to be framed directly).
	// Html holds only plain headings, paragraphs and list items, all text HTML-encoded: no scripts, styles or links.
	public class QuantArticleResponse
	{
		public string Url { get; set; } = "";
		public string Title { get; set; } = "";
		public string Site { get; set; } = "";
		public string Html { get; set; } = "";
		public string Error { get; set; } = "";
	}
}
