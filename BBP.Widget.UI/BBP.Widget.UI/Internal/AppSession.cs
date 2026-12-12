using BBP.ModelNew.Shared;
using BMSCommon.Model;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Typed access to the per-user Wisej session (2026-11-22).
    // Application.Session is dynamic, so a typo or a member the class doesn't have (e.g. myUser.Administrator) compiled
    // fine and only failed at runtime. These properties read and write the SAME session slots as before
    // (Application.Session.BBPSession == Application.Session["BBPSession"]), so behavior is unchanged.
    // Use AppSession.BBP / AppSession.User instead of Application.Session.BBPSession / Application.Session.myUser.
    internal static class AppSession
    {
        // The API session: signed session token, MetaMask address + signature. Null outside a user request.
        public static WebSession BBP
        {
            get { return Application.Session == null ? null : Application.Session["BBPSession"] as WebSession; }
            set { Application.Session["BBPSession"] = value; }
        }

        // The signed-in user (null when signed out).
        public static User User
        {
            get { return Application.Session == null ? null : Application.Session["myUser"] as User; }
            set { Application.Session["myUser"] = value; }
        }
    }
}
