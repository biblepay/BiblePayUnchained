using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPAPI.Interface;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;
using Wisej.Web.Ext.BingWallpaper;
using Wisej.Web.Ext.NavigationBar;
using Wisej.Web.Markup;
using static BBPClientAPI.XModel.XSchwab;


namespace BBP.WIDGET.UI
{
    public partial class MainMenu : Page
    {

        private async Task<int> GetNotifyCount()
        {
            Searcher s = new Searcher();
            s.id = AppSession.User.id;
            List<Notification> l = await BBPAPI.Interface.Core.GetNotifications(s);
            List<Notification> lNew = l.Where(a => a.Status == "OPEN").ToList();
            pbNotifications.ToolTipText = lNew.Count.ToString();
            //lblNotify.CssStyle = "z-index=100;";
            //lblNotify.Visible = true;
            //lblNotify.Font = new System.Drawing.Font("Microsoft Sans Serif", 21F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Pixel);
            if (lNew.Count > 0)
            {
                pbNotifications.ForeColor = System.Drawing.Color.Orange;
            }
            else
            {
                pbNotifications.ForeColor = System.Drawing.Color.Gray;

            }

            //desktop1.Controls.Add(lblNotify);

            return lNew.Count;
        }

        private Label lblNotify = new Label();
        public MainMenu()
        {
            InitializeComponent();
            this.Width = Screen.Bounds.Width;
            this.Height = Screen.Bounds.Height;
            this.Width = Screen.WorkingArea.Width;
            this.Height = Screen.WorkingArea.Height;

            pbNotifications.Top = 5;
            pbNotifications.Width = 31;
            pbNotifications.Height = 31;

            pbNotifications.Cursor = Wisej.Web.Cursors.Hand;
            //stack-overflow

            pbNotifications.ImageSource = "resource.wx/Wisej.Ext.FontAwesome/stack-exchange.svg";
            pbNotifications.CssStyle = "filter: drop-shadow(0 0 10px rgba(0,255,255,0.8));";

            desktop1.Width = this.Width - 10;
            desktop1.Height = this.Height - 10;

            desktop1.Controls.Add(lblNotify);
            desktop1.Controls.Add(ucn);

            lblVersion.Left = desktop1.Width - 50;

            Functions.LogIt("2000.01");
            //btnOptionTools.Visible = false; 
            bool fDebugging = System.Diagnostics.Debugger.IsAttached;
            //btnOptionTools.Visible = fDebugging;
            
            BingWallpaper bingWallpaper1 = new BingWallpaper();
            bingWallpaper1.Control = this.desktop1;       // panel1 is a Wisej Panel or Desktop
            bingWallpaper1.RotationInterval = 60000;  // Rotate every 5 seconds
            bingWallpaper1.FadeTime = 1000;         // 1 second fade duration
            bingWallpaper1.MaxImages = 5;
            if (AppSession.User.Permissions.Administrator != 1)
            {
                pbAdmin.ForeColor = System.Drawing.Color.Yellow;
                pbAdmin.Visible = false;
            }

            MenuMaker();
            Application.BrowserSizeChanged += Application_BrowserSizeChanged;


        }



        // Opens a form in the page area right of the left menu: its left edge at the menu's right edge (the menu's
        // current width, so a collapsed menu leaves more room), filling the rest of the browser's width and height.
        public void ShowBesideMenu(Form f)
        {
            int nLeft = Math.Max(0, desktop1.Left + navigationBar1.Right);
            int nWidth = Math.Max(600, Application.Browser.Size.Width - nLeft);
            // Leave room for the desktop's taskbar (the strip of minimized windows) so it doesn't cover the form's bottom.
            string sBar = desktop1.TaskbarPosition.ToString();
            int nBar = sBar == "Top" || sBar == "Bottom" ? desktop1.TaskbarSize : 0;
            int nTop = sBar == "Top" ? nBar : 0;
            int nHeight = Math.Max(400, Application.Browser.Size.Height - nBar);
            f.WindowState = FormWindowState.Normal;
            f.StartPosition = FormStartPosition.Manual;
            f.SetBounds(nLeft, nTop, nWidth, nHeight);
            f.Show();
        }

        private void Application_BrowserSizeChanged(object sender, EventArgs e)
        {
            // Retrieve the newly updated dimensions
            desktop1.Width = Application.Browser.Size.Width;
            desktop1.Height = Application.Browser.Size.Height;

        }

        


        private NavigationBarItem AddNav(string sName, string sIcon)
        {
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";
            var item = new NavigationBarItem();
            item.Name = sName;
            item.Text = sName;
            if (sIcon != String.Empty)
            {
                item.Icon = sBase + sIcon + ".svg";
            }
            navigationBar1.Items.Add(item);
            NavigationBarItem navitem = navigationBar1.Items[navigationBar1.Items.Count-1];
            return navitem;
        }

        private NavigationBarItem AddSubNav(NavigationBarItem navitem, string sName, string sIcon)
        {
            string sBase = "resource.wx/Wisej.Ext.FontAwesome/";
            var item = new NavigationBarItem();
            item.Name = sName;
            item.Text = sName;
            if (sIcon != String.Empty)
            {
                item.Icon = sBase + sIcon + ".svg";
            }
            navitem.Items.Add(item);
            NavigationBarItem navitem2 = navitem.Items[navitem.Items.Count - 1];
            return navitem2;
        }

        private void MenuMaker()
        {
            // 1. Create and configure the new item

            // ACCOUNT PROFILE

            var acct = AddNav("Account", "user");
            AddSubNav(acct, "Profile", "");
            if (IsAdmin())
            {
                // Same screen as the desktop "child" icon (pbAdmin), easier to find. Admins only (bms.conf adminuserids).
                AddSubNav(acct, "Admin", "");
            }
            AddSubNav(acct, "Log Out", "");

            var nft = AddNav("NFT", "paint-brush");

            var finance = AddNav("Finance", "area-chart");

            var quant = AddSubNav(finance, "Quant Trade Ideas", "");

            // Quant product: thinkorswim-style trading page (QuantMain).
            AddNav("Quant", "line-chart");

            var utils = AddNav("Utilities", "cogs");


            var prop = AddSubNav(utils, "Proposal - Add", "");
            var propList = AddSubNav(utils, "Proposal - List", "");
            var gol = AddSubNav(utils, "Gobject - List", "");


            var acctability = AddNav("Accountability", "calculator");

            var wells = AddSubNav(acctability, "Wells Dug", "");

            var charity = AddSubNav(acctability, "Accountability Reports", "");

            var gospel = AddNav("Gospel", "key");

            var illus = AddSubNav(gospel, "Illustrations", "");
            var coreBeliefs = AddSubNav(gospel, "Core Beliefs", "");

            var theorStudies = AddSubNav(gospel, "Theological Studies", "");

            var wikis = AddSubNav(gospel, "Wiki Studies", "");
            
            AddNav("Prayer Room", "fire");


            // USER avatar
            this.navigationBar1.ItemClick += new Wisej.Web.Ext.NavigationBar.NavigationBarItemClickEventHandler(this.NavigationBar1_ItemClick);
            if (AppSession.User != null)
            {
                navigationBar1.UserAvatar = GetBioURL(AppSession.User.BioURL);
            }

            // BBP Univ.
            AddNav("BBP Unisversity", "graduation-cap");

            var oVideos = AddNav("Videos", "film");


            var warReport = AddSubNav(oVideos, "War Report", "");
            var oJG = AddSubNav(oVideos, "Julie Green", "");
            var oDYD = AddSubNav(oVideos, "Declariing Your Destiny", "");
            var oFP = AddSubNav(oVideos, "Firepoint Energy", "");
            var oLG = AddSubNav(oVideos, "Lords Glory w/Lori", "");
            var oSocial = AddNav("Social Media", "");
            var oChat = AddSubNav(oSocial, "Chat", "comment");
            var oTicket = AddNav("Tickets", "ticket");

        }

        // The signed-in user is an administrator on this temple (the API sets Permissions.Administrator = 1 at login
        // for ids in bms.conf "adminuserids").
        private static bool IsAdmin()
        {
            BMSCommon.Model.User me = AppSession.User as BMSCommon.Model.User;
            return me != null && me.Permissions != null && me.Permissions.Administrator == 1;
        }

        public static string GetBioURL(string URL)
        {
            string empty = "resource.wx/Wisej.Ext.FontAwesome/user.svg";
            if (URL == null || URL == "")
                return empty;
            string sFullURL = FreshUpload.GetImageEncodedURL(URL);
            return sFullURL;
        }


        private async void NavigationBar1_ItemClick(object sender, NavigationBarItemClickEventArgs e)
        {
            if (e.Item.Name == "NFT")
            {
                NFTMenu mfm = new NFTMenu();
                mfm.Show();
            }
            else if (e.Item.Name=="Tickets")
            {
                TicketDashboard td = new TicketDashboard();
                td.Show();
            }
            else if (e.Item.Name=="Chat")
            {
                ChatWithPage cp = new ChatWithPage();
                cp.Show();
            }
            else if (e.Item.Name == "Log Out")
            {
                Program.SignOut();   // closes all windows and clears the session token, user and MetaMask state
            }
            else if (e.Item.Name == "Finance")
            {
                FinanceMenu fm = new FinanceMenu();
                fm.Show();
            }
            else if (e.Item.Name == "Prayer Room")
            {
                PrayerList pl = new PrayerList();
                pl.Show();
            }
            else if (e.Item.Name == "Profile")
            {
                ProfileEdit p = new ProfileEdit();
                p.Show();
            }
            else if (e.Item.Name == "Admin")
            {
                if (!IsAdmin()) return;
                AdminAddExpenseAndRevenue aear = new AdminAddExpenseAndRevenue();
                aear.Show();
            }
            else if (e.Item.Name=="Proposal - Add")
            {
                ProposalAdd pa = new ProposalAdd();
                pa.Show();
            }
            else if (e.Item.Name=="Proposal - List")
            {
                ProposalList pl = new ProposalList();
                pl.Show();
            }
            else if (e.Item.Name=="Gobject - List")
            {
                GObjectList gol = new GObjectList();
                gol.Show();
            }
            else if (e.Item.Name == "Wells Dug")
            {
                WellsList wl = new WellsList();
                wl.Show();
            }
            else if (e.Item.Name == "Illustrations")
            {
                IllustrationsMenu im = new IllustrationsMenu();
                Application.SetSessionTimeout(60 * 60);
                im.Show();
            }
            else if (e.Item.Name=="Firepoint Energy")
            {
                ProphecyRoom prFP = new ProphecyRoom();
                prFP.DisplayVideos("Firepoint Energy", "firepointenergy", "");

            }
            else if (e.Item.Name == "Wiki Studies")
            {
                WikiTheology wt = new WikiTheology();
                wt.Show();
            }
            else if (e.Item.Name == "War Report")
            {
                ProphecyRoom pr = new ProphecyRoom();
                pr.DisplayVideos("The War Report - His Glory TV", "His Glory TV", "war");
            }

            else if (e.Item.Name == "Julie Green")
            {
                ProphecyRoom pr = new ProphecyRoom();
                pr.DisplayVideos("Julie Green Ministries", "His Glory TV", "julie");
            }
            else if (e.Item.Name=="Lords Glory w/Lori")
            {
                ProphecyRoom pr = new ProphecyRoom();
                pr.DisplayVideos("Lords Glory w/Lori", "LordsGloryWLori", "");
            }
            else if (e.Item.Name=="Declaring Your Destiny")
            {
                ProphecyRoom
                    pr = new ProphecyRoom();
                pr.DisplayVideos("Declaring Your Destiny", "declaringyourdestiny", "");

            }


            else if (e.Item.Name == "BBP University")
            {
                BBPUniversity b = new BBPUniversity();
                b.Left = 250;
                b.Top = 0;
                b.Show();
            }
            else if (e.Item.Name == "Core Beliefs")
            {
                CoreBeliefsMenu cb = new CoreBeliefsMenu();
                cb.Show();
            }
            else if (e.Item.Name == "Accountability Reports")
            {
                AccountabilityMenu am1 = new AccountabilityMenu();
                am1.Show();
            }
            else if (e.Item.Name == "Theological Studies")
            {
                TheologicalStudiesMenu tsm = new TheologicalStudiesMenu();
                tsm.Show();
            }
            else if (e.Item.Name == "Quant")
            {
                QuantMain qm = new QuantMain();
                ShowBesideMenu(qm);
            }
            else if (e.Item.Name == "Quant Trade Ideas")
            {
                QuantTradeIdeas qti = new QuantTradeIdeas();
                qti.Show();
            }    
        }



        
        
        // (2026-11-22) The MetaMask callbacks (ERC20Authenticate, BridgeClaimBEP20, NFTChainUpdated,
        // Contract1BalanceCallback) moved to Program.cs as static [WebMethod]s, called from JavaScript as App.<Method>.
        // As instance methods here they were reached through App.MainMenu, which still pointed at the FIRST MainMenu page
        // after a log out + log in, so every callback failed with "App.MainMenu.X is not a function".
        // CancelBuyCallback was dead (only commented-out script called it) and was removed.

        // (2026-11-22) Removed the unwired "playground" button2_Click, which cancelled order 1110 on the live v2 router
        // through the retired Exchange_CancelBuyTrade script.

        private void pictureBox1_Click(object sender, EventArgs e)
        {

            TicketDashboard td = new TicketDashboard();
            td.Show();

        }

        private void pbAdmin_Click(object sender, EventArgs e)
        {
            // (Was myUser.Administrator, which the User model doesn't have: Session is dynamic, so that threw at runtime.)
            if (AppSession.User.Permissions.Administrator != 1) return;
            AdminAddExpenseAndRevenue aear = new AdminAddExpenseAndRevenue();
            aear.Show();
        }

        private UserControlNotifications ucn = new UserControlNotifications();

        private async void pbNotifications_Click(object sender, EventArgs e)
        {
            // show notification bar
            ucn.Left = pbNotifications.Left + 53;
            ucn.Top = 5;
            ucn.Width = 400;
            ucn.Height = 400;

            //desktop1.Controls.Add(ucn);
            ucn.Visible = true;
            await ucn.DisplayContent(null, 400, 400);
            await GetNotifyCount();

            return;
            
        }
    }
}
