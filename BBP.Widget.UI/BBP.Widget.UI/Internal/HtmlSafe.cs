using System;
using System.Net;

namespace BBP.WIDGET.UI.Internal
{
    // Anything a user typed must pass through one of these before it is concatenated into an HtmlPanel's HTML.
    // Otherwise a value like  <img src=x onerror=...>  runs script in every viewer's browser.
    public static class HtmlSafe
    {
        // Plain text (nicknames, subjects, names, URLs): safe between tags and inside quoted attributes.
        public static string Enc(object o)
        {
            // WebUtility.HtmlEncode escapes < > & " and ' .
            return WebUtility.HtmlEncode(Convert.ToString(o) ?? String.Empty);
        }

        // Rich text from the CKEditor (chat messages, prayer bodies, ticket descriptions and replies):
        // keeps formatting tags (bold, lists, links, smiley images) and strips scripts, event handlers
        // (onerror=, onclick=...), javascript: URLs, iframes, forms, etc. Uses the HtmlSanitizer package's allowlist.
        // Applied when rendering, so it also cleans anything stored before this was added.
        private static readonly Ganss.Xss.HtmlSanitizer mSanitizer = new Ganss.Xss.HtmlSanitizer();

        public static string Rich(string sHtml)
        {
            if (String.IsNullOrEmpty(sHtml)) return String.Empty;
            try
            {
                return mSanitizer.Sanitize(sHtml);
            }
            catch (Exception)
            {
                // If it can't be parsed, show it as plain text rather than raw HTML.
                return Enc(sHtml);
            }
        }
    }
}
