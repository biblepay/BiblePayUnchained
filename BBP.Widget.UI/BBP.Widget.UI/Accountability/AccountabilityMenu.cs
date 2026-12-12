
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Resources;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class AccountabilityMenu : Form
    {
        public AccountabilityMenu()
        {
            InitializeComponent();
            GetAccMenu();
        }


        protected void GenerateAccountingReport(int nYear)
        {
            List<BMSCommon.Model.Expense> lExpenses = BBPAPI.Interface.Repository.GetDatabaseObjects<Expense>("expense");
            List<Revenue> lRevenue = BBPAPI.Interface.Repository.GetDatabaseObjects<Revenue>("revenue");
            if (nYear != 0)
            {
                lExpenses = lExpenses.Where(s => Convert.ToDateTime(s.Added).Year == nYear).ToList();
                lRevenue = lRevenue.Where(s => Convert.ToDateTime(s.Added).Year == nYear).ToList();
            }
            else
            {
                lExpenses = lExpenses.Where(s => s.Added != null).ToList();
                lRevenue = lRevenue.Where(s => s.Added != null).ToList();
            }

            List<CharityReport> l = new List<CharityReport>();
            for (int i = 0; i < lExpenses.Count; i++)
            {
                CharityReport cr = new CharityReport();
                cr.Added = Convert.ToDateTime(lExpenses[i].Added);
                cr.Type = "DR";
                cr.Notes = lExpenses[i].Charity;
                cr.Amount = lExpenses[i].Amount;
                l.Add(cr);
            }
            for (int i = 0; i < lRevenue.Count; i++)
            {
                CharityReport cr = new CharityReport();
                cr.Added = Convert.ToDateTime(lRevenue[i].Added);
                cr.Type = "CR";
                cr.Notes = lRevenue[i].Charity;
                cr.Amount = lRevenue[i].Amount;
                l.Add(cr);
            }

            var grouped = (from p in l
                           group p by new { month = p.Added.Month, year = p.Added.Year } into d
                           select new { dt = string.Format("{0}/{1}", d.Key.month, d.Key.year), count = d.Count() }).OrderBy(g => g.dt);
            List<CharityReport> lNew = Newtonsoft.Json.JsonConvert.DeserializeObject<List<CharityReport>>(Newtonsoft.Json.JsonConvert.SerializeObject(grouped));
            l = l.OrderBy(s => Convert.ToDateTime(s.Added)).ToList();
            string html = Report.GetTableHTML("Accounting Report", l, true);
            string accName = "BiblePay Accounting Year " + nYear.ToString() + ".html";
            HTMLRawViewPage hvp = new HTMLRawViewPage();
            hvp.Show();
            hvp.DisplayContent(html, accName);

        }


        public static byte[] ConvertHtmlToBytes(string HTML, string PDFFileName)
        {
            string sGuid = Guid.NewGuid().ToString() + ".htm";
            string sDestFN = Path.Combine(Path.GetTempPath(), sGuid);
            System.IO.File.WriteAllText(sDestFN, HTML);
            byte[] b = System.IO.File.ReadAllBytes(sDestFN);
            return b;
        }
        protected void DownloadHtmlFromReport(string HTML, string FileName)
        {
            byte[] b = ConvertHtmlToBytes(HTML, FileName);
            string sGuid = Guid.NewGuid().ToString() + ".html";
            var memoryStream = new MemoryStream(b);
            Application.Download(memoryStream, FileName);
        }
        private void LinkLabel_Click(object sender, EventArgs e)
        {
            IFrameViewPage hv = new IFrameViewPage();
            LinkLabel ll = (LinkLabel)sender;
            AccItem il = (AccItem)ll.Tag;
            if (il.Year > 0)
            {
                // Yearly report.
                GenerateAccountingReport(il.Year);
            }
            else if (il.Type == "total")
            {
                GenerateAccountingReport(0);
            }
            else
            {
                GenerateCharityReport(il.Type);
            }
            AlertBox.Show("Downloaded " + il.Text);
        }

        private void GenerateCharityReport(string sCharity)
        {
            // pull in the OrphanExpense Object first
            List<OrphanExpense> l = BBPAPI.Interface.Repository.GetDatabaseObjects<OrphanExpense>("orphanexpense");
            List<OrphanExpense> lFiltered = l.Where(s => s.Charity.ToLower() == sCharity.ToLower()).ToList();
            lFiltered = lFiltered.OrderBy(s => Convert.ToDateTime(s.Added)).ToList();
            List<SponsoredOrphan> lSPO = BBPAPI.Interface.Repository.GetDatabaseObjects<SponsoredOrphan>("sponsoredorphan");
            string html = Report.GetCharityTableHTML(lFiltered, lSPO, 0);
            string accName = "Charity Report - " + sCharity + ".html";
            HTMLRawViewPage hvp = new HTMLRawViewPage();
            hvp.Show();
            hvp.DisplayContent(html, accName);
        }

        public class AccItem
        {
            public int Year { get; set; } = 0;
            public string Text { get; set; } = String.Empty;
            public string Type { get; set; } = String.Empty;
        }
        protected void GetAccMenu()
        {
            List<AccItem> l = new List<AccItem>();

            string prefix = String.Empty;
            for (int year = 2017; year <= DateTime.Now.Year; year++)
            {
                AccItem ai = new AccItem();
                ai.Year = year;
                ai.Text = "Accounting Year " + year.ToString();
                l.Add(ai);
            }
            AccItem aTotal = new AccItem();
            aTotal.Type = "total";
            aTotal.Text = "Grand Total (All Time)";
            l.Add(aTotal);

            AccItem aCam = new AccItem();
            aCam.Type = "cameroon-one";
            aCam.Text = "Cameroon-One Report";
            l.Add(aCam);

            AccItem aKairos = new AccItem();
            aKairos.Type = "Kairos";
            aKairos.Text = "Kairos Report";
            l.Add(aKairos);


            Label myLabel = new Label();
            myLabel.Text = "BiblePay Accountability Reports";
            myLabel.Top = 60;
            myLabel.Left = 100;
            myLabel.AutoSize = true;
            myLabel.AllowHtml = true;
            myLabel.Width = this.Width;
            this.Controls.Add(myLabel);
            int Y = 120;

            for (int i = 0; i < l.Count; i++)
            {
                AccItem a = l[i];
                Wisej.Web.LinkLabel ll = new Wisej.Web.LinkLabel();
                Y += 25;
                ll.Top = Y;
                ll.Left = 100;
                ll.Text = a.Text;
                ll.Width = this.Width;
                ll.Name = "LinkLabel" + i.ToString();
                ll.LinkClicked += LinkLabel_Click;
                ll.Tag = a;
                this.Controls.Add(ll);
            }
        }
    }
}
