using System;
using System.Collections.Generic;
using System.Linq;

namespace BBPModelShared.Quant
{
	// TIMM (Theoretical Implied Market Model): prices an option from real market mids instead of a formula.
	// The API sends a snapshot of a few expirations' mids (QuantTimmResponse); QuantTimm prices any strike, underlying
	// price and time left from it. See QuantTimm for the method.

	// GetTimmSurface: the expirations nearest the given numbers of days (each bracketed by one shorter and one longer
	// expiration when there are) plus the nearest one, with strikes between StrikeLow and StrikeHigh (0 = no limit).
	public class QuantTimmRequest
	{
		public string Underlying { get; set; } = "";
		public List<double> Days { get; set; } = new List<double>();
		public double StrikeLow { get; set; }
		public double StrikeHigh { get; set; }
		public List<double> Focus { get; set; } = new List<double>();   // the legs' strikes: every listed strike near them is kept
		// yyyy-MM-dd: the evaluation date and the expirations of the legs still running then. Their forwards and discount
		// factors (near-the-money strikes only) give the carry between those dates.
		public List<string> CarryDates { get; set; } = new List<string>();
	}

	public class QuantTimmStrike
	{
		public double Strike { get; set; }
		public double? CallMid { get; set; }
		public double? PutMid { get; set; }
	}

	public class QuantTimmSeries
	{
		public string Key { get; set; } = "";     // Root|Date
		public string Date { get; set; } = "";    // yyyy-MM-dd
		public bool CarryOnly { get; set; }       // near-the-money strikes for its forward only, not used for time value
		public List<QuantTimmStrike> Strikes { get; set; } = new List<QuantTimmStrike>();
	}

	public class QuantTimmResponse
	{
		public string Underlying { get; set; } = "";
		public double Price { get; set; }          // the underlying's price when the option mids were read (a fallback only)
		public DateTime AtUtc { get; set; }
		public int Asked { get; set; }             // option quotes asked for, and how many had a mid
		public int Quoted { get; set; }
		public List<QuantTimmSeries> Series { get; set; } = new List<QuantTimmSeries>();
		public string Error { get; set; } = "";
	}

	// Prices an option the way today's market prices a similar one. Per expiration in the snapshot:
	//   - Forward F and discount factor DF from put-call parity, C - P = DF x (F - K), fitted over the strikes nearest
	//     the money. This is the market's own carry (the rate a box earns, dividends), read from the mids, so a stale
	//     index print can't skew it.
	//   - Time value E(K) from the out-of-the-money side only (calls at or above F, puts below): by parity it's the same
	//     for the call and the put, and OTM mids are the tight ones (deep ITM mids are wide and noisy).
	// To price, at a future date t, strike K expiring at T with the underlying at S (d = T - t days left):
	//   1. Carry, by date: today's curve of forwards and discount factors (every expiration fitted, the spot S_ref the
	//      options imply at day 0, ln F and ln DF linear in time between them) gives the forward-to-forward carry
	//      F(T)/F(t) and DF(T)/DF(t), so F_s = S x F(T)/F(t). That's the only carry no arbitrage allows: it's what
	//      holding the legs locks in. (Today's d-day carry instead would assume the dividends and rates of the next d
	//      days repeat from t: on SPX in December that priced a Feb/Nov forward spread ~7 points too rich.)
	//   2. Time value, by days left: each expiration either side of d (today) is read at the same moneyness,
	//      K x F_i / F_s (scaled by F_s / F_i), so a move of the underlying keeps the market's skew; strikes are
	//      interpolated linearly, beyond those loaded the edge is used.
	//   3. The undiscounted time value of the two expirations is interpolated in sqrt(time); with only a longer (or
	//      only a shorter) one it is scaled by sqrt(d / its days).
	// Price = DF(T)/DF(t) x (intrinsic on F_s + time value), never below 0.
	public class QuantTimm
	{
		private class Series
		{
			public double Days;        // from the snapshot to 4 PM New York on the expiration date
			public double F, DF;       // forward and discount factor (from parity, or a fallback)
			public bool Fitted;        // F and DF came from parity
			public double[] Strikes;
			public double[] E;         // time value (discounted, as in the mids), NaN where there is no mid
			public bool CarryOnly;
		}

		private const double ParitySpan = 0.10;
		private const int MinParityPoints = 8;
		private const double FallbackCarry = 0.04 / 365;   // per day, when nothing could be fitted
		private readonly List<Series> _series = new List<Series>();   // for time value, by Days ascending
		// The carry curve: (days, ln F, ln DF) from day 0 (S_ref, 1) through every fitted expiration, by days ascending.
		private readonly List<double[]> _curve = new List<double[]>();
		public double Price { get; private set; }      // the snapshot's underlying price
		public double SpotRef { get; private set; }    // the spot the option mids imply
		public DateTime AtUtc { get; private set; }
		public string Underlying { get; private set; }

		public QuantTimm(QuantTimmResponse r)
		{
			Underlying = r.Underlying ?? "";
			Price = r.Price;
			AtUtc = r.AtUtc == default(DateTime) ? DateTime.UtcNow : r.AtUtc;
			var all = new List<Series>();
			foreach (var s in r.Series ?? new List<QuantTimmSeries>())
			{
				DateTime exp = QuantOptionPricing.ExpirationCloseUtc(s.Date);
				if (exp == DateTime.MinValue || exp <= AtUtc) continue;
				var x = Build(s.Strikes, (exp - AtUtc).TotalDays, Price);
				if (x == null) continue;
				x.CarryOnly = s.CarryOnly;
				all.Add(x);
			}
			all.Sort((a, b) => a.Days.CompareTo(b.Days));

			// The spot implied by the options: the nearest fitted forward pulled back by the carry between it and the
			// next one (a few days of carry is a small correction). One fit: the snapshot's price. None: no TIMM.
			var fitted = all.Where(x => x.Fitted).ToList();
			if (fitted.Count >= 2)
			{
				Series a = fitted[0], b = fitted[1];
				double c = Math.Log(b.F / a.F) / (b.Days - a.Days);
				SpotRef = a.F * Math.Exp(-c * a.Days);
			}
			else SpotRef = Price > 0 ? Price : fitted.Count == 1 ? fitted[0].F * Math.Exp(-FallbackCarry * fitted[0].Days) : 0;
			if (SpotRef <= 0) return;

			_curve.Add(new[] { 0.0, Math.Log(SpotRef), 0.0 });
			foreach (var x in fitted) _curve.Add(new[] { x.Days, Math.Log(x.F), Math.Log(x.DF) });
			foreach (var x in all.Where(x => !x.Fitted))
			{
				x.F = Math.Exp(Curve(x.Days, 1));   // no parity pairs: the forward from the curve
				x.DF = Math.Exp(Curve(x.Days, 2));
			}
			_series.AddRange(all.Where(x => !x.CarryOnly));
		}

		// ln F (i = 1) or ln DF (i = 2) at t days from the snapshot, linear between the curve's points; past the last
		// one, at the average rate from day 0 to it.
		private double Curve(double t, int i)
		{
			if (_curve.Count == 1) return i == 1 ? _curve[0][1] + FallbackCarry * t : -FallbackCarry * t;
			for (int j = 1; j < _curve.Count; j++)
			{
				double[] a = _curve[j - 1], b = _curve[j];
				if (t <= b[0])
					return a[i] + (b[i] - a[i]) * (t - a[0]) / Math.Max(1e-9, b[0] - a[0]);
			}
			double[] first = _curve[0], last = _curve[_curve.Count - 1];
			return first[i] + (last[i] - first[i]) * t / last[0];
		}

		private static Series Build(List<QuantTimmStrike> list, double dDays, double dPrice)
		{
			var strikes = list.Where(k => k.Strike > 0 && (k.CallMid.HasValue || k.PutMid.HasValue)).OrderBy(k => k.Strike).ToList();
			if (strikes.Count == 0) return null;
			var x = new Series { Days = dDays, Strikes = strikes.Select(k => k.Strike).ToArray() };

			// Parity fit over every pair within ParitySpan of the money (the strike with the smallest |C - P|): the
			// slope is the discount factor, so it needs a wide span - over a few 5-point strikes, quote noise of a
			// few cents moves it enough to throw a deep ITM leg off by many dollars.
			var all = strikes.Where(k => k.CallMid.HasValue && k.PutMid.HasValue)
				.Select(k => new { K = k.Strike, Y = k.CallMid.Value - k.PutMid.Value }).ToList();
			double atm = all.Count == 0 ? 0 : all.OrderBy(p => Math.Abs(p.Y)).First().K;
			var pairs = all.Where(p => Math.Abs(p.K / atm - 1) <= ParitySpan).ToList();
			if (pairs.Count < MinParityPoints) pairs = all.OrderBy(p => Math.Abs(p.K - atm)).Take(MinParityPoints).ToList();
			if (pairs.Count >= 2 && pairs.Max(p => p.K) > pairs.Min(p => p.K))
			{
				double mk = pairs.Average(p => p.K), my = pairs.Average(p => p.Y);
				double sxy = pairs.Sum(p => (p.K - mk) * (p.Y - my)), sxx = pairs.Sum(p => (p.K - mk) * (p.K - mk));
				double df = -sxy / sxx;
				if (df > 0.3 && df < 1.1)
				{
					x.DF = df;
					x.F = (my + df * mk) / df;
					x.Fitted = true;
				}
			}
			if (!x.Fitted)
			{
				x.DF = Math.Exp(-0.04 / 365 * dDays);
				x.F = dPrice > 0 ? dPrice * Math.Exp(0.04 / 365 * dDays) : strikes[strikes.Count / 2].Strike;
			}

			// Time value from the OTM side (the ITM side through parity when the OTM mid is missing).
			x.E = strikes.Select(k =>
			{
				double? e = null;
				if (k.Strike >= x.F)
				{
					if (k.CallMid.HasValue) e = k.CallMid.Value;
					else if (k.PutMid.HasValue) e = k.PutMid.Value - x.DF * (k.Strike - x.F);
				}
				else
				{
					if (k.PutMid.HasValue) e = k.PutMid.Value;
					else if (k.CallMid.HasValue) e = k.CallMid.Value - x.DF * (x.F - k.Strike);
				}
				return e.HasValue ? Math.Max(0, e.Value) : double.NaN;
			}).ToArray();
			return x;
		}

		public bool IsEmpty { get { return _series.Count == 0; } }

		// Value per share, at evalUtc with the underlying at s, of a call / put on strike k expiring at expiryUtc.
		// Null when there is nothing to price it from.
		public double? Value(bool fCall, double s, double k, DateTime evalUtc, DateTime expiryUtc)
		{
			double dDaysLeft = (expiryUtc - evalUtc).TotalDays;
			if (dDaysLeft <= 1e-6) return Math.Max(0, fCall ? s - k : k - s);
			if (IsEmpty || s <= 0) return null;

			// Carry from evalUtc to expiryUtc, forward-to-forward on today's curve.
			double t0 = Math.Max(0, (evalUtc - AtUtc).TotalDays), t1 = t0 + dDaysLeft;
			double fs = s * Math.Exp(Curve(t1, 1) - Curve(t0, 1)), df = Math.Exp(Curve(t1, 2) - Curve(t0, 2));

			Series lo = null, hi = null;
			foreach (var x in _series)
			{
				if (x.Days <= dDaysLeft) lo = x;
				else { hi = x; break; }
			}

			// Undiscounted time value at the same moneyness in each expiration. One that has no strikes out that far
			// (the nearest expiration loads only a few at the money) is left out when the other has them.
			bool fInLo = false, fInHi = false;
			double? uLo = null, uHi = null;
			if (lo != null) uLo = Undiscounted(lo, k, fs, out fInLo);
			if (hi != null) uHi = Undiscounted(hi, k, fs, out fInHi);
			if (uLo.HasValue && uHi.HasValue && fInLo != fInHi)
			{
				if (fInLo) uHi = null; else uLo = null;
			}
			double u;
			if (uLo.HasValue && uHi.HasValue)
			{
				double a = Math.Sqrt(lo.Days), b = Math.Sqrt(hi.Days), t = Math.Sqrt(dDaysLeft);
				u = uLo.Value + (uHi.Value - uLo.Value) * (t - a) / (b - a);
			}
			else if (uHi.HasValue) u = uHi.Value * Math.Sqrt(dDaysLeft / hi.Days);
			else if (uLo.HasValue) u = uLo.Value * Math.Sqrt(dDaysLeft / lo.Days);
			else return null;

			double v = df * (Math.Max(0, fCall ? fs - k : k - fs) + Math.Max(0, u));
			return Math.Max(0, v);
		}

		// Days to expiration of the expirations loaded (from the snapshot).
		public IEnumerable<double> SeriesDays { get { return _series.Select(x => x.Days); } }

		// Time value per unit of forward at strike k when the forward is fs, read off series x at the same moneyness.
		// fInside: the moneyness falls between the series' outermost quoted strikes.
		private static double? Undiscounted(Series x, double k, double fs, out bool fInside)
		{
			double scale = fs / x.F;
			double? e = Interp(x, k / scale, out fInside);
			return e.HasValue ? e.Value * scale / x.DF : (double?)null;
		}

		private static double? Interp(Series x, double k, out bool fInside)
		{
			fInside = false;
			int iLo = -1, iHi = -1;
			for (int i = 0; i < x.Strikes.Length; i++)
			{
				if (double.IsNaN(x.E[i])) continue;
				if (x.Strikes[i] <= k) iLo = i;
				else { iHi = i; break; }
			}
			if (iLo < 0 && iHi < 0) return null;
			// Past the outermost strike, time value falls off toward zero (deep in or out of the money it vanishes).
			// Holding the edge's value flat was wrong: Undiscounted scales it by fs / F, so a deep ITM call gained
			// time value in step with the underlying (an SMCI call spread read ~$18 rich at 80).
			if (iLo < 0) { double r = k / x.Strikes[iHi]; return x.E[iHi] * r * r; }
			if (iHi < 0) { double r = x.Strikes[iLo] / k; return x.E[iLo] * r * r; }
			fInside = true;
			// Time value has a sharp peak at the forward (slope about +0.5 below it, -0.5 above), and the forward usually
			// falls between two strikes: a straight line between them cut the peak off (~7 points on 25-point SPX
			// strikes). So interpolate the call price instead (time value + discounted intrinsic, smooth across F) and
			// take the intrinsic back off.
			Func<double, double> intr = s => x.DF * Math.Max(0, x.F - s);
			double cLo = x.E[iLo] + intr(x.Strikes[iLo]), cHi = x.E[iHi] + intr(x.Strikes[iHi]);
			double w = (k - x.Strikes[iLo]) / (x.Strikes[iHi] - x.Strikes[iLo]);
			return cLo + (cHi - cLo) * w - intr(k);
		}
	}
}
