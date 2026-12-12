using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Internal;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using NBitcoin.Crypto;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using Wisej.Core;
using Wisej.Web;
using static BBP.WIDGET.UI.UnivFinalExam;


namespace BBP.WIDGET.UI
{
    public partial class UnivFinalExam : Form
    {

        public enum ExamMode
        {
            TESTING = 0,
            TRAIN = 1
        }

        public class ExamMemory
        {
            public int nCurrentQuestion;
            public List<string> vecQ { get; set; } = new List<string>();
            public List<string> vecA { get; set; } = new List<string>();
            public Dictionary<int, string> mapChosen { get; set; } = new Dictionary<int,string>();

            public string[] vecAnswerKey;
            public bool fTesting;
            public ExamMode ExamMode;
            public int nTrainingQuestionsTaken;
            public int nTestingQuestionsTaken;
            public double nTrainingScore;
            public double nTestingScore;
            public string Course;
            public int StartTime;
        };

        public UnivFinalExam()
        {
            InitializeComponent();
        }

        public void StartFinalExam(string ExamName)
        {
            _finalExam = ExamName;
            this.Show();
            Page_Load();
        }


        private ExamMemory _examMemory = null;
        private string _finalExam = String.Empty;
        protected void InitializeTest()
        {


            string sPath = System.IO.Path.Combine(Wisej.Web.Application.MapPath("wwwroot"), "Univ", _finalExam + "_key.xml");

            string sExam = System.IO.File.ReadAllText(sPath);


            string sAnswerKey = Utils.ExtractXML2(sExam, "<KEY>", "</KEY>");
            if (sAnswerKey == String.Empty)
            {
                lblGrade.Text = "Answer key missing";
                return;
            }

            _examMemory = new ExamMemory();

            _examMemory.vecAnswerKey = sAnswerKey.Split(",");

            string sQ = Utils.ExtractXML2(sExam, "<QUESTIONS>", "</QUESTIONS>");
            _examMemory.Course = "Final Exam: " + Utils.ExtractXML2(sExam, "<COURSE>", "</COURSE>");
            _examMemory.vecQ.Clear();
            _examMemory.vecA.Clear();

            string[] vQ = sQ.Split("<QUESTIONRECORD>");
            for (int i = 0; i < (int)vQ.Length; i++)
            {
                string sQ1 = Utils.ExtractXML2(vQ[i], "<Q>", "</Q>");
                string sA1 = Utils.ExtractXML2(vQ[i], "<A>", "</A>");
                if (sQ1 != "" && sA1 != "")
                {
                    _examMemory.vecQ.Add(sQ1);
                    _examMemory.vecA.Add(sA1);
                }
            }
            _examMemory.fTesting = true;
            _examMemory.ExamMode = ExamMode.TESTING;
            _examMemory.StartTime = Utils.UnixTimestamp();
        }

        protected void Page_Load()
        {
            if (_examMemory == null)
            {
                _examMemory = new ExamMemory();

                _examMemory.ExamMode = ExamMode.TRAIN;
                _examMemory.mapChosen = new Dictionary<int, string>();
                _examMemory.vecA = new List<string>();
                _examMemory.vecQ = new List<string>();
                _examMemory.mapChosen.Clear();
                _examMemory.nCurrentQuestion = 0;
                InitializeTest();
            }
            this.Text = _examMemory.Course;

            // Load initial values
            string sMode = _examMemory.ExamMode == ExamMode.TRAIN ? "LEARNING MODE" : "TESTING MODE";
            lblTestingMode.Text = sMode;
            lblTestingMode.BackColor = System.Drawing.Color.Yellow;

            string sInfo = "Welcome to your Final Exam, " +
                AppSession.User.NickName + "!";
            
            lblInfo.Text = sInfo;
            lblInfo.BackColor = System.Drawing.Color.DarkGray;

            PopulateQuestion();
            AfterPopulatingQuestion();
        }
        private void Refresh()
        {
            PopulateQuestion();
            AfterPopulatingQuestion();
        }

        public void DisplayMessagePage(string sTitle, string sBody)
        {
            this.Text = sTitle;
            this.Show();
            Application.Update(this);

        }

        private void btnNext_Click(object sender, EventArgs ea)
        {
            UnivStoreAnswer();
            ExamMemory e = _examMemory;
            e.nCurrentQuestion++;
            if (e.nCurrentQuestion > e.vecQ.Count - 1)
            {
                e.nCurrentQuestion = e.vecQ.Count - 1;
            }
            Refresh();
        }

        private void btnGrade_Click(object sender, EventArgs e)
        {
            string sResults = ShowResults();
            MessageBox.Show(sResults, "Final Exam Results");
        }

        private void btnBack_Click(object sender, EventArgs ea)
        {
            ExamMemory e = _examMemory;
            UnivStoreAnswer();
            e.nCurrentQuestion--;
            if (e.nCurrentQuestion < 0)
            {
                e.nCurrentQuestion = 0;
            }
            Refresh();

        }

        private void btnSwitch_Click(object sender, EventArgs ea)
        {
            ExamMemory e = _examMemory;
            if (!e.fTesting)
            {
                e.fTesting = true;
            }
            if (e.ExamMode == ExamMode.TESTING)
            {
                e.ExamMode = ExamMode.TRAIN;
            }
            else
            {
                e.ExamMode = ExamMode.TESTING;
            }
            Refresh();

        }

        private void UnivStoreAnswer()
        {
            string sChosen = GetChosenAnswer();
            RecordAnswer(sChosen);
        }
        private string GetChosenAnswer()
        {
            if (rbAnswerA.Checked) return "A";
            if (rbAnswerB.Checked) return "B";
            if (rbAnswerC.Checked) return "C";
            if (rbAnswerD.Checked) return "D";
            return "?";
        }

        string ExtractAnswer(string sLetter)
        {
            string[] vAnswers = _examMemory.vecA[_examMemory.nCurrentQuestion].Split("|");

            if (sLetter == "A")
            {
                return vAnswers[0];
            }
            else if (sLetter == "B")
            {
                return vAnswers[1];
            }
            else if (sLetter == "C")
            {
                return vAnswers[2];
            }
            else if (sLetter == "D")
            {
                return vAnswers[3];
            }
            return "N/A";
        }

        void StripNumber()
        {
            string sSource = _examMemory.vecQ[_examMemory.nCurrentQuestion];
            int pos = sSource.IndexOf(".");
            string sPrefix = sSource.Substring(0, pos + 1);
            string sMyQ = sSource.Replace(sPrefix, "");
            sMyQ = sMyQ.Trim();
            int nQN = (int)Utils.GetDouble(sPrefix + "0");
            string sFullQuestion = nQN.ToString() + ". " + sMyQ;
            lblQuestion.Text = sFullQuestion;
        }

        string GetPopUpVerses(string sRange)
        {
            string[] vR = sRange.Split(" ");
            if (vR.Length < 2)
                return "";

            string sBook = vR[0];
            string sChapterRange = vR[1];
            string[] vChap = sChapterRange.Split(":");
            if (vChap.Length < 2)
                return "";

            double nChapter =  Utils.GetDouble(vChap[0]);
            if (nChapter < 1)
                return "";
            string[] vChapRange = vChap[1].Split("-");

            if (vChapRange.Length < 2)
            {
                vChap[1] = vChap[1] + "-" + vChap[1];
                vChapRange = vChap[1].Split("-");
            }
            int nVerseStart = (int)Utils.GetDouble(vChapRange[0]);
            double nVerseEnd = Utils.GetDouble(vChapRange[1]);
            if (nVerseStart < 1 || nVerseEnd < 1)
                return "";

            if (sBook == "I Corinthians")
                sBook = "1 Corinthians"; // Harvest Time format->KJV format
            if (sBook == "I John")
                sBook = "1 John";
            if (sBook == "Corinthians")
                sBook = "1 Corinthians";

            string sShortBook = BibleRef._bible.GetBookByName(sBook);

            string sTotalVerses = sRange + "\r\n";

            for (int j = nVerseStart; j <= nVerseEnd; j++)
            {
                string sVerse = BibleRef._bible.GetVerse(sShortBook, (int)nChapter, j);
                sTotalVerses += sVerse + "\r\n";
            }
            return sTotalVerses;
        }


        string ScanAnswerForPopUpVerses(string sRefText)
        {
            string[] vSourceScripture = sRefText.Split(" ");
            string sExpandedAnswer = "";
            for (int i = 0; i < (int)vSourceScripture.Length - 1; i++)
            {
                string sScrip = vSourceScripture[i] + " " + vSourceScripture[i + 1];
                string sExpandedVerses = GetPopUpVerses(sScrip);
                if (sExpandedVerses != "")
                {
                    sExpandedAnswer += sExpandedVerses + "\r\n\r\n";
                }
            }
            return sExpandedAnswer;
        }



        void PopulateQuestion()
        {
            if (_examMemory.nCurrentQuestion > _examMemory.vecA.Count)
            {
                lblGrade.Text = "FinalExam::Error Size too small";
                return;
            }

            string[] vAnswers = _examMemory.vecA[_examMemory.nCurrentQuestion].Split("|");
            if (vAnswers.Length > 3)
            {
                rbAnswerA.Text = vAnswers[0];
                rbAnswerB.Text = vAnswers[1];
                rbAnswerC.Text = vAnswers[2];
                rbAnswerD.Text = vAnswers[3];
                //radioAnswerC.Visible = true;
                //radioAnswerD.Visible = true;
            }
            else if (vAnswers.Length > 1)
            {
                rbAnswerA.Text = vAnswers[0];
                rbAnswerB.Text = vAnswers[1];
                rbAnswerC.Text = String.Empty;
                rbAnswerD.Text = String.Empty;
                //radioAnswerC.Visible = false;
                //radioAnswerD.Visible = false;
            }


            rbAnswerA.Checked = false;
            rbAnswerB.Checked = false;
            rbAnswerC.Checked = false;
            rbAnswerD.Checked = false;

            string sChosen = "";
            _examMemory.mapChosen.TryGetValue(_examMemory.nCurrentQuestion, out sChosen);

            if (sChosen == "A")
            {
                rbAnswerA.Checked = true;
            }
            else if (sChosen == "B")
            {
                rbAnswerB.Checked = true;
            }
            else if (sChosen == "C")
            {
                rbAnswerC.Checked = true;
            }
            else if (sChosen == "D")
            {
                rbAnswerD.Checked = true;
            }

            if (sChosen == "")
            {
                //ResetRadios();
            }

            StripNumber();

            if (_examMemory.ExamMode == ExamMode.TESTING)
            {
                // TEST mode
                txtAnswer.Text = String.Empty;
            }
            else
            {
                // In Training Mode, if we have any bible verses in the answer, lets include the actual scripture to help the student:
                string sExpandedAnswer = ExtractAnswer(_examMemory.vecAnswerKey[_examMemory.nCurrentQuestion]);
                string sRefText = sExpandedAnswer + " " + _examMemory.vecQ[_examMemory.nCurrentQuestion];
                string sBiblicalRefs = ScanAnswerForPopUpVerses(sRefText);
                sExpandedAnswer += "\r\n\r\n" + sBiblicalRefs;
                txtAnswer.Text = sExpandedAnswer;
            }
            string sCaption = _examMemory.ExamMode == ExamMode.TRAIN ? "Switch to TEST Mode" : "Switch to REVIEW Mode";
            btnSwitch.Text = sCaption;
        }

        private double CalculateScores()
        {
            ExamMemory e = _examMemory;
            double nTotalCorrect = 0;
            double nTaken = 0;
            for (int i = 0; i < e.vecAnswerKey.Length; i++)
            {
                string sChosen = "";
                e.mapChosen.TryGetValue(i, out sChosen);
                double nCorrect = e.vecAnswerKey[i] == sChosen ? 1 : 0;
                nTotalCorrect += nCorrect;
                if (sChosen != "")
                {
                    nTaken++;
                }
            }
            e.nTestingQuestionsTaken = (int)nTaken;
            double nScore = nTotalCorrect / (e.vecAnswerKey.Length + .001);
            return nScore;
        }

        private void ClearTestResults()
        {
            ExamMemory e = _examMemory;
            e.nTrainingQuestionsTaken = 0;
            e.nTestingQuestionsTaken = 0;
            e.nTrainingScore = 0;
            e.nTestingScore = 0;
        }
        private string ShowResults()
        {
            ExamMemory e = _examMemory;
            e.fTesting = false;
            double nTestingPct = CalculateScores();
            string sSummary = "Congratulations!";
            sSummary += "<br>You worked through " + e.nTestingQuestionsTaken.ToString()
                + ", and your score is " + Math.Round(nTestingPct * 100, 2).ToString() + "%! ";
            sSummary += "<br>Please come back and see us again. ";
            // Clear the results so they can start again if they want:
            ClearTestResults();
            return sSummary;
        }

        private void RecordAnswer(string sChosen)
        {
            // should be a,b,c,d or blank
            ExamMemory e = _examMemory;
            e.mapChosen[e.nCurrentQuestion] = sChosen;
     
            double nTestPct = Grade();
            if (e.ExamMode == ExamMode.TESTING)
            {
                e.nTrainingQuestionsTaken++;
                e.nTrainingScore += nTestPct;
            }
            // Score the current Testing session
            if (e.ExamMode == ExamMode.TRAIN)
            {
                e.nTestingQuestionsTaken++;
                e.nTestingScore += nTestPct;
            }
        }

        public double Grade()
        {
            string sChosen = "";
            ExamMemory e = _examMemory;
            e.mapChosen.TryGetValue(e.nCurrentQuestion, out sChosen);
            double nCorrect = (e.vecAnswerKey[e.nCurrentQuestion] == sChosen) ? 1 : 0;
            return nCorrect;
        }

        protected void AfterPopulatingQuestion()
        {
            ExamMemory e = _examMemory;
            double nCorrect = Grade();
            if (e.ExamMode == ExamMode.TESTING)
            {
                lblGrade.Text = String.Empty;
            }
            else
            {
                string sChosen = "";
                bool fGot = e.mapChosen.TryGetValue(e.nCurrentQuestion, out sChosen);
                if (fGot)
                {
                    string sCorrNarr = nCorrect == 1 ? "Correct" : "Incorrect";
                    lblGrade.Text = sCorrNarr;
                    lblGrade.BackColor = System.Drawing.Color.Red;
                }
                else
                {
                    lblGrade.Text = String.Empty;
                }
            }
            lblTestingMode.Text = e.ExamMode == ExamMode.TESTING ? "Test Mode" : "Review Mode";
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            int nElapsed = Utils.UnixTimestamp() - _examMemory.StartTime;
            int nMins = 0;
            int nSeconds = nElapsed;
            if (nElapsed > 60)
            {
                nMins = nElapsed / 60;
                nSeconds = nElapsed - (nMins * 60);
            }
            lblElapsed.Text = string.Format("{0:D2}", nMins) + ":" + String.Format("{0:D2}", nSeconds);

        }
    }
}
