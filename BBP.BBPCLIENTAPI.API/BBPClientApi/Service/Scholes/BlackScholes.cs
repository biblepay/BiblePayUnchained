using OptionsShared.Research.Scholes.Bjerk;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace QFramework
{

	public class BBPOptionsPricingModels
	{

		private static double GetInnerIV(string CallPutFlag, double nUL, double nStrike, double nTime, double nRFR, double nDivYield, bool fEuropean,
			double nStep, double nMidPrice, double nStartVol, double nEndVol)
		{
			//double nLowTolerance = .98;
			//double nHiTolerance = 1.02;
			if (nTime == 0)
			{
				nTime = .0001;
			}
			double nDistance = 99999;
			double nVolOut = 0;
			double nLastPrice = 0;
			int nSteps = 0;
			for (double nVol = nStartVol; nVol < nEndVol; nVol += nStep)
			{
				nSteps++;

				double Price = GetOptionPrice(CallPutFlag, nUL, nStrike, nTime, nRFR, nVol, nDivYield, fEuropean);
				if (  (Price > nMidPrice * .98 && Price < nMidPrice * 1.02) 
					||  ( Price > nMidPrice-.25 && Price < nMidPrice+.25 )   )
				{
					double nTheDistance = Math.Abs(nMidPrice - Price);
					if (nTheDistance < nDistance)
					{
						nDistance = nTheDistance;
						nVolOut = nVol;
					}
				}
				else if (nLastPrice < nMidPrice && nLastPrice > 0 && Price > nMidPrice && Price > 0)
				{
					// Missed it
					double nTheDistance = Math.Abs(nMidPrice - Price);
					if (nTheDistance < nDistance)
					{
						nDistance = nTheDistance;
						nVolOut = nVol;
					}
				}
				else if (Price > nMidPrice && nSteps <= 1)
				{
					double nTheDistance = Math.Abs(nMidPrice - Price);
					if (nTheDistance < nDistance)
					{
						nDistance = nTheDistance;
						nVolOut = nVol;
					}
				}
				nLastPrice = Price;
			}

			// we could not find a price this high
			if (nMidPrice > 0)
			{

				double nRefPrice = GetOptionPrice(CallPutFlag, nUL, nStrike, nTime, nRFR, 9.99, nDivYield, fEuropean);
				if (nRefPrice > 0 && nRefPrice < nMidPrice)
				{
					return 9.99;
				}
				else if (nRefPrice < nMidPrice && nTime < .0002)
				{
					return 9.99;
				}
			}
			
			return nVolOut;
		}

		public static double GetOptionIV(bool fEuropean, double nUL, double nStrike, DateTime dtDataDate, DateTime dtExpiration, string CallPutFlag, double nRFR, double nDivYield, double nMidPrice)
		{
			if (nMidPrice == 0)
			{
				return 0;
			}
			TimeSpan ts = dtExpiration.Subtract(dtDataDate);
			double nDays = Math.Abs(ts.TotalDays);
			double nTime = nDays / 365.01;
			double nRoughVol = GetInnerIV(CallPutFlag, nUL, nStrike, nTime, nRFR, nDivYield, fEuropean, .01, nMidPrice, .01, 9.99);
			if (nRoughVol > 0)
			{
				double nFineVol = GetInnerIV(CallPutFlag, nUL, nStrike, nTime, nRFR, nDivYield, fEuropean, .001, nMidPrice, nRoughVol-.01, nRoughVol+.01);
				return nFineVol;
			}
			else
			{
				if (nStrike < 1)
				{
					return 0;
				}
				throw new Exception("didnt compute iv");
			}
		}

		public class Greeks
		{
			public double Vega { get; set; }
			public double Delta { get; set; }
			public double Theta { get; set; }

		}
		


		private static double GetOptionDaysLeft(DateTime dtDataDate, DateTime dtExpiration)
		{
			TimeSpan ts = dtExpiration.Subtract(dtDataDate);
			double nDays = Math.Abs(ts.TotalDays);
			if (nDays == 0) nDays = .01;
			return nDays;
		}

		public static double GetOptionPrice(string CallPutFlag,double nStock,double nStrike,double nTime,double nRFR,double nVol, double nDivYield, bool fEuropean)
		{
			if (fEuropean)
			{
				EPutCall e = CallPutFlag.ToLower().StartsWith("c") ? EPutCall.Call : EPutCall.Put;
				BinomialTree tree = new BinomialTree(nStock, nStrike, nTime, nVol, nRFR, e, 50);
				double presentValue = Math.Round(tree.OptionValue(), 2);
				double nOut = Math.Round(presentValue, 2);
				return nOut;
			}
			else
			{
				OptionsShared.Research.Scholes.Bjerk.BBPOptionsPricing.PutCallFlag e = CallPutFlag.ToLower().StartsWith("c") ? OptionsShared.Research.Scholes.Bjerk.BBPOptionsPricing.PutCallFlag.Call 
					: OptionsShared.Research.Scholes.Bjerk.BBPOptionsPricing.PutCallFlag.Put;
				double nOut = OptionsShared.Research.Scholes.Bjerk.BBPOptionsPricing.BjerksundStensland(nStrike, nStock, nTime, nVol, nRFR, nDivYield, e);
				return nOut;
			}
		}
		public static bool IsEuropean(string sSymbol)
		{
			if (sSymbol == "NDX" || sSymbol == "SPX" || sSymbol=="$SPX" ||  sSymbol == "VIX")
				return true;
			return false;

		}
		public static double GetOptionPriceUsingDays(string sSymbol, string CallPutFlag, double nStock, double nStrike, double nDays, double nRFR, double nVol, double nDivYield)
		{
			bool fIsEurop = IsEuropean(sSymbol);
			double nPrice = GetOptionPriceUsingDays(CallPutFlag, nStock, nStrike, nDays, nRFR, nVol, nDivYield, fIsEurop);
			return nPrice;
		}
		public static double GetOptionPriceUsingDays(string CallPutFlag, double nStock, double nStrike, double nDays, double nRFR, double nVol, double nDivYield, bool fEuropean)
		{
			double nTime = nDays / 365.01; 
			if (nTime < .01)
			{
				nTime = .01;
			}
			double nOut = GetOptionPrice(CallPutFlag, nStock, nStrike, nTime, nRFR, nVol, nDivYield, fEuropean);
			return nOut;
		}
		public static double GetOptionPriceUsingExp(string CallPutFlag, double nStock, double nStrike, DateTime dtExpiration, 
			double nRFR, double nVol, double nDivYield, bool fEuropean)
		{
			TimeSpan ts = DateTime.Now.Subtract(dtExpiration);
			double nDays = Math.Abs(ts.TotalDays);

			double nTime = nDays / 365.01;
			double nOut = GetOptionPrice(CallPutFlag, nStock, nStrike, nTime, nRFR, nVol, nDivYield, fEuropean);
			return nOut;
		}

	}


	public class BlackScholes
	{
		/* The Black and Scholes (1973) Stock option formula
		 * C# Implementation
		 * uses the C# Math.PI field rather than a constant as in the C++ implementaion
		 * the value of Pi is 3.14159265358979323846
		*/

		public  double BlackScholesDelta(double strike, double underlyingPrice, double yearsToExpiry, double vol, double riskFreeRate, double dividendYield, string putCallFlag)
		{
			double sqrtT = Math.Sqrt(yearsToExpiry);
			double d1 = (Math.Log(underlyingPrice / strike) + (riskFreeRate - dividendYield + 0.5 * vol * vol) * yearsToExpiry) / (vol * sqrtT);
			double N1  =  CND(d1);

			if (putCallFlag == "c")
			{
				return (Math.Exp(-dividendYield * yearsToExpiry) * N1);
			}
			return (Math.Exp(-dividendYield * yearsToExpiry) * (N1 - 1.0));
		}


		public double BlackScholesPrice(string CallPutFlag, double Stock, double Strike,
			double T, double r, double v)
		{
			double d1 = 0.0;
			double d2 = 0.0;
			double dBlackScholes = 0.0;

			d1 = (Math.Log(Stock / Strike) + (r + v * v / 2.0) * T) / (v * Math.Sqrt(T));
			d2 = d1 - v * Math.Sqrt(T);
			if (CallPutFlag == "c")
			{
				dBlackScholes = Stock * CND(d1) - Strike * Math.Exp(-r * T) * CND(d2);
			}
			else if (CallPutFlag == "p")
			{
				dBlackScholes = Strike * Math.Exp(-r * T) * CND(-d2) - Stock * CND(-d1);
			}
			return dBlackScholes;
		}
		public double CND(double X)
		{
			double L = 0.0;
			double K = 0.0;
			double dCND = 0.0;
			const double a1 = 0.31938153;
			const double a2 = -0.356563782;
			const double a3 = 1.781477937;
			const double a4 = -1.821255978;
			const double a5 = 1.330274429;
			L = Math.Abs(X);
			K = 1.0 / (1.0 + 0.2316419 * L);
			dCND = 1.0 - 1.0 / Math.Sqrt(2 * Convert.ToDouble(Math.PI.ToString())) *
				Math.Exp(-L * L / 2.0) * (a1 * K + a2 * K * K + a3 * Math.Pow(K, 3.0) +
				a4 * Math.Pow(K, 4.0) + a5 * Math.Pow(K, 5.0));

			if (X < 0)
			{
				return 1.0 - dCND;
			}
			else
			{
				return dCND;
			}
		}
	}
}
