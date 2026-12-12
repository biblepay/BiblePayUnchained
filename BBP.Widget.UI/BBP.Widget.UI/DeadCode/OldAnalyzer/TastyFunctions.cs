using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBPModelShared.Analysis;
using BMSCommon;
using System;
using System.Collections.Generic;
using System.Linq;
//using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI.BL
{
    public class TastyFunctions
    {
        private static double CalcTotalPositionPrice(AnalysisPosition a)
        {
            double nTotalLong = 0;
            double nTotalShort = 0;
            double nTotalPrice = 0;
            double nFirstShortLeg = 0;
            double nFirstLongLeg = 0;
            for (int i = 0; i < a.Legs.Count; i++)
            {
                PriceB p = a.Legs[i];
                if (p.Quantity > 0)
                {
                    nTotalLong += p.Quantity;
                    nFirstLongLeg = p.Quantity;
                }
                nTotalPrice += p.MidPrice * p.Quantity;
            }
            for (int i = 0; i < a.Legs.Count; i++)
            {
                PriceB p = a.Legs[i];

                if (p.Quantity < 0)
                {
                    nTotalShort += p.Quantity;
                    nFirstShortLeg = p.Quantity;
                }
            }
            double nDiv = nTotalLong / nTotalShort;
            if (Math.Abs(nTotalLong) == Math.Abs(nTotalShort) && Math.Abs(nFirstLongLeg) == Math.Abs(nFirstShortLeg))
            {
                //standard spread.
                nDiv = nTotalLong;
            }

            if (Math.Abs(nFirstShortLeg) * 2 == Math.Abs(nFirstLongLeg))
            {
                //butterfly
            }

            double nPrice = nTotalPrice / nDiv;
            return nPrice;
        }



        public static async Task<AnalysisPosition> ApplyQuotesToAnalysisSpreads(string sSymbol, Panel panelOrders)
        {
            AnalysisPosition apMaster = new AnalysisPosition();
            apMaster.Symbol = sSymbol;

            List<OptionRequest> l = new List<OptionRequest>();
            OptionRequest or00 = new OptionRequest();
            or00.Symbol = sSymbol;
            l.Add(or00);

            foreach (Control c in panelOrders.Controls)
            {
                if (c is UserControlOptionLeg)
                {
                    UserControlOptionLeg ucLeg = (UserControlOptionLeg)c;
                    AnalysisPosition a = ucLeg.GetAnalysisPosition();
                    for (int i = 0; i < a.Legs.Count; i++)
                    {
                        PriceB pLeg = a.Legs[i];
                        OptionRequest or0 = new OptionRequest();
                        or0.Symbol = pLeg.GetOpra();

                        l.Add(or0);
                    }

                }
            }
            TastyMarketData o = await BBPAPI.Interface.Finance.GetMarketData(l);
            TastyMarketDataItem tmdiULPrice = o.items.FirstOrDefault(b => b.symbol == sSymbol);
            if (tmdiULPrice != null)
            {
                apMaster.ulPrice = tmdiULPrice.mid.ToDouble();
            }
            foreach (Control c in panelOrders.Controls)
            {
                string sErr = String.Empty;
                if (c is UserControlOptionLeg)
                {
                    UserControlOptionLeg ucLeg = (UserControlOptionLeg)c;
                    // Set price at the global level.
                    AnalysisPosition a = ucLeg.GetAnalysisPosition();
                    double nTotalPrice = 0;

                    for (int i = 0; i < a.Legs.Count; i++)
                    {
                        PriceB pLeg = a.Legs[i];
                        TastyMarketDataItem tdmi = o.items.FirstOrDefault(b => b.symbol == pLeg.GetOpra());

                        if (tdmi != null)
                        {
                            pLeg.MidPrice = tdmi.mid.ToDouble();
                            double nPric = (pLeg.MidPrice * pLeg.Quantity);
                            nTotalPrice += nPric;
                            pLeg.UnderlyingPrice = tmdiULPrice.mid.ToDouble();
                            pLeg.Volatility = tdmi.volatility.ToDouble();
                            pLeg.Delta = tdmi.delta.ToDouble();
                            pLeg.Theta = tdmi.theta.ToDouble();
                            pLeg.Vega = tdmi.vega.ToDouble();
                            pLeg.Gamma = tdmi.gamma.ToDouble();

                        }
                        else
                        {
                            sErr += "** " + pLeg.Strike.ToString() + " empty ";

                        }
                        apMaster.Legs.Add(pLeg);

                    }
                    // todo - figure how to divide the quantity by the fully divisible quantity here.
                    //double nLegPrice = nTotalPrice / Math.Abs(a.Legs[0].Quantity);
                    double nLegPrice = CalcTotalPositionPrice(a);
                    if (sErr != String.Empty)
                    {
                        nLegPrice = 0;
                    }

                    ucLeg.SetPrice(nLegPrice, sErr);

                }
            }
            return apMaster;

        }

    }
}
