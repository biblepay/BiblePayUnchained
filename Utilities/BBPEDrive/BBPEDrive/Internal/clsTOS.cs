using OptionsShared.Model;
using OptionsShared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPDrive.Internal
{
    public class ThinkOrSwimETL
    {
        public static string GetTOSXML(Trade t, int nSerialNo)
        {
            string sOut = "";
            if (t.TradesOpening.Count > 4)
            {
                // split into two
                int nNumOfRows = t.TradesOpening.Count / 2;
                for (int i = 0; i <= 1; i++)
                {
                    Trade tDummy = new Trade();
                    int nStart = i == 0 ? 0 : nNumOfRows;
                    int nEnd = nStart + nNumOfRows-1;
                    for (int j = nStart; j <= nEnd; j++)
                    {
                        tDummy.TradesOpening.Add(t.TradesOpening[j]);
                    }
                    string sData = GetTOSXMLInner(tDummy, nSerialNo + nStart);
                    sOut += sData + "\r\n";

                }
            }
            else
            {
                return GetTOSXMLInner(t, nSerialNo);
            }
            return sOut;
        }




        private static Trade GetDiagonal()
        {
            Trade t = new Trade();
            Price p0 = new Price();
            p0.Strike = 500;
            p0.Symbol = "SPY";
            p0.Type = "PUT";
            p0.Quantity = -1;
            string sJUL = "7-1-2025";
            string sAug = "8-1-2025";
            string sSep = "9-1-2025";
            p0.Expiration = Price.ThirdFriday(sJUL.ToDateTime());
            Price p1 = new Price();
            p1.Strike = 505;
            p1.Symbol = "SPY";
            p1.Type = "PUT";
            p1.Quantity = 1;
            t.Quantity = 1;
            p1.Expiration = Price.ThirdFriday(sAug.ToDateTime());
            t.TradesOpening.Add(p0);
            t.TradesOpening.Add(p1);
            return t;
        }
        private static Trade GetButterfly()
        {
            Trade t = new Trade();
            t.Quantity = 1;

            Price p0 = new Price();
            p0.Strike = 500;
            p0.Symbol = "SPY";
            p0.Type = "PUT";
            p0.Quantity = 1;
            string sJUL = "7-1-2025";
            string sAug = "8-1-2025";
            string sSep = "9-1-2025";
            p0.Expiration = Price.ThirdFriday(sJUL.ToDateTime());
            Price p1 = new Price();
            p1.Strike = 540;
            p1.Symbol = "SPY";
            p1.Type = "PUT";
            p1.Quantity = 1;
            p1.Expiration = Price.ThirdFriday(sAug.ToDateTime());
            Price p2 = new Price();
            p2.Expiration = Price.ThirdFriday(sSep.ToDateTime());
            p2.Quantity = -2;
            p2.Type = "PUT";
            p2.Symbol = "SPY";
            p2.Strike = 520;
            t.TradesOpening.Add(p0);
            t.TradesOpening.Add(p1);
            t.TradesOpening.Add(p2);
            return t;

        }


        private static Trade GetIron()
        {
            Trade t = new Trade();
            t.Quantity = -1;

            Price p0 = new Price();
            p0.Strike = 610;
            p0.Symbol = "SPY";
            p0.Type = "CALL";
            p0.Quantity = 5;
            string sJUL = "7-1-2025";
            string sAug = "8-1-2025";
            string sSep = "9-1-2025";
            p0.Expiration = Price.ThirdFriday(sJUL.ToDateTime());

            Price p1 = new Price();
            p1.Strike = 510;
            p1.Symbol = "SPY";
            p1.Type = "CALL";
            p1.Quantity = -5;
            p1.Expiration = Price.ThirdFriday(sAug.ToDateTime());

            Price p2 = new Price();
            p2.Expiration = Price.ThirdFriday(sSep.ToDateTime());
            p2.Quantity = 5;
            p2.Type = "PUT";
            p2.Symbol = "SPY";
            p2.Strike = 500;

            Price p3 = new Price();
            p3.Expiration = Price.ThirdFriday(sSep.ToDateTime());
            p3.Quantity = -5;
            p3.Type = "PUT";
            p3.Strike = 600;

            t.TradesOpening.Add(p0);
            t.TradesOpening.Add(p1);
            t.TradesOpening.Add(p2);
            t.TradesOpening.Add(p3);

            return t;

        }

        // Converts a class Option Price to a TOS compatible XML
        public static void MockConvert()
        {

            Trade tDiag = GetDiagonal();
            string sXML = GetTOSXML(tDiag, 1001);
            Trade tButter = GetButterfly();
            string sXML2 = GetTOSXML(tButter, 1002);


            Trade tBox = GetIron();
            string sXML3 = GetTOSXML(tBox, 1003);


            // BUTTERFLY




        }
    }
}
