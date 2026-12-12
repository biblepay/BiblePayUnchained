using BBPAPI.Interface;
using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Quant Home: latest headlines for the selected symbol. Clicking one opens QuantArticleViewer, which shows a readable
    // copy the API captured (most news sites refuse to be framed directly). Refreshes itself every 5 minutes.
    public partial class QuantNewsPanel : UserControl
    {
        private string _symbol = "";
        private List<QuantNewsItem> _items = new List<QuantNewsItem>();

        public QuantNewsPanel()
        {
            InitializeComponent();
            htmlNews.Css =
                "body,div{font-family:sans-serif;font-size:13px}"
                + ".n{padding:6px 8px;border-bottom:1px solid #eee}"
                + ".n a{color:#1a4f8b;text-decoration:none;font-weight:600;cursor:pointer;display:block}"
                + ".n a:hover{text-decoration:underline}"
                + ".m{color:#888;font-size:11px;margin-top:2px}"
                + ".e{padding:10px;color:#c0392b}.i{padding:10px;color:#888}";
        }

        public string Symbol
        {
            get { return _symbol; }
        }

        public async Task SetSymbolAsync(string sSymbol)
        {
            if (String.IsNullOrEmpty(sSymbol) || sSymbol == _symbol) return;
            _symbol = sSymbol;
            lblTitle.Text = "News: " + sSymbol;
            htmlNews.Html = "<div class='i'>Loading headlines...</div>";
            await LoadAsync();
        }

        private async Task LoadAsync()
        {
            string sSymbol = _symbol;
            if (sSymbol == "") return;
            QuantNewsResponse r = await Quant.GetNews(sSymbol);
            Application.Update(this, () =>
            {
                if (IsDisposed || sSymbol != _symbol) return;   // the user picked another symbol meanwhile
                if (!String.IsNullOrEmpty(r.Error))
                {
                    htmlNews.Html = "<div class='e'>" + WebUtility.HtmlEncode(r.Error) + "</div>";
                    return;
                }
                _items = r.Items ?? new List<QuantNewsItem>();
                htmlNews.Html = ListHtml(_items);
            });
        }

        private static string ListHtml(List<QuantNewsItem> items)
        {
            if (items.Count == 0) return "<div class='i'>No recent headlines.</div>";
            var sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                QuantNewsItem n = items[i];
                sb.Append("<div class='n'><a role='news").Append(i.ToString(CultureInfo.InvariantCulture)).Append("'>")
                  .Append(WebUtility.HtmlEncode(n.Title)).Append("</a><div class='m'>")
                  .Append(WebUtility.HtmlEncode(n.Source));
                string sAge = Age(n.Published);
                if (sAge != "") sb.Append(" &middot; ").Append(sAge);
                sb.Append("</div></div>");
            }
            return sb.ToString();
        }

        internal static string Age(DateTime? published)
        {
            if (!published.HasValue) return "";
            TimeSpan ago = DateTime.UtcNow - published.Value;
            if (ago.TotalMinutes < 1) return "just now";
            if (ago.TotalMinutes < 60) return ((int)ago.TotalMinutes).ToString(CultureInfo.InvariantCulture) + "m ago";
            if (ago.TotalHours < 24) return ((int)ago.TotalHours).ToString(CultureInfo.InvariantCulture) + "h ago";
            return published.Value.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture);
        }

        private void htmlNews_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sRole = e.Role ?? "";
            if (!sRole.StartsWith("news")) return;
            int i;
            if (!int.TryParse(sRole.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) return;
            if (i < 0 || i >= _items.Count) return;
            new QuantArticleViewer(_items[i]).Show();
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadAsync();
        }

        private async void timerRefresh_Tick(object sender, EventArgs e)
        {
            await LoadAsync();
        }
    }
}
