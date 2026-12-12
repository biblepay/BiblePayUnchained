using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Wisej.Core;
using Wisej.Web;


namespace BBP.WIDGET.UI
{
    public partial class AdminAddExpenseAndRevenue : Form
    {
        public AdminAddExpenseAndRevenue()
        {
            InitializeComponent();
            cmbCharityName.Items.Add("CAMEROON-ONE");
            cmbCharityName.Items.Add("KAIROS");
            cmbCharityName.Items.Add("COMPASSION");

        }


        public static double GetChildBalance(User u, string sChildID)
        {
            List<OrphanExpense> lOOE = BBPAPI.Interface.Repository.GetDatabaseObjects<OrphanExpense>("orphanexpense");
            lOOE = lOOE.Where(s => s.ChildID.ToLower() == sChildID.ToLower()).ToList();
            lOOE = lOOE.OrderByDescending(s => Convert.ToDateTime(s.Added)).ToList();
            double nBal = lOOE[0].Balance;
            return nBal;
        }
        private void btnAdd_Click(object sender, EventArgs e)
        {
            // Add revenue record, add expense record, and add OrphanExpense distribution
            List<SponsoredOrphan> dt = BBPAPI.Interface.Repository.GetDatabaseObjects<SponsoredOrphan>("sponsoredorphan");
            string sCharity = cmbCharityName.Text;
            
            dt = dt.Where(s => s.Charity.ToLower() == sCharity.ToLower() && s.Active==1).ToList();
            string sNotes = txtNotes.Text;
            string sAdded = txtAsOfDate.Text;
            sAdded = sAdded.ToDateTime().ToShortDateString();
            string sOpType = "CHARGE";
            string sError = String.Empty;
            if (sCharity != "CAMEROON-ONE" && sCharity != "SAI" && sCharity != "KAIROS")
                sError = "Invalid Charity Name";
            if (sAdded == String.Empty)
                sError = "Added date must be populated.";
            double nExpenseTotal = Common.GetDouble(txtAmount.Text);
            if (nExpenseTotal < 1)
                sError = "Invalid expense amount.  It should be above zero.";
            if (sNotes == String.Empty)
            {
                sError = "Sorry, notes must be populated.";
            }
            if (dt.Count == 0)
                sError = "No rows.";

            if (sError != String.Empty)
            {
                MessageBox.Show(sError, "Error");
                return;
            }

            
            
            AddExpenseRecord(dt, sAdded.ToDateTime(), sCharity, sNotes, nExpenseTotal);

            AddExpenseRecord(dt, sAdded.ToDateTime(), sCharity, sNotes, nExpenseTotal * -1);

            AddRevenueRecord(sAdded.ToDateTime(), nExpenseTotal, sCharity, sNotes);

            sOpType = "PAYMENT";
            
            MessageBox.Show("Success");
        }

        private void AddExpenseRecord(List<SponsoredOrphan> dt, DateTime dtAdded, string sCharity, string sNotes, double nAmt)
        {
            string sNarr = nAmt < 0 ? "PAYMENT" : "CHARGE";
            double nAmount = nAmt / dt.Count;

            for (int i = 0; i < dt.Count; i++)
            {
                OrphanExpense oe = new OrphanExpense();
                oe.Added = dtAdded;
                oe.Amount = nAmount;
                oe.Charity = sCharity;
                oe.URL = String.Empty;
                oe.HandledBy = "bible_pay";
                oe.ChildID = dt[i].ChildID;
                double nOldBalance = GetChildBalance(AppSession.User, oe.ChildID);
                oe.Balance = nOldBalance += nAmount;
                oe.Notes = sNotes + " - " + sNarr;
                oe.id = Guid.NewGuid().ToString();
                bool f2 = BBPAPI.Interface.Repository.StoreData<OrphanExpense>("options.orphanexpense", oe, oe.id);

            }
        }


        private void AddRevenueRecord(DateTime dtAdded, double nExpenseTotal, string sCharity, string sNotes)
        {

            // Add the revenue record
            Expense x = new Expense();
            x.Added = dtAdded.ToString();
            x.Amount = nExpenseTotal;
                x.URL = "";
                x.Charity = sCharity;
                x.HandledBy = "bible_pay";
                x.Notes = sNotes;
                x.id = Guid.NewGuid().ToString();
                bool f3 = BBPAPI.Interface.Repository.StoreData<Expense>("options.expense", x, x.id);
                // Add the Revenue Record
                Revenue r = new Revenue();
                r.Added = dtAdded.ToDateTime();
                r.BBPAmount = 0;
                r.BTCRaised = 0;
                r.Amount = nExpenseTotal;
                r.Notes = "[Donation for ] " + sNotes;
                r.Charity = sCharity;
                r.HandledBy = "bible_pay";
                r.id = Guid.NewGuid().ToString();
                bool f4 = BBPAPI.Interface.Repository.StoreData<Revenue>("options.revenue", r, r.id);
        }




    }
}
