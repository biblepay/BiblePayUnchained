using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BBP.WIDGET.UI
{
    // Risk profile of a set of option legs.
    //   Model per leg: Bjerksund-Stensland for American options (stocks, ETFs such as SPY), Black-Scholes-Merton for
    //   European ones (cash-settled indexes such as SPX) - see QuantOptionPricing.
    //   Cost basis of each leg = its current mid, so "now at today's price" is P&L 0 and coming back later shows the
    //   position re-priced on fresh quotes.
    //   Volatility of each leg = the one at which the model reproduces that leg's mid (so model and market agree today);
    //   held constant over time (sticky strike).
    public class QuantAnalyzerMath
    {
        public class LegInput
        {
            public QuantOrderLeg Leg;
            public bool American;
            public double Basis;           // per share (the mid when analyzed)
            public double Vol;             // fraction
            public DateTime ExpiryUtc;     // 4 PM New York on the expiration date
        }

        public struct Greeks
        {
            public double Delta, Gamma, Theta, Vega;
        }

        private readonly List<LegInput> _legs;
        public double Rate { get; private set; }
        public double DividendYield { get; private set; }

        public QuantAnalyzerMath(List<LegInput> legs, double dRate, double dDividendYield)
        {
            _legs = legs;
            Rate = dRate;
            DividendYield = dDividendYield;
        }

        public bool IsEmpty { get { return _legs.Count == 0; } }
        public bool AnyAmerican { get { return _legs.Any(l => l.American); } }
        public bool AnyEuropean { get { return _legs.Any(l => !l.American); } }

        // The earliest expiration among the legs (the blue line's date).
        public DateTime FirstExpiryUtc
        {
            get { return _legs.Count == 0 ? DateTime.MinValue : _legs.Min(l => l.ExpiryUtc); }
        }

        // Position P&L in dollars if the underlying is at s at time 'atUtc'.
        public double PnL(double s, DateTime atUtc)
        {
            double total = 0;
            foreach (var l in _legs)
            {
                double t = Years(l, atUtc);
                double v = QuantOptionPricing.Value(l.American, l.Leg.OptionType == QuantOrderLeg.Call, s, (double)l.Leg.Strike, t, Rate, l.Vol, DividendYield);
                total += l.Leg.SignedQuantity * l.Leg.Multiplier * (v - l.Basis);
            }
            return total;
        }

        // Position P&L with every leg priced by TIMM (market mids, see QuantTimm) instead of the model; legs expired by
        // then are worth their intrinsic value. Null when a leg can't be priced (no snapshot, or nothing near it).
        public double? PnLTimm(QuantTimm timm, double s, DateTime atUtc)
        {
            double total = 0;
            foreach (var l in _legs)
            {
                double dDays = Math.Max(0, (l.ExpiryUtc - atUtc).TotalDays);
                double? v = dDays <= 1e-6
                    ? Math.Max(0, l.Leg.OptionType == QuantOrderLeg.Call ? s - (double)l.Leg.Strike : (double)l.Leg.Strike - s)
                    : timm == null ? null : timm.Value(l.Leg.OptionType == QuantOrderLeg.Call, s, (double)l.Leg.Strike, atUtc, l.ExpiryUtc);
                if (!v.HasValue) return null;
                // An American option can be exercised, so it's never worth less than intrinsic (TIMM's forward-based
                // value can dip below it for a deep ITM put, or a call before a dividend).
                if (l.American) v = Math.Max(v.Value, Math.Max(0, l.Leg.OptionType == QuantOrderLeg.Call ? s - (double)l.Leg.Strike : (double)l.Leg.Strike - s));
                total += l.Leg.SignedQuantity * l.Leg.Multiplier * (v.Value - l.Basis);
            }
            return total;
        }

        // Days each leg still has to run at atUtc (only those not expired by then): what TIMM needs a snapshot for.
        public List<double> DaysLeftAt(DateTime atUtc)
        {
            return _legs.Select(l => (l.ExpiryUtc - atUtc).TotalDays).Where(d => d > 1e-6).ToList();
        }

        // Expiration dates (yyyy-MM-dd) of the legs expiring at or after atUtc: TIMM's carry runs from the first of
        // them (atUtc, when it's an expiration) to each of the others.
        public List<string> CarryDatesAt(DateTime atUtc)
        {
            return _legs.Where(l => l.ExpiryUtc >= atUtc.AddMinutes(-1)).Select(l => l.Leg.Expiration).Distinct().OrderBy(d => d).ToList();
        }

        // Strikes of the legs still running at atUtc.
        public List<double> StrikesLeftAt(DateTime atUtc)
        {
            return _legs.Where(l => (l.ExpiryUtc - atUtc).TotalDays > 1e-6).Select(l => (double)l.Leg.Strike).ToList();
        }

        // Position Greeks in dollars (delta in shares) at underlying price s, time atUtc.
        public Greeks GreeksAt(double s, DateTime atUtc)
        {
            var g = new Greeks();
            foreach (var l in _legs)
            {
                double t = Years(l, atUtc);
                var p = QuantOptionPricing.Greeks(l.American, l.Leg.OptionType == QuantOrderLeg.Call, s, (double)l.Leg.Strike, t, Rate, l.Vol, DividendYield);
                double n = l.Leg.SignedQuantity * l.Leg.Multiplier;
                g.Delta += n * p.Delta;
                g.Gamma += n * p.Gamma;
                g.Theta += n * p.Theta;
                g.Vega += n * p.Vega;
            }
            return g;
        }

        private static double Years(LegInput l, DateTime atUtc)
        {
            return Math.Max(0, (l.ExpiryUtc - atUtc).TotalDays / 365.0);
        }

        // Prices where the curve crosses zero, by linear interpolation between samples.
        public static List<double> Breakevens(double[] xs, double[] ys)
        {
            var list = new List<double>();
            for (int i = 1; i < xs.Length; i++)
            {
                double a = ys[i - 1], b = ys[i];
                if ((a < 0 && b >= 0) || (a > 0 && b <= 0))
                {
                    double x = b == a ? xs[i] : xs[i - 1] + (xs[i] - xs[i - 1]) * (-a) / (b - a);
                    list.Add(x);
                }
            }
            return list;
        }
    }
}
