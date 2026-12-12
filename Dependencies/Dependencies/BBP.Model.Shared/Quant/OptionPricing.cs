using System;

namespace BBPModelShared.Quant
{
	// Black-Scholes(-Merton) value and greeks for one option, per share. European exercise: fine for index options
	// (SPX) and a close estimate for equity options away from early-exercise territory (thinkorswim's default model,
	// Bjerksund-Stensland, also handles American early exercise).
	//   s: underlying price   k: strike   t: years to expiration   r: risk-free rate (0.0375 = 3.75%)
	//   q: dividend yield     v: volatility (0.25 = 25%)
	public static class QuantOptionPricing
	{
		public struct Result
		{
			public double Value;
			public double Delta;   // per share
			public double Gamma;   // per share, per $1 move
			public double Theta;   // per share, per calendar day
			public double Vega;    // per share, per 1 volatility point
		}

		public static Result Price(bool fCall, double s, double k, double t, double r, double v, double q = 0)
		{
			var res = new Result();
			if (s <= 0 || k <= 0) return res;
			if (t <= 0 || v <= 0)
			{
				// At (or past) expiration: intrinsic value; delta is all or nothing.
				res.Value = Math.Max(0, fCall ? s - k : k - s);
				res.Delta = fCall ? (s > k ? 1 : 0) : (s < k ? -1 : 0);
				return res;
			}
			double sqrtT = Math.Sqrt(t);
			double d1 = (Math.Log(s / k) + (r - q + v * v / 2) * t) / (v * sqrtT);
			double d2 = d1 - v * sqrtT;
			double dfR = Math.Exp(-r * t), dfQ = Math.Exp(-q * t);
			double nd1 = Pdf(d1);

			if (fCall)
			{
				res.Value = s * dfQ * Cdf(d1) - k * dfR * Cdf(d2);
				res.Delta = dfQ * Cdf(d1);
				res.Theta = (-s * dfQ * nd1 * v / (2 * sqrtT) - r * k * dfR * Cdf(d2) + q * s * dfQ * Cdf(d1)) / 365.0;
			}
			else
			{
				res.Value = k * dfR * Cdf(-d2) - s * dfQ * Cdf(-d1);
				res.Delta = dfQ * (Cdf(d1) - 1);
				res.Theta = (-s * dfQ * nd1 * v / (2 * sqrtT) + r * k * dfR * Cdf(-d2) - q * s * dfQ * Cdf(-d1)) / 365.0;
			}
			res.Gamma = dfQ * nd1 / (s * v * sqrtT);
			res.Vega = s * dfQ * nd1 * sqrtT / 100.0;
			return res;
		}

		// ---------------- American (Bjerksund-Stensland 1993) ----------------
		// Ported from BBPClientApi Service/Scholes/BjerkStensland.cs (risk256.com; Haug, "The Complete Guide to Option
		// Pricing Formulas"), the model the old analyzer used for American options.

		// Cash-settled index roots are European style; everything else (stocks, ETFs like SPY/QQQ) is American.
		private static readonly System.Collections.Generic.HashSet<string> EuropeanRoots = new System.Collections.Generic.HashSet<string>(
			new[] { "SPX", "SPXW", "SPXPM", "XSP", "NDX", "NDXP", "XND", "RUT", "RUTW", "MRUT", "VIX", "VIXW", "DJX", "XEO", "MXEA", "MXEF" },
			StringComparer.OrdinalIgnoreCase);

		public static bool IsEuropean(string sRootOrSymbol)
		{
			return EuropeanRoots.Contains((sRootOrSymbol ?? "").TrimStart('$', '/'));
		}

		// Option value per share: Bjerksund-Stensland when American, Black-Scholes-Merton when European.
		public static double Value(bool fAmerican, bool fCall, double s, double k, double t, double r, double v, double q = 0)
		{
			if (!fAmerican || s <= 0 || k <= 0 || t <= 0 || v <= 0) return Price(fCall, s, k, t, r, v, q).Value;
			double b = r - q;   // cost of carry
			double d = fCall
				? BjerksundStenslandCall(k, s, t, v, r, b)
				: BjerksundStenslandCall(s, k, t, v, r - b, -b);   // put-call transformation
			double intrinsic = Math.Max(0, fCall ? s - k : k - s);
			double euro = Price(fCall, s, k, t, r, v, q).Value;
			if (double.IsNaN(d) || double.IsInfinity(d)) d = euro;
			return Math.Max(d, Math.Max(intrinsic, euro));   // an American option is worth at least both of these
		}

		// Value and greeks per share. European: closed form. American: finite differences on Bjerksund-Stensland
		// (delta / gamma: +/-0.5% price bump, theta: one calendar day, vega: one volatility point).
		public static Result Greeks(bool fAmerican, bool fCall, double s, double k, double t, double r, double v, double q = 0)
		{
			if (!fAmerican || t <= 0 || v <= 0) return Price(fCall, s, k, t, r, v, q);
			var res = new Result();
			double h = Math.Max(0.01, s * 0.005);
			double v0 = Value(true, fCall, s, k, t, r, v, q);
			double up = Value(true, fCall, s + h, k, t, r, v, q);
			double dn = Value(true, fCall, Math.Max(0.0001, s - h), k, t, r, v, q);
			res.Value = v0;
			res.Delta = (up - dn) / (2 * h);
			res.Gamma = (up - 2 * v0 + dn) / (h * h);
			double day = 1.0 / 365.0;
			res.Theta = Value(true, fCall, s, k, Math.Max(0, t - day), r, v, q) - v0;
			res.Vega = Value(true, fCall, s, k, t, r, v + 0.01, q) - v0;
			return res;
		}

		// The volatility at which the model's value equals 'price' (bisection); null if no volatility gets there
		// (e.g. a mid below intrinsic value).
		public static double? ImpliedVol(bool fAmerican, bool fCall, double s, double k, double t, double r, double q, double price)
		{
			if (price <= 0 || s <= 0 || k <= 0 || t <= 0) return null;
			double lo = 0.01, hi = 5.0;
			if (price < Value(fAmerican, fCall, s, k, t, r, lo, q) || price > Value(fAmerican, fCall, s, k, t, r, hi, q)) return null;
			for (int i = 0; i < 40; i++)
			{
				double mid = (lo + hi) / 2;
				if (Value(fAmerican, fCall, s, k, t, r, mid, q) < price) lo = mid; else hi = mid;
			}
			return (lo + hi) / 2;
		}

		// x: strike, s: underlying, b: cost of carry.
		private static double BjerksundStenslandCall(double x, double s, double t, double v, double r, double b)
		{
			if (b >= r) return Price(true, s, x, t, r, v, r - b).Value;   // never optimal to exercise early

			double v2 = v * v;
			double beta = 0.5 - b / v2 + Math.Sqrt(Math.Pow(b / v2 - 0.5, 2) + 2 * r / v2);
			double bInf = beta / (beta - 1.0) * x;
			double b0 = Math.Max(x, r / (r - b) * x);
			double ht = -(b * t + 2 * v * Math.Sqrt(t)) * b0 / (bInf - b0);
			double i = b0 + (bInf - b0) * (1 - Math.Exp(ht));   // exercise boundary
			if (s >= i) return s - x;

			// alpha * s^beta and alpha * phi(beta) written as (i - x) * (s / i)^beta * ..., which can't overflow.
			double sOverI = Math.Pow(s / i, beta);
			return (i - x) * sOverI
				- (i - x) * sOverI * Phi(s, t, beta, i, i, r, b, v)
				+ s * Phi(s, t, 1, i, i, r, b, v)
				- s * Phi(s, t, 1, x, i, r, b, v)
				- x * Phi(s, t, 0, i, i, r, b, v)
				+ x * Phi(s, t, 0, x, i, r, b, v);
		}

		// Haug's phi(s, t, gamma, h, i) divided by s^gamma.
		private static double Phi(double s, double t, double gamma, double h, double i, double r, double b, double v)
		{
			double v2 = v * v, sqrtT = Math.Sqrt(t);
			double lambda = (-r + gamma * b + 0.5 * gamma * (gamma - 1) * v2) * t;
			double d = -(Math.Log(s / h) + (b + (gamma - 0.5) * v2) * t) / (v * sqrtT);
			double kappa = 2 * b / v2 + 2 * gamma - 1;
			double n1 = Cdf(d);
			double n2 = Cdf(d - 2 * Math.Log(i / s) / (v * sqrtT));
			double tail = n2 <= 0 ? 0 : Math.Exp(kappa * Math.Log(i / s) + Math.Log(n2));
			return Math.Exp(lambda) * (n1 - tail);
		}

		// Years from 'now' to the option's last moment: 4:00 PM New York time on the expiration date.
		public static double YearsToExpiration(string sExpiration, DateTime nowUtc)
		{
			DateTime d;
			if (!DateTime.TryParseExact(sExpiration, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
				System.Globalization.DateTimeStyles.None, out d)) return 0;
			DateTime closeUtc = TimeZoneInfo.ConvertTimeToUtc(d.AddHours(16), Eastern);
			return Math.Max(0, (closeUtc - nowUtc).TotalDays / 365.0);
		}

		public static DateTime ExpirationCloseUtc(string sExpiration)
		{
			DateTime d;
			if (!DateTime.TryParseExact(sExpiration, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
				System.Globalization.DateTimeStyles.None, out d)) return DateTime.MinValue;
			return TimeZoneInfo.ConvertTimeToUtc(d.AddHours(16), Eastern);
		}

		public static readonly TimeZoneInfo Eastern = FindZone("Eastern Standard Time", "America/New_York");

		// Order times in the Orders and History tabs are shown in Central (CT).
		public static readonly TimeZoneInfo Central = FindZone("Central Standard Time", "America/Chicago");

		public static DateTime ToCentral(DateTime utc)
		{
			return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Central);
		}

		private static TimeZoneInfo FindZone(string sWindows, string sIana)
		{
			foreach (string id in new[] { sWindows, sIana })
			{
				try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* not a zone name on this OS: try the next */ }
			}
			return TimeZoneInfo.Utc;
		}

		private static double Pdf(double x)
		{
			return Math.Exp(-x * x / 2) / Math.Sqrt(2 * Math.PI);
		}

		// Standard normal CDF, via erfc.
		public static double Cdf(double x)
		{
			return 0.5 * Erfc(-x / Math.Sqrt(2));
		}

		private static double Erfc(double x)
		{
			// Numerical Recipes erfc (Chebyshev), accurate to ~1.2e-7, which is plenty for prices in cents.
			double z = Math.Abs(x);
			double t = 1.0 / (1.0 + 0.5 * z);
			double r = t * Math.Exp(-z * z - 1.26551223 + t * (1.00002368 + t * (0.37409196 + t * (0.09678418 +
				t * (-0.18628806 + t * (0.27886807 + t * (-1.13520398 + t * (1.48851587 +
				t * (-0.82215223 + t * 0.17087277)))))))));
			return x >= 0 ? r : 2.0 - r;
		}
	}
}
