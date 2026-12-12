using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Resources;
using BMSCommon;
using NBitcoin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Wisej.Core;
using Wisej.Web;
using static BBP.WIDGET.UI.MoreExtensions;

namespace BBP.WIDGET.UI
{
    public partial class BBPUniversity : Form
    {
        public BBPUniversity()
        {
            InitializeComponent();
            Init();
        }

        public class Course
        {
            public int Module { get; set; } = 0;
            public string TrainingURL { get; set; } = String.Empty;
            public string TestURL { get; set; } = String.Empty;
            public string Description { get; set; } = String.Empty;
        }

        private string GetTableForCourse(string sTitle, List<Course> l)
        {
            string sTable = "<table style='border:1px solid black;'><tr><th colspan=10>" + sTitle + "</tr>";
            sTable += "<tr><th>Course No<th>Description<th>Learn<th>Test</tr>";
            int iNum = 0;
            foreach (Course c1 in l)
            {
                iNum++;
                string sTestAnchor = "<a id='Study' data='" + c1.TrainingURL + "' href='NA'>Study</a>";
                string sExamAnchor = "<a id='Exam' data='" + c1.TestURL + "' href='NA'>Final Exam</a>";
                string td = "<tr><td>" + iNum.ToString() + "<td>" + c1.Description + "<td>" + sTestAnchor + "<td>" + sExamAnchor + "</tr>";
                sTable += td;
            }
            sTable += "</table>";
            return sTable;
        }
        private void Init()
        {
            string sPath = System.IO.Path.Combine(Wisej.Web.Application.MapPath("wwwroot"), "Univ", "UnivIntro.txt");
            string sIntro = System.IO.File.ReadAllText(sPath);
            htmlPanel1.Html = sIntro;
            htmlPanel1.Top = -5;
            this.Height = 925;
            htmlPanel2.Height += 50;
            // Course Materials - Module 1 - Introduction to Biblical Studies - 18 Credits

            List<string> lLinks = new List<string>();
            lLinks.Add("1|Univ/Foundations Of Faith.pdf|FoundationsOfFaith|Foundations of Faith stresses the importance of proper spiritual foundations for life and ministry, by focusing on foundations of Christian Faith, identified by Hebrews 6:1 : Repentance, Faith, baptism, laying on of hands, resurrection, and eternal judgement. ");
            lLinks.Add("1|Univ/Creative Bible Study.pdf|CreativeBibleStudy|Creative Bible Study Methods equips students for personal study of the word of God. <br>Students learn how to study the Bible by book, chapter, paragraph, verse and word.  Other methods taught include biographical, devotional, theological, typological and topical.  Special guidelines for studying Bible Poetry and prophecy are presented and students are taught methods of charting and outlining.");
            lLinks.Add("1|Univ/Basic Bible Survey Old Testament.pdf|OTSurvey|Old Testament Survey provides an overview of the Old Testament and outlines each book. ");
            lLinks.Add("1|Univ/Basic Bible Survey New Testament.pdf|NTSurvey|New Testament Survey provides an overview of the New Testament, and outlines each book.");
            //            Course Materials -Module 2 - Applying Biblical Studies Personally - 21 Credits
            lLinks.Add("2|Univ/Developing A Biblical World View.pdf|DevelopingBiblicalWorldView|Developing a Biblical World View examines the Biblical world view from Genesis through Revelation. <br>   God's plan for the nations of the world from the beginning of time is detailed.  Current worldwide spiritual need is also presented. ");
            lLinks.Add("2|Univ/Kingdom Living.pdf|KingdomLiving|Kingdom Living is a course focusing on the Kingdom of God.  The 'Gospel of the Kingdom' shall be preached in all the world before the return of the Lord Jesus Christ <br> (Matthew 24:14). Understanding of Kingdom principles is necessary if one is to spread the Gospel of the Kingdom. <br>         This course focuses on patterns and principles of Kingdom living applicable to life and ministry. ");
            lLinks.Add("2|Univ/Knowing The Voice Of God.pdf|KnowingGodsVoice|Knowing God's Voice explains how God speaks to men today and how to find His general and specific plans for life.  A Christian model for decision making is presented, along with guidelines for overcoming wrong decisions, steps to take if you have missed the will of God, and methods for dealing with questionable practices. <br>");
            lLinks.Add("2|Univ/Ministry Of The Holy Spirit.pdf|HolySpiritMinistry|Ministry of the Holy Spirit focuses on the ministry of the Holy Spirit, spiritual fruit, and spiritual gifts.  Students are guided in discovery of their own spiritual gifts and position of ministry in the Body of Christ.  ");
            lLinks.Add("2|Univ/Spiritual Strategies (Warfare).pdf|SpiritualStrategies|Spiritual Strategies is a Manual of Spiritual Warfare.  This course moves participants beyond the natural world into the realm of the spirit.  Tactics of the enemy are analyzed and strategies of spiritual warfare assuring victory over the principalities and powers of the spirit world are explained. ");
            lLinks.Add("2|Univ/PowerPrinciples.pdf|PowerPrinciples|Power Principles explains how the early church was born in a demonstration of the power of God.  Power principles taught in this course equip students for spiritual harvest and moves them from being spectators to demonstrators of the power of God. ");
            List<Course> myCourses = new List<Course>();

            foreach (string link in lLinks)
            {
                string[] vLink = link.Split2("|");

                Course c = new Course();
                c.Module = vLink[0].ToInt32();
                c.TrainingURL = vLink[1];
                c.TestURL = vLink[2];
                c.Description = vLink[3];
                myCourses.Add(c);
            }


            List<Course> myCourse1 = myCourses.Where(a => a.Module == 1).ToList();
            string tbl1 = GetTableForCourse("Module 1 - Introduction to Biblical Studies - 18 Credits", myCourse1);
            List<Course> myCourse2 = myCourses.Where(a => a.Module == 2).ToList();
            string tbl2 = GetTableForCourse("Module 2 - Applying Biblical Studies Personally - 21 Credits", myCourse2);
            htmlPanel2.Html = tbl1 + "<br><br>" + tbl2;

            // TODO - Add modules 3 & 4 here.

        }

        private void htmlPanel2_ElementClick(object sender, HtmlPanelElementClickArgs e)
        {
            string sAction = e.Element.GetValue("id");
            string sURL = e.Element.GetValue("data");
            if (sAction == "Study")
            {
                Application.SetSessionTimeout(60 * 60);

                string sTitle = sURL.Replace("Univ/", "").Replace(".pdf", "");

                BBPPDFViewer p = new BBPPDFViewer();
                p.DisplayPDF(sTitle, sURL);

            }
            else if (sAction == "Exam")
            {
                Application.SetSessionTimeout(60 * 60);
                UnivFinalExam ufe = new UnivFinalExam();
                ufe.StartFinalExam(sURL);
            }

                
        }
    }
}
