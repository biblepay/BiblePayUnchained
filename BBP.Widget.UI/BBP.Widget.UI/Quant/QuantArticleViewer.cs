using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Net;
using System.Text;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Shows one news article in an iframe. The article sites refuse to be framed (X-Frame-Options), so the API captures
    // a readable copy (headings, paragraphs and list items as plain encoded text) and it is loaded here as a data: URL:
    // the frame gets an opaque origin, and its CSP allows no scripts, so it can't reach the app.
    // "Open original" opens the real page in a new browser tab.
    public partial class QuantArticleViewer : Form
    {
        private readonly QuantNewsItem _item;

        public QuantArticleViewer(QuantNewsItem item)
        {
            InitializeComponent();
            _item = item;
            Text = item.Title;
            lblSource.Text = item.Source + (QuantNewsPanel.Age(item.Published) == "" ? "" : "  ·  " + QuantNewsPanel.Age(item.Published));
            frame.Url = DataUrl(Page(item.Title, item.Source, "<p class='i'>Loading the article...</p>"));
        }

        private async void QuantArticleViewer_Load(object sender, EventArgs e)
        {
            QuantArticleResponse r = await Quant.GetArticle(_item.Link);
            Application.Update(this, () =>
            {
                if (IsDisposed) return;
                string sTitle = String.IsNullOrEmpty(r.Title) ? _item.Title : r.Title;
                string sBody;
                if (!String.IsNullOrEmpty(r.Error) || String.IsNullOrEmpty(r.Html))
                {
                    // Fall back to the feed's own summary, with the reason.
                    sBody = "<p class='e'>" + WebUtility.HtmlEncode(String.IsNullOrEmpty(r.Error) ? "Couldn't capture this article." : r.Error) + "</p>"
                        + (String.IsNullOrEmpty(_item.Summary) ? "" : "<p>" + WebUtility.HtmlEncode(_item.Summary) + "</p>");
                }
                else
                {
                    sBody = r.Html;   // already reduced to encoded text in plain block tags by the API
                }
                frame.Url = DataUrl(Page(sTitle, String.IsNullOrEmpty(r.Site) ? _item.Source : r.Site, sBody));
            });
        }

        private void btnOpenOriginal_Click(object sender, EventArgs e)
        {
            Uri u;
            if (Uri.TryCreate(_item.Link, UriKind.Absolute, out u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp))
            {
                Application.Navigate(u.AbsoluteUri, "_blank");
            }
        }

        private static string Page(string sTitle, string sSite, string sBodyHtml)
        {
            return "<!DOCTYPE html><html><head><meta charset='utf-8'>"
                + "<meta http-equiv='Content-Security-Policy' content=\"default-src 'none'; style-src 'unsafe-inline'\">"
                + "<style>"
                + "body{font-family:Georgia,'Times New Roman',serif;font-size:17px;line-height:1.6;color:#222;max-width:760px;margin:24px auto;padding:0 20px}"
                + "h1{font-family:sans-serif;font-size:26px;line-height:1.25;margin:0 0 6px}"
                + "h2,h3,h4{font-family:sans-serif;margin:22px 0 8px}"
                + ".s{font-family:sans-serif;color:#888;font-size:13px;margin-bottom:18px}"
                + "blockquote{border-left:3px solid #ccc;margin:12px 0;padding-left:14px;color:#555}"
                + ".i{color:#888}.e{color:#c0392b;font-family:sans-serif;font-size:14px}"
                + "</style></head><body>"
                + "<h1>" + WebUtility.HtmlEncode(sTitle ?? "") + "</h1>"
                + "<div class='s'>" + WebUtility.HtmlEncode(sSite ?? "") + " &middot; captured copy</div>"
                + sBodyHtml
                + "</body></html>";
        }

        private static string DataUrl(string sHtml)
        {
            return "data:text/html;charset=utf-8;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(sHtml));
        }
    }
}
