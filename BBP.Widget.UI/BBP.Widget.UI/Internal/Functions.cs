using Microsoft.Ajax.Utilities;
using System;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace BBP.WIDGET.UI
{

    
    public enum PasswordScore
    {
        Blank = 0,
        VeryWeak = 1,
        Weak = 2,
        Medium = 3,
        Strong = 4,
        VeryStrong = 5
    }

    public static class PasswordAdvisor
    {
        public static PasswordScore CheckStrength(string password)
        {
            int score = 0;
            if (string.IsNullOrEmpty(password)) return PasswordScore.Blank;
            if (password.Length < 4) return PasswordScore.VeryWeak;

            if (password.Length >= 8) score++;
            if (password.Length >= 11) score++;
            if (Regex.IsMatch(password, @"\d")) score++;
            if (Regex.IsMatch(password, @"[a-z]") && Regex.IsMatch(password, @"[A-Z]")) score++;
            if (Regex.IsMatch(password, @"[!@#$%^&*?_~\-£()]")) score++;

            return (PasswordScore)score;
        }
    }

    public static class Utils
    {
        
        public static string ExtractXML2(string sData, string sStartKey, string sEndKey)
        {
            if (sData == null)
                return string.Empty;

            int iPos1 = (sData.IndexOf(sStartKey, 0) + 1);
            if (iPos1 < 1)
                return string.Empty;

            iPos1 = (iPos1 + sStartKey.Length);
            int iPos2 = (sData.IndexOf(sEndKey, (iPos1 - 1)) + 1);
            if ((iPos2 == 0))
            {
                return String.Empty;
            }
            string sOut = sData.Substring((iPos1 - 1), (iPos2 - iPos1));
            return sOut;
        }
        public static double GetDouble(object o)
        {
            try
            {
                if (o == null) return 0;
                if (o.ToString() == String.Empty) return 0;
                double d = Convert.ToDouble(o.ToString());
                return d;
            }
            catch (Exception)
            {
                // Someone probably entered letters here
                return 0;
            }
        }
        public static int UnixTimestamp()
        {
            Int32 unixTimestamp = (Int32)(DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;
            return unixTimestamp;
        }
        public static DateTime GetLastFriday()
        {
            DateTime dtStart = DateTime.Now;
            for (int i = 0; i < 14; i++)
            {
                if (dtStart.DayOfWeek == DayOfWeek.Friday)
                {
                    return Utils.ToDtTmMidnight(dtStart);
                }
                dtStart = dtStart.AddDays(-1);
            }
            return dtStart;
        }
        public static DateTime ToDtTmMidnight(DateTime dt)
        {
            DateTime dtOut = new DateTime(dt.Year, dt.Month, dt.Day);
            return dtOut;
        }

        public static string GetGospelContentFromFile(string sType)
        {
            string sPath = System.IO.Path.Combine(Wisej.Web.Application.MapPath("wwwroot"), "media/JesusChrist/" + sType + ".htm");

            if (sType.ToLower().Contains("anr"))
            {
                return "404";
            }
            if (!System.IO.File.Exists(sPath))
            {
                return "404";
            }

            string sData = System.IO.File.ReadAllText(sPath, Encoding.Default);
            sData = sData.Replace("”", "\"");
            char z = sData[167];
            int n1 = (int)z;
            char apostrophe = (char)"'"[0];
            sData = sData.Replace((char)0xfffd, apostrophe);
            return sData;
        }
    }

    public static class MoreExtensions
    {
        public static string GetValue(this string s, string sElementName)
        {
            string sV = Utils.ExtractXML2(s, sElementName + "=\"", "\"");
            return sV;
        }
        public static string[] Split2(this string s, string delim)
        {
            string[] parts = s.Split(new string[] { delim }, StringSplitOptions.RemoveEmptyEntries);
            return parts;
        }

        public static double ToDouble(this BigInteger bi)
        {
            double n = (double)bi;
            return n;
        }
        public static double ToDouble18(this BigInteger bi, int places)
        {
            double n = (double)bi / 1000000000000000000;
            n = Math.Round(n, places);
            return n;
        }
        public static double ToDouble19(this BigInteger bi, int places)
        {
            double n = (double)bi / 10000000000000000000;
            n = Math.Round(n, places);
            return n;
        }

        public static DateTime FromUnixTimeStamp1(this int Timestamp)
        {
            // Returns UTC (2026-12-12: was adding the server's offset twice, see BMSCommon.Common.FromUnixTimeStamp).
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(Timestamp);
        }

        public static string FromUnixTimeStamp(this int Timestamp)
        {
            DateTime dtStamp = FromUnixTimeStamp1(Timestamp);
            return dtStamp.ToString("MM/dd/yyyy");
        }

    }
    public class Functions
    {



        public static DateTime ThirdFriday(DateTime dt)
        {
            string sStart = dt.Month.ToString() + "/1/" + dt.Year.ToString();
            DateTime dtStart = Convert.ToDateTime(sStart);
            int iCt = 0;
            for (int i = 0; i < 30; i++)
            {
                DateTime newDate = dtStart.AddDays(i);
                if (newDate.DayOfWeek == DayOfWeek.Friday)
                {
                    iCt++;
                    if (iCt == 3)
                    {
                        if (newDate == Convert.ToDateTime("6-19-2026"))
                        {
                            newDate = Convert.ToDateTime("6-18-2026");
                        }

                        return newDate;
                    }
                }
            }
            return dt;
        }

        public static void LogIt(string sMsg)
        {
            try
            {
                string sPath = "widget.log";
                string sLine = DateTime.Now.ToString() + ": " + sMsg;
                System.IO.File.AppendAllText(sPath, sLine + Environment.NewLine);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                BMSCommon.Common.Log(sMsg);
            }
        }
        
    }
}
