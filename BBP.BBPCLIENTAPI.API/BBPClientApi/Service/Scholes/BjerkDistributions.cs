using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OptionsShared.Research.Scholes
{

		///Source: www.risk256.com
		///
		///References:
		///Miller, Michael B. 2012. Mathematics and Statistics for Financial Risk Management. New York: John Wiley & Sons.
		///Chapter 4

		public partial class Distributions
		{

			

			//currently not used ...might be useful for future version of FCumulativeDistributionFunctionInverse()
			private static double DerivativeOfFProbabilityDensityFunction(double x, double k1, double k2, double pdf)
			{
				//double pdf = FProbabilityDensityFunction(x, k1, k2);
				double a = (k1 * k2 * (1.0 - x)) / (k1 * x + k2);
				return pdf * (1.0 / x) * (0.5 * a - 1.0);
			}

			#region Non-Central Chi-Squared Distribution
			/// <summary>
			/// Non-central chi-squared cumulative distribution function.
			/// Approximation based on Sankaran (1963). 
			/// </summary>
			/// <param name="x">The value at which the CDF is evaluated. Must be non-negative.</param>
			/// <param name="k">degrees of freedom; cannot be negative</param>
			/// <param name="lambda">non-centrality parameter; cannot be negative</param>
			/// <returns></returns>
			public static double NonCentralChiSquaredCumulativeDistributionFunction(double x, double k, double lambda)
			{
				if (k < 0) throw new ArgumentException("degrees of freedom cannot be negative");
				if (lambda < 0) throw new ArgumentException("non-centrality parameter cannot be negative");
				if (x < 0) throw new ArgumentException("x cannot be negative");

				if (x == 0) return 0.0;
				if (x == double.PositiveInfinity) return 1.0;

				double h = 1.0 - (2.0 / 3.0) * (k + lambda) * (k + 3.0 * lambda) / Math.Pow(k + 2.0 * lambda, 2);
				double p = (k + 2.0 * lambda) / Math.Pow(k + lambda, 2);
				double m = (h - 1.0) * (1.0 - 3.0 * h);
				double f = Math.Pow(x / (k + lambda), h);
				double s = 1.0 + h * p * (h - 1.0 - 0.5 * (2.0 - h) * m * p);
				double d = h * (1.0 + 0.5 * m * p) * Math.Sqrt(2.0 * p);
				double z = (f - s) / d;
				return StandardNormalCumulativeDistributionFunction(z);
			}
			#endregion

			#region Normal Distribution
			/// <summary>
			/// Returns the PDF of the normal distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			/// <param name="mean">Mean of the distribution.</param>
			/// <param name="standardDeviation">Standard deviation of the distribution.</param>
			public static double NormalProbabilityDensityFunction(double x, double mean, double standardDeviation)
			{
				const double sqrtTwoPiInv = 0.398942280401433;
				double z = (x - mean) / standardDeviation;
				return sqrtTwoPiInv * Math.Exp(-0.5 * z * z) / standardDeviation;
			}

			/// <summary>
			/// Returns the CDF of the normal distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			/// <param name="mean">Mean of the distribution.</param>
			/// <param name="standardDeviation">Standard deviation of the distribution.</param>
			public static double NormalCumulativeDistributionFunction(double x, double mean, double standardDeviation)
			{
				double z = (x - mean) / standardDeviation;
				return StandardNormalCumulativeDistributionFunction(z);
			}

			/// <summary>
			/// Returns the inverse of the CDF of the normal distribution.
			/// </summary>
			/// <param name="p">Cumulative probability of the distribution. 0 &lt;= p &gt;= 1.</param>
			///<param name="mean">Mean of the distribution.</param>
			/// <param name="standardDeviation">Standard deviation of the distribution.</param>
			public static double NormalCumulativeDistributionFunctionInverse(double p, double mean, double standardDeviation)
			{
				double x = StandardNormalCumulativeDistributionFunctionInverse(p);
				return standardDeviation * x + mean;
			}

			/// <summary>
			/// Returns the PDF of the standard normal distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			public static double StandardNormalProbabilityDensityFunction(double x)
			{
				const double SqrtTwoPiInv = 0.398942280401433;
				return SqrtTwoPiInv * Math.Exp(-0.5 * x * x);
			}

			/// <summary>
			/// Returns the CDF of the standard normal distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			public static double StandardNormalCumulativeDistributionFunction(double x)
			{
				//Approimation based on Abramowitz & Stegun (1964)

				if (x < 0)
					return 1.0 - StandardNormalCumulativeDistributionFunction(-x);
				const double b0 = 0.2316419;
				const double b1 = 0.319381530;
				const double b2 = -0.356563782;
				const double b3 = 1.781477937;
				const double b4 = -1.821255978;
				const double b5 = 1.330274429;
				double pdf = StandardNormalProbabilityDensityFunction(x);
				double a = 1.0 / (1.0 + b0 * x);
				return 1.0 - pdf * (b1 * a + b2 * Math.Pow(a, 2) + b3 * Math.Pow(a, 3) + b4 * Math.Pow(a, 4) + b5 * Math.Pow(a, 5));
			}

			/// <summary>
			/// Returns the inverse of the CDF of the standard normal distribution.
			/// </summary>
			/// <param name="p">Cumulative probability of the distribution. p is between 0 and 1.</param>
			public static double StandardNormalCumulativeDistributionFunctionInverse(double p)
			{
				//based on pseudo-code from http://home.online.no/~pjacklam/notes/invnorm/

				if (p < 0 || p > 1.0) throw new ArgumentException("Probability must be between 0 and 1");
				if (p == 0) return double.NegativeInfinity;
				if (p == 1) return double.PositiveInfinity;
				if (p == 0.5) return 0.0;

				const double a1 = -3.969683028665376e+01;
				const double a2 = 2.209460984245205e+02;
				const double a3 = -2.759285104469687e+02;
				const double a4 = 1.383577518672690e+02;
				const double a5 = -3.066479806614716e+01;
				const double a6 = 2.506628277459239e+00;

				const double b1 = -5.447609879822406e+01;
				const double b2 = 1.615858368580409e+02;
				const double b3 = -1.556989798598866e+02;
				const double b4 = 6.680131188771972e+01;
				const double b5 = -1.328068155288572e+01;

				const double c1 = -7.784894002430293e-03;
				const double c2 = -3.223964580411365e-01;
				const double c3 = -2.400758277161838e+00;
				const double c4 = -2.549732539343734e+00;
				const double c5 = 4.374664141464968e+00;
				const double c6 = 2.938163982698783e+00;

				const double d1 = 7.784695709041462e-03;
				const double d2 = 3.224671290700398e-01;
				const double d3 = 2.445134137142996e+00;
				const double d4 = 3.754408661907416e+00;

				const double pLow = 0.02425;
				const double pHigh = 1 - pLow;

				double q, x;
				if (0 < p && p < pLow)
				{
					q = Math.Sqrt(-2 * Math.Log(p));
					x = (((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6) / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1);
					return x;
				}

				if (pLow <= p && p <= pHigh)
				{
					q = p - 0.5;
					double r = q * q;
					x = (((((a1 * r + a2) * r + a3) * r + a4) * r + a5) * r + a6) * q / (((((b1 * r + b2) * r + b3) * r + b4) * r + b5) * r + 1);
					return x;
				}

				//if(p_high < p && p < 1)
				q = Math.Sqrt(-2 * Math.Log(1 - p));
				x = -(((((c1 * q + c2) * q + c3) * q + c4) * q + c5) * q + c6) / ((((d1 * q + d2) * q + d3) * q + d4) * q + 1);
				return x;
			}
			#endregion



			/// <summary>
			/// Returns the inverse of the CDF of the Student's t distribution.
			/// For k = 3, and 5+ the solution is an approximation. 
			/// </summary>
			/// <param name="p">Cumulative probability of the distribution. p is between 0 and 1.</param>
			/// <param name="k">Degrees of freedom.</param>
			

			/// <summary>
			/// These constants, {A, B, C}, are based on regressions of the form x = A + B/k + C/k^2 for various value of p.
			/// </summary>
			private static double[] StcdfiaParams(double p)
			{
				if (p < 0.994500000)
					return new[] { 0.844289344098942, 1.60247403675763, 1.21204210950434 };       //p = 99%
				if (p < 0.999450000)
					return new[] { 1.12763432956672, 2.6724693160194, 2.75261355460215 };         //p = 99.9%
				if (p < 0.999945000)
					return new[] { 1.3109905400331, 3.85826102579765, 4.54414522746746 };         //p = 99.99%
				if (p < 0.999994500)
					return new[] { 1.44451562705915, 5.1673200281153, 6.35867233089288 };         //p = 99.999%
				if (p < 0.999999450)
					return new[] { 1.54796181658583, 6.59696293772306, 8.07465724847696 };        //p = 99.9999%
				if (p < 0.999999945)
					return new[] { 1.63123569060444, 8.13645869984937, 9.64357980688031 };        //p = 99.99999%
				return new[] { 1.70006767767707, 9.77199585223768, 11.0556716544646 };          //p = 99.999999%
			}
		
			#region Uniform Distribution
			/// <summary>
			/// Returns the PDF of the uniform distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			/// <param name="min">Minimum value of the distribution.</param>
			/// <param name="max">Maximum value of the distribution.</param>
			public static double UniformProbabilityDensityFunction(double x, double min, double max)
			{
				if (max <= min) throw new ArgumentException("max must be greater than min");
				if (x < min || x > max) return 0.0;
				return 1.0 / (max - min);
			}

			/// <summary>
			/// Returns the CDF of the uniform distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			/// <param name="min">Minimum value of the distribution.</param>
			/// <param name="max">Maximum value of the distribution.</param>
			public static double UniformCumulativeDensityFunction(double x, double min, double max)
			{
				if (max <= min) throw new ArgumentException("max must be greater than min");
				return (x - min) / (max - min);
			}
			#endregion

		

			/// <summary>
			/// Returns the PDF of the lognormal distribution.
			/// </summary>
			/// <param name="x">Value at which the distribution is evaluated.</param>
			/// <param name="mu">This is *not* the mean. See Miller (2012).</param>
			/// <param name="sigma">This is *not* the standard deviation. See Miller (2012).</param>
			public static double LogNormalProbabilityDensityFunction(double x, double mu, double sigma)
			{
				const double sqrtTwoPiInv = 0.398942280401433;
				double z = (Math.Log(x) - mu) / sigma;
				return sqrtTwoPiInv * Math.Exp(-0.5 * z * z) / (x * sigma);
			}

			/// <summary>
			/// Maps the input array to a standard normal distribution. 
			/// The points in the output array have the same rank order as the input array, but are normally distributed.
			/// Note, if two points in the input array have the same value, the values in the output array will be different.
			/// </summary>
			public static double[] NormalizeArray(double[] array)
			{
				List<NormalizePoint> points = new List<NormalizePoint>();
				int n = array.Length;
				for (int i = 0; i < n; i++)
					points.Add(new NormalizePoint(i, array[i]));
				points.Sort((a, b) => a.OriginalValue.CompareTo(b.OriginalValue));

				double interval = 1.0 / n;
				for (int i = 0; i < n; i++)
					points[i].NormalizedValue = StandardNormalCumulativeDistributionFunctionInverse(interval * (i + 0.5));

				points.Sort((a, b) => a.OriginalIndex.CompareTo(b.OriginalIndex));
				double[] outArray = new double[n];
				for (int i = 0; i < n; i++)
					outArray[i] = points[i].NormalizedValue;

				return outArray;
			}

			private class NormalizePoint
			{
				public readonly int OriginalIndex;
				public readonly double OriginalValue;
				public double NormalizedValue;

				public NormalizePoint(int originalIndex, double value)
				{
					OriginalIndex = originalIndex;
					OriginalValue = value;
				}
			}
		}

	//Disclaimer
	//This code is freeware. The methods are not proprietary. Feel free to use, modify and redistribute. That said, if you plan 
	//to use or redistribute give credit where credit is due and provide a link back to Risk256.com (or don't remove the link 
	//and references already in the code). The code is intended primarily as an educational tool. No warranty is made as to the 
	//code's accuracy. Use at your own risk.
}
