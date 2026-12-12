using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BMSCommon.Model
{


	public static class ChartROI
	{
		public static double NetLiq = 0;
		public static double Bank = 200000;
		public static double SharesOwned = 0;
		public static double PL = 0;

		public static void ExecuteTrade(double nTargetShareCount, double nPrice, DateTime dt)
		{
			double nExecAmt = nTargetShareCount - SharesOwned;
			SharesOwned = nTargetShareCount;
			double nTheoSale = nPrice * SharesOwned;
			double nCost = nPrice * nExecAmt;
			NetLiq = nTheoSale - nCost;
			Bank += -1 * nCost;
		}
	}

	public class MACD
	{
		public double DMA26 = 0;
		public double DMA12 = 0;
		public double DMA = 0;
		public double DMA21 = 0;
		public double BollingerLowerBand = 0;
		public double BollingerUpperBand = 0;
		public double KeltnerUpperBand = 0;
		public double KeltnerLowerBand = 0;
		public double StdDev = 0;
		public double KeltnerTrueRange = 0;
		public DateTime Date;
		public double Price = 0;

		public double TTMSqueeze = 0;
		public bool InTTMSqueeze = false;
		public double HighPrice = 0;
		public double LowPrice = 0;
	}



	public class VIX
	{
		//2005-2023
		public static string RFRRates = "4.5,5,4.5,3.6,2.1,2.6,2.5,2.7,2.4,2.1,1.7,2.3,3.1,2.0,1.5,.7,1.5,3.3,4.0,5.0";


		internal static Dictionary<DateTime, double> dictVix = new Dictionary<DateTime, double>();
		internal static Dictionary<DateTime, double> dictSpy = new Dictionary<DateTime, double>();
		internal static Dictionary<DateTime, MACD> dictMACD = new Dictionary<DateTime, MACD>();
		internal static Dictionary<int, double> dictRFR = new Dictionary<int, double>();
		//internal static OptionAnalysis _vix = new OptionAnalysis();
		//internal static OptionAnalysis _spy = new OptionAnalysis();
		private static bool fVIXInitialized = false;
		private static bool fDMAInitialized = false;
		

		public static void MemorizeVix()
		{
			string sPath = "c:\\integrations\\vix.csv";
			string sData = System.IO.File.ReadAllText(sPath);
			string[] vData = sData.Split("\r\n");
			for (int i = 0; i < vData.Length;i++)
			{
				string sRow = vData[i];
				DateTime dt = sRow[0].ToDateOnly();
				Double nPrice = sRow[1].ToDouble();
				dictVix[dt] = nPrice;
			}
		}

		public static double GetVix(DateTime dt)
		{
			if (!fVIXInitialized)
			{
				MemorizeVix();
				fVIXInitialized = true;
			}
			for (int i = 0; i < 8; i++)
			{
				DateTime dtModified = dt.AddDays(i);
				double nPrice = 0;
				bool fGot = dictVix.TryGetValue(dtModified, out nPrice);
				if (fGot) return nPrice;
			}
			return 0;
		}

		/*
		public VIX( dtVIX)
		{
			//dtVix contains the query for SPY & Vix 
			fVIXInitialized = true;
			for (int i = 0; i < dtVIX.Rows.Count; i++)
			{
				DateTime dt = Convert.ToDateTime(dtVIX.Rows[i]["DataDate"]);
				double nPrice = dtVIX.Rows[i]["ULPrice"].AsDouble();
				string sSymbol = dtVIX.Rows[i]["Symbol"].ToString();
				if (sSymbol=="SPY")
				{
					dictSpy[dt] = nPrice;
				}
				else if (sSymbol=="VIX")
				{
					dictVix[dt] = nPrice;
				}

			}

		}
		public double GetVIX(DateTime dt)
		{
			
			double nPrice = 0;
			for (int i = 0; i < 18; i++)
			{
				dictVix.TryGetValue(dt.AddDays(i), out nPrice);
				if (nPrice != 0)
					break;
			}
			return nPrice;
		}
		*/

		public double GetSpyULPrice(DateTime dt)
		{
			double nPrice = 0;
			for (int i = 0; i < 18; i++)
			{
				dictSpy.TryGetValue(dt.AddDays(i), out nPrice);
				if (nPrice != 0)
					break;
			}
			return nPrice;
		}


		public double GetCostOfCarry(double nStrike, DateTime dtExpiration, DateTime dtAnalysisDate)
		{
			double nRFR = GetRFR(dtExpiration);
			TimeSpan tsLeft = dtExpiration.Subtract(dtAnalysisDate);
			double nAnnualizedCOC = nStrike * 100 * (nRFR / 100);
			double nCOC = (nAnnualizedCOC / 365) * (tsLeft.TotalDays + .01);
			return nCOC / 100.01;
		}
		public double GetRFR(DateTime dt)
		{
			string[] s = RFRRates.Split(",");
			int pos = dt.Year - 2005;
			if (pos < 0 || pos > (s.Length - 1))
				return 0;
			double nRFR = s[pos].ToDouble();
			return nRFR;
		}

		private double GetSecurityMA(int period, DateTime dt)
		{
			double nAvg = 0;
			int nCt = 0;
			for (int i = -1 * period; i <= 0; i++)
			{
				DateTime nAnalDt = dt.AddDays(i);
				double nPrice = GetSpyULPrice(nAnalDt);
				if (nPrice > 0)
				{
					nAvg += nPrice;
					nCt++;
				}
			}
			return nAvg / (nCt + .01);
		}

		private double GetSecurityHi(int period, DateTime dt)
		{
			double nHi = 0;
			for (int i = -1 * period; i <= 0; i++)
			{
				DateTime nAnalDt = dt.AddDays(i);
				double nPrice = GetSpyULPrice(nAnalDt);
				if (nPrice > 0)
				{
					if (nPrice > nHi)
						nHi = nPrice;
				}
			}
			return nHi;
		}
		private double GetSecurityLo(int period, DateTime dt)
		{
			double nLo = 9999999;
			for (int i = -1 * period; i <= 0; i++)
			{
				DateTime nAnalDt = dt.AddDays(i);
				double nPrice = GetSpyULPrice(nAnalDt);
				if (nPrice > 0)
				{
					if (nPrice < nLo)
						nLo = nPrice;
				}
			}
			return nLo;
		}

		private double GetSecurityTrueRange(int period, DateTime dt)
		{
			double nWidth = 0;
			int nCt = 0;
			double nRange = 0;
			double nAvg = 0;
			double nLast = 0;
			for (int i = -1 * period; i <= 0; i++)
			{
				DateTime nAnalDt = dt.AddDays(i);
				double nPrice = GetSpyULPrice(nAnalDt);
				if (nPrice > 0)
				{
					nWidth = Math.Abs(nLast - nPrice);
					if (nLast > 0 && nWidth > 0)
					{
						nRange += nWidth;
						nCt++;

					}
					nLast = nPrice;
				}
			}
			nAvg = nRange / (nCt + .01);
			return nAvg;
		}

		private double GetSecurityStdDev(int period, DateTime dt)
		{
			List<double> nList = new List<double>();
			for (int i = -1 * period; i <= 0; i++)
			{
				DateTime nAnalDt = dt.AddDays(i);
				double nPrice = GetSpyULPrice(nAnalDt);
				if (nPrice > 0)
				{
					nList.Add(nPrice);
				}
			}
			double nStd = MyObjectExtensions.StdDev(nList);
			return nStd;
		}

		public static double Avg(double n1, double n2)
		{
			double n3 = (n1 + n2) / 2;
			return n3;
		}

		private static double sma(double[] x, int mlen)
		{
			double nTotal = 0;
			int nCt = 0;
			for (int i = 0; i < x.Length; i++)
			{
				nTotal += x[i];
				nCt++;
				if (nCt >= mlen)
					break;
			}
			double nAvg = nTotal / (nCt + .01);
			return nAvg;
		}
		static float correlationCoefficient(double[] X, double[] Y, int n)
		{
			double sum_X = 0, sum_Y = 0, sum_XY = 0;
			double squareSum_X = 0, squareSum_Y = 0;

			for (int i = 0; i < n; i++)
			{
				// sum of elements of array X.
				sum_X = sum_X + X[i];

				// sum of elements of array Y.
				sum_Y = sum_Y + Y[i];

				// sum of X[i] * Y[i].
				sum_XY = sum_XY + X[i] * Y[i];

				// sum of square of array elements.
				squareSum_X = squareSum_X + X[i] * X[i];
				squareSum_Y = squareSum_Y + Y[i] * Y[i];
			}

			// use formula for calculating correlation 
			// coefficient.
			float corr = (float)(n * sum_XY - sum_X * sum_Y) /
						 (float)(Math.Sqrt((n * squareSum_X -
						 sum_X * sum_X) * (n * squareSum_Y -
						 sum_Y * sum_Y)));

			return corr;
		}

		private static double stdev(double[] x)
		{

			double nStd = MyObjectExtensions.StdDev(x);
			return nStd;
		}

		private static double PineLinReg2(double[] src, int len, int offset = 0)
		{
			//pine_linreg(src, len, offset = 0) =>
			// These are constants, we need to calculate them only on the 1st bar
			double x_sum = 0;
			double xx_sum = 0;
			for (int i = 0; i < len - 1; i++)
			{
				x_sum += i;
				xx_sum += i * i;
			}
			double y_sum = 0;
			for (int i = 0; i < len - 1; i++)
			{
				y_sum += src[i];
			}
			double xy_sum = 0;
			for (int i = len - 1; i >= 0; i--)
			{
				xy_sum += i * src[len - 1 - i];
			}    // slope
			double slope = (len * xy_sum - x_sum * y_sum) / (len * xx_sum - x_sum * x_sum);
			double intercept = (y_sum - slope * x_sum) / len;

			double linreg = intercept + slope * (len - 1 - offset);
			return linreg;
		}

		private static double[] LinReg(double[] x, double[] y, int mLen)
		{
			//x is param 1, y is close
			//y = close
			double x_ = sma(x, mLen);
			double y_ = sma(y, mLen);
			double mx = stdev(x);
			double my = stdev(y);
			double c = correlationCoefficient(x, y, mLen);
			double slope = c * (my / mx);
			double inter = y_ - slope * x_;
			double[] reg = new double[mLen];
			for (int i = 0; i < mLen; i++)
			{
				reg[i] = x[i] * slope + inter;
			}
			return reg;
		}
		private void CalculateMACD()
		{
			//one for volume, one for cheapness, one for volatility?  (Straddle, calendar, long/short)

			// 26 & 12 MACD lines
			if (fDMAInitialized) return;

			List<double> lPrices = new List<double>();
			double squeeze1 = 0;


			foreach (KeyValuePair<DateTime, double> entry in dictSpy)
			{
				DateTime dtAnal = entry.Key;
				MACD m = new MACD();

				m.DMA26 = GetSecurityMA(26 * 7, dtAnal);
				m.DMA12 = GetSecurityMA(12 * 7, dtAnal);
				m.DMA = m.DMA12 - m.DMA26;

				m.DMA21 = GetSecurityMA(20 * 1, dtAnal);
				m.StdDev = GetSecurityStdDev(20 * 1, dtAnal);

				//upper bollinger band is 2StdDevs above DMA21, and lower bollinger band is 2StdDevs below DMA21.
				m.BollingerLowerBand = m.DMA21 - (2 * m.StdDev);
				m.BollingerUpperBand = m.DMA21 + (2 * m.StdDev);
				//keltner channels - the middle line is the 21dayDMA (Simple moving avg), Upper channel = 20day EMA + (2 * ATR(10)), lazybear = 1.5*ATR(10)
				// Lower channel: 20day EMA minus (2*ATR(10)). ATR = Avg True Range.
				m.KeltnerTrueRange = GetSecurityTrueRange(20 * 1, dtAnal);

				m.KeltnerUpperBand = m.DMA21 + (m.KeltnerTrueRange * 1.5);
				m.KeltnerLowerBand = m.DMA21 - (m.KeltnerTrueRange * 1.5);
				m.Date = dtAnal;
				m.Price = entry.Value;
				m.InTTMSqueeze = m.BollingerLowerBand > m.KeltnerLowerBand && m.BollingerUpperBand < m.KeltnerUpperBand;
				m.HighPrice = GetSecurityHi(20 * 1, dtAnal);
				m.LowPrice = GetSecurityLo(20 * 1, dtAnal);
				lPrices.Add(m.Price);
				double[] historicalPrices = new double[20];
				double[] reg = new double[20];
				if (lPrices.Count > 20)
				{
					for (int i = 0; i < 20; i++)
					{
						historicalPrices[i] = lPrices[lPrices.Count - i - 1];
						reg[i] = historicalPrices[i] - Avg(Avg(m.HighPrice, m.LowPrice), m.DMA21);
					}

					double nTargetShareCount = -1 * squeeze1 * 1000;


					//ChartROI.ExecuteTrade(nTargetShareCount, m.Price, m.Date);

					m.TTMSqueeze = PineLinReg2(reg, 20, 0);



					if (m.InTTMSqueeze)
					{
						m.TTMSqueeze = 100;
						nTargetShareCount = -1 * squeeze1 * 4000;
						ChartROI.ExecuteTrade(nTargetShareCount, m.Price, m.Date);

					}
					if (m.Date.ToShortDateString() == "6/29/2018")
					{
						nTargetShareCount = 0;
						ChartROI.ExecuteTrade(nTargetShareCount, m.Price, m.Date);

					}
				}

				for (int i = 0; i <= 7; i++)
				{
					DateTime dt5 = dtAnal.AddDays(-1 * i);

					if (!dictMACD.ContainsKey(dt5))
					{
						dictMACD.Add(dt5, m);
					}
					//                    dictMACD[] = m;

				}
			}
			fDMAInitialized = true;

		}
		public MACD GetMACD(DateTime dt)
		{
			CalculateMACD();
			MACD m = new MACD();
			dictMACD.TryGetValue(dt, out m);
			return m;
		}

	}

}
