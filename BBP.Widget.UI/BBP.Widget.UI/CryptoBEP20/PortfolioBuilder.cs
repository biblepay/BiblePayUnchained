using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using BMSCommon.Model;
using BMSFunctionCommon;
using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Wisej.Web;
using static BBP.WIDGET.UI.MoreExtensions;

namespace BBP.WIDGET.UI
{
    public partial class PortfolioBuilder : Form
    {
        public PortfolioBuilder()
        {
            InitializeComponent();
            Init("load").GetAwaiter().GetResult();
        }
        private ERC20Balance _erc20balance = new ERC20Balance(1);

        private async Task<bool> Init(string sRefreshType)
        {
            // The list of stakable assets
            _erc20balance = new ERC20Balance(1);
            lblAddress.Text = _erc20balance.ERC20Address;
            Order o = new Order();
            BibleVerse bv = await BBPAPI.Interface.Core.GetRandomVerse(o);
            string sPtr = bv.Book + " " + bv.Chapter.ToString() + ":" + bv.VerseNo.ToString();
            lblVersePtr.Text = sPtr;
            lblCurrentVerse.Text = bv.Verse;
            // end of verse
            await PopulateAssets(dgvAssets);
            Application.Update(this);
            return true;
        }


        private async Task<bool> PopulateAssets(DataGridView dgv)
        {
            this.BackColor = Color.DarkGray;
            dgv.Columns.Clear();
            dgv.Rows.Clear();
            // Manually create columns
            dgv.Columns.Add("Symbol", "Symbol");
            dgv.Columns.Add("Qty", "Qty");
            dgv.Columns.Add("Price", "Price");
            dgv.Columns.Add("AvgQty", "AvgQty");
            dgv.Columns.Add("AvgPrice", "AvgPrice");

            dgv.Columns.Add("USDAmt", "USD Amt");
            dgv.Columns.Add("Coverage", "Coverage");
            dgv.Columns.Add("DaysOwed", "Days Owed");

            // Optional: Set column types
            dgv.Columns["Qty"].ValueType = typeof(double);
            dgv.Columns["Price"].ValueType = typeof(double);
            dgv.Columns["AvgQty"].ValueType = typeof(double);
            dgv.Columns["AvgPrice"].ValueType = typeof(double);

            dgv.Columns["USDAmt"].ValueType = typeof(double);
            dgv.Columns["Coverage"].ValueType = typeof(double);
            dgv.Columns["DaysOwed"].ValueType = typeof(double);

            Order o = new Order();
            o.Session = AppSession.BBP;
            Staker stak = await BBPAPI.Interface.Core.GetStaker(o);
            if (stak==null)
            {
                return false; 
            }
            double nTotalUSDAmount = 0;
            for (int i = 0; i < stak.stakes.Count; i++)
            {
                UserStake us = stak.stakes[i];
                //StakeDetail sd = stak.stakes[i];


                double USDAmount = us.AvgQty.ToDouble18(7) * us.AvgPrice.ToDouble19(7);
                nTotalUSDAmount += USDAmount;
                dgv.Rows.Add(us.Symbol, us.LastQty.ToDouble18(4),
                    us.LastPrice.ToDouble19(8), 
                    us.AvgQty.ToDouble18(4),
                    us.AvgPrice.ToDouble19(8),
                    Math.Round(USDAmount,2), 
                    us.CoverageRatio.ToDouble18(4),
                    us.Count);

                
            }
            
            lblCurrentAPR.Text = (stak.CurrentAPR * 100).ToString() + "%";
            lblTotalStakableUSD.Text = Math.Round(nTotalUSDAmount,4).ToString();

            lblLastStakeDate.Text = stak.FirstStakeTime.FromUnixTimeStamp();

            lblNextReward.Text = Math.Round(stak.NextReward,2).ToString();
            dgv.SelectionMode = Wisej.Web.DataGridViewSelectionMode.FullRowSelect;
            return true;
        }
        public static string RemoveSpecialCharacters(string input)
        {
            if (input == null)
                return string.Empty;

            // Keep only letters (A-Z, a-z), digits (0-9), and spaces
            return Regex.Replace(input, @"[^a-zA-Z0-9\s]", "");
        }
        private double GetAccuracyPct(string A, string B)
        {
            A = A.ToUpper().Trim();
            B = B.ToUpper().Trim();
            A = RemoveSpecialCharacters(A);
            B = RemoveSpecialCharacters(B);
            string[] AWords = A.Split(" ");
            string[] BWords = B.Split(" ");
            double nWordCt = 0;
            for (int i = 0; i < AWords.Length; i++)
            {
                for (int j = 0; j < BWords.Length; j++)
                {
                    if (AWords[i] == BWords[j])
                    {
                        nWordCt++;
                        break;
                    }
                }
            }
            double nAccuracy = nWordCt / (AWords.Length + .01);
            return nAccuracy;
        }

        private async void btnPay_Click(object sender, EventArgs e)
        {
            // Get Accuracy pctg of typed verse vs real verse.
            double nAcc = GetAccuracyPct(lblCurrentVerse.Text, txtBibleVerse.Text);
            Order o = new Order();
            o.Session = AppSession.BBP;

            if (nAcc < .90)
            {
                MessageBox.Show("First you must type the bible verse from above with more than 90% accuracy.  Current Accuracy=" + Math.Round(nAcc*100,2).ToString() + "%");
                return;
            }

            // check if owed > 0 here too.
            if (lblNextReward.Text.ToDouble() < .50)
            {
                MessageBox.Show("Reward must be > .50 BBP to stake again.");
                return;
            }
            // Non-custodial (2026-11-21): the user's MetaMask calls PayStake(myAddress) on the staker; the contract pays
            // that address. (The old API PayStaker signed with the server-derived key.)
            string sScript = Resources.MetaMask.Staker_PayStake("0x4DFA8D7B81A90c7E594d6B3e7CEa8643063C7C1d");   // staker V2
            this.Eval(sScript);
            await Task.CompletedTask;
        }

        private void PortfolioBuilder_Load(object sender, EventArgs e)
        {
            if (AppSession.BBP.ERC20Address == String.Empty)
            {
                MessageBox.Show("You must connect to the MetaMask wallet before using this feature.");
                this.Close();
                return;
            }
        }

    }

}
