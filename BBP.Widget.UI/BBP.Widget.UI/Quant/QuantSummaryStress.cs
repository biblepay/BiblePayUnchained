using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Summary tab: the stress test chart under the grid. Every position is moved together, -50% .. +50% (correlation 1,
    // no beta weighting yet), each option repriced by the API with its volatility held. The total is the bold line; each
    // symbol is a faint line behind it. The portfolio margin range (+/-15%, as in TIMS for equities) is marked. This
    // replaces the old daily risk email: it's here, live, every minute. The chart icon on a symbol opens the same test
    // for that symbol alone (QuantStressWindow), to hedge one position.
    public partial class QuantSummaryPanel
    {
        private readonly Panel panelStress = new Panel();
        private readonly HtmlPanel htmlStress = new HtmlPanel();
        private readonly Button btnStress = new Button();
        private readonly DataGridViewImageColumn colStress = new DataGridViewImageColumn();
        private readonly List<QuantStressWindow> _stressWindows = new List<QuantStressWindow>();

        // From the constructor: the chart panel docked under the grid (drag its top edge to resize), the button, and
        // the per-symbol chart icon column.
        private void BuildStress()
        {
            panelStress.Dock = DockStyle.Bottom;
            panelStress.Height = 300;
            panelStress.ResizableEdges = AnchorStyles.Top;
            htmlStress.Dock = DockStyle.Fill;
            htmlStress.Resize += (s, e) => DrawStress();
            panelStress.Controls.Add(htmlStress);
            // Docking runs from the last control added to the first: the chart, then the grid fills what's left
            // (BringToFront puts it first).
            Controls.Add(panelStress);
            grid.BringToFront();
            lblEmpty.BringToFront();

            btnStress.Text = "Stress test";
            btnStress.Location = new System.Drawing.Point(262, 7);
            btnStress.Size = new System.Drawing.Size(110, 30);
            btnStress.ToolTipText = "Show or hide the stress test: what every position does if all the underlyings move -50% .. +50% together";
            btnStress.Click += (s, e) =>
            {
                panelStress.Visible = !panelStress.Visible;
                DrawStress();
            };
            panelTop.Controls.Add(btnStress);
            lblTotals.Left = 384;
            lblTotals.Width = Math.Max(100, panelTop.Width - lblTotals.Left - 10);

            colStress.CellImageSource = "resource.wx/Wisej.Ext.FontAwesome/area-chart.svg";
            colStress.HeaderText = " ";
            colStress.Name = "colStress";
            colStress.Width = 44;
            colStress.ToolTipText = "Stress test this symbol alone (-50% .. +50%), to hedge it";
            colStress.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Insert(colTool.Index, colStress);
            _menu.MenuItems.Add(new MenuItem("Stress test...", (s, e) => OpenStress(_menuSymbol)));
        }

        private void DrawStress()
        {
            if (!panelStress.Visible || _last == null) return;
            htmlStress.Html = QuantStressChart.Svg(_last, null, htmlStress.Width - 4, htmlStress.Height - 4);
        }

        // One window per symbol: a second click brings the open one forward.
        private void OpenStress(string sSymbol)
        {
            if (sSymbol == "" || _last == null) return;
            _stressWindows.RemoveAll(x => x.IsDisposed);
            var w = _stressWindows.FirstOrDefault(x => x.Symbol == sSymbol);
            if (w == null)
            {
                w = new QuantStressWindow(sSymbol);
                w.AnalyzeRequested += s => Raise(AnalyzeRequested, s);
                w.ToolboxRequested += s => Raise(ToolboxRequested, s);
                _stressWindows.Add(w);
                w.Show();
            }
            else w.Activate();
            w.SetData(_last);
        }

        // Every load: the main chart and any open symbol windows.
        private void UpdateStress()
        {
            DrawStress();
            _stressWindows.RemoveAll(x => x.IsDisposed);
            foreach (var w in _stressWindows) w.SetData(_last);
        }
    }

    // The stress test for one symbol: its P/L change at each move, the underlying's price at each move on hover, and
    // the buttons to hedge it (Analyze tab, Toolbox). Follows the Summary's refreshes while it's open.
    public class QuantStressWindow : Form
    {
        public event Action<string> AnalyzeRequested;
        public event Action<string> ToolboxRequested;
        public string Symbol { get; private set; }

        private readonly Label lblInfo = new Label();
        private readonly HtmlPanel html = new HtmlPanel();
        private QuantSummaryResponse _last;

        public QuantStressWindow(string sSymbol)
        {
            Symbol = sSymbol;
            Text = "Stress test: " + sSymbol;
            Size = new System.Drawing.Size(980, 520);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;

            var top = new Panel { Dock = DockStyle.Top, Height = 46 };
            var btnAnalyze = new Button
            {
                Text = "Hedge on Analyze tab", Location = new System.Drawing.Point(10, 8), Size = new System.Drawing.Size(170, 30),
                ImageSource = "resource.wx/Wisej.Ext.FontAwesome/line-chart.svg",
                ToolTipText = "Open " + sSymbol + " on the Analyze tab with its position loaded, to try hedges against it",
            };
            btnAnalyze.Click += (s, e) => { var h = AnalyzeRequested; if (h != null) h(Symbol); };
            var btnTool = new Button
            {
                Text = "Toolbox", Location = new System.Drawing.Point(188, 8), Size = new System.Drawing.Size(100, 30),
                ImageSource = "resource.wx/Wisej.Ext.FontAwesome/wrench.svg",
                ToolTipText = "Lighten Position, Close Entire Position and other tools for " + sSymbol,
            };
            btnTool.Click += (s, e) => { var h = ToolboxRequested; if (h != null) h(Symbol); };
            lblInfo.Location = new System.Drawing.Point(300, 14);
            lblInfo.Size = new System.Drawing.Size(660, 20);
            lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblInfo.AutoEllipsis = true;
            lblInfo.ForeColor = System.Drawing.Color.FromArgb(0x55, 0x55, 0x55);
            top.Controls.Add(btnAnalyze);
            top.Controls.Add(btnTool);
            top.Controls.Add(lblInfo);

            html.Dock = DockStyle.Fill;
            html.Resize += (s, e) => Draw();
            Controls.Add(html);
            Controls.Add(top);
        }

        public void SetData(QuantSummaryResponse r)
        {
            if (IsDisposed || r == null) return;
            _last = r;
            Draw();
        }

        private void Draw()
        {
            var r = _last;
            if (r == null) return;
            var p = r.Positions.FirstOrDefault(x => x.Underlying == Symbol);
            if (p == null)
            {
                lblInfo.Text = "";
                html.Html = "<div style='font-family:sans-serif;color:#888;padding:40px;text-align:center'>No position in "
                    + WebUtility.HtmlEncode(Symbol) + " any more.</div>";
                return;
            }
            lblInfo.Text = (p.Price.HasValue ? "Price " + p.Price.Value.ToString("#,0.00", CultureInfo.InvariantCulture) + "    " : "")
                + "Delta " + p.Delta.ToString("+#,0;-#,0;0", CultureInfo.InvariantCulture)
                + "    Gamma " + p.Gamma.ToString("+#,0.0;-#,0.0;0", CultureInfo.InvariantCulture)
                + "    Theta " + p.Theta.ToString("+$#,0;-$#,0;$0", CultureInfo.InvariantCulture) + "/day"
                + "    Vega " + p.Vega.ToString("+$#,0;-$#,0;$0", CultureInfo.InvariantCulture)
                + "    updated " + r.AtUtc.ToLocalTime().ToString("h:mm tt", CultureInfo.InvariantCulture);
            html.Html = QuantStressChart.Svg(r, Symbol, html.Width - 4, html.Height - 4);
        }
    }

    // Draws the stress test as SVG: every position in the response together, or one symbol (sSymbol).
    internal static class QuantStressChart
    {
        private const double PmRange = 0.15;
        private const string TotalColor = "#1f6feb";

        public static string Svg(QuantSummaryResponse r, string sSymbol, int w, int h)
        {
            List<double> moves = r.StressMoves ?? new List<double>();
            bool fOne = sSymbol != null;
            var all = r.Positions.Where(p => !fOne || p.Underlying == sSymbol).ToList();
            var pos = all.Where(p => p.Stress != null && p.Stress.Count == moves.Count && moves.Count > 1).ToList();
            if (pos.Count == 0)
                return "<div style='font-family:sans-serif;color:#888;padding:30px;text-align:center'>"
                    + (all.Count == 0 ? "No positions to stress." : "Stress test: waiting for the underlying's price.") + "</div>";

            int n = moves.Count;
            var total = new double[n];
            foreach (var p in pos) for (int i = 0; i < n; i++) total[i] += p.Stress[i];
            double? netLiq = r.Balances != null && r.Balances.Any(b => b.NetLiquidation.HasValue)
                ? (double?)r.Balances.Where(b => b.NetLiquidation.HasValue).Sum(b => (double)b.NetLiquidation.Value) : null;
            double? price = fOne ? pos[0].Price : null;

            w = Math.Max(400, w); h = Math.Max(160, h);
            const int L = 84, R = 18, T = 40, B = 26;
            double pw = w - L - R, ph = h - T - B;
            double xMin = moves[0], xMax = moves[n - 1];
            double yMin = Math.Min(0, Math.Min(total.Min(), pos.Min(p => p.Stress.Min())));
            double yMax = Math.Max(0, Math.Max(total.Max(), pos.Max(p => p.Stress.Max())));
            if (yMax - yMin < 1) { yMax += 1; yMin -= 1; }
            double pad = (yMax - yMin) * 0.06;
            yMax += pad; yMin -= pad;
            Func<double, double> X = x => L + (x - xMin) / (xMax - xMin) * pw;
            Func<double, double> Y = y => T + (yMax - y) / (yMax - yMin) * ph;

            var sb = new StringBuilder();
            sb.Append("<svg xmlns='http://www.w3.org/2000/svg' width='").Append(w).Append("' height='").Append(h)
              .Append("' style='font-family:sans-serif;font-size:11px;background:#fff'>");

            // Gain / loss shading, the portfolio margin range, grid and axes (with the price under each % for one symbol).
            double y0 = Y(0);
            Rect(sb, L, T, pw, Math.Max(0, y0 - T), "#f3faf5");
            Rect(sb, L, y0, pw, Math.Max(0, T + ph - y0), "#fdf4f3");
            Rect(sb, X(-PmRange), T, X(PmRange) - X(-PmRange), ph, "rgba(31,111,235,0.05)");
            foreach (double v in NiceTicks(yMin, yMax, 5))
            {
                Line(sb, L, Y(v), L + pw, Y(v), "#e6e6e6", "");
                sb.Append("<text x='").Append(F(L - 6)).Append("' y='").Append(F(Y(v) + 4)).Append("' text-anchor='end' fill='#666'>")
                  .Append(Esc(Money(v))).Append("</text>");
            }
            for (int pct = -50; pct <= 50; pct += 10)
            {
                double x = X(pct / 100.0);
                if (x < L - 0.5 || x > L + pw + 0.5) continue;
                Line(sb, x, T, x, T + ph, pct == 0 ? "#555" : "#f0f0f0", pct == 0 ? "4,3" : "");
                // The end labels hang inward so they aren't cut off at the edges.
                string sAnchor = pct == 50 ? "end" : pct == -50 ? "start" : "middle";
                double xText = pct == -50 ? x - Math.Min(L - 4, 30) : x;
                sb.Append("<text x='").Append(F(xText)).Append("' y='").Append(F(T + ph + 16)).Append("' text-anchor='").Append(sAnchor).Append("' fill='#666'>")
                  .Append(pct > 0 ? "+" : "").Append(pct).Append('%')
                  .Append(price.HasValue ? " (" + Esc(Price(price.Value * (1 + pct / 100.0))) + ")" : "").Append("</text>");
            }
            Line(sb, L, y0, L + pw, y0, "#888", "");
            foreach (double d in new[] { -PmRange, PmRange })
            {
                Line(sb, X(d), T, X(d), T + ph, "#7aa7f0", "3,4");
                sb.Append("<text x='").Append(F(X(d) + (d < 0 ? -4 : 4))).Append("' y='").Append(F(T + 11)).Append("' text-anchor='")
                  .Append(d < 0 ? "end" : "start").Append("' fill='#5b8bd9'>PM ").Append(d < 0 ? "-" : "+").Append("15%</text>");
            }

            // Each symbol faint (hover for its name) when there are several; the total on top.
            if (pos.Count > 1)
                foreach (var p in pos)
                    sb.Append(Polyline(moves, p.Stress, X, Y, "#c9c9c9", 1, p.Underlying + ": " + Money(p.Stress[0]) + " at -50%, " + Money(p.Stress[n - 1]) + " at +50%"));
            sb.Append(Polyline(moves, total, X, Y, TotalColor, 2.5, fOne ? sSymbol : "All positions"));

            // Hover: one band per step with the total and, for all positions, the biggest losers there.
            for (int i = 0; i < n; i++)
            {
                double xl = i == 0 ? X(moves[0]) : (X(moves[i - 1]) + X(moves[i])) / 2;
                double xr = i == n - 1 ? X(moves[n - 1]) : (X(moves[i]) + X(moves[i + 1])) / 2;
                var tip = new StringBuilder();
                if (fOne) tip.Append(sSymbol).Append(' ').Append(Pct(moves[i])).Append(price.HasValue ? " (" + Price(price.Value * (1 + moves[i])) + ")" : "");
                else tip.Append("Underlyings ").Append(Pct(moves[i]));
                tip.Append(": ").Append(Money(total[i])).Append(OfNetLiq(total[i], netLiq));
                if (!fOne)
                    foreach (var p in pos.Where(p => p.Stress[i] < 0).OrderBy(p => p.Stress[i]).Take(3))
                        tip.Append("\n  ").Append(p.Underlying).Append(' ').Append(Money(p.Stress[i]));
                sb.Append("<rect x='").Append(F(xl)).Append("' y='").Append(F(T)).Append("' width='").Append(F(Math.Max(1, xr - xl)))
                  .Append("' height='").Append(F(ph)).Append("' fill='transparent'><title>").Append(Esc(tip.ToString()).Replace("\n", "&#10;"))
                  .Append("</title></rect>");
            }

            // Header: what it is, the worst case and the portfolio margin range.
            int iWorst = Array.IndexOf(total, total.Min());
            int iDn = Nearest(moves, -PmRange), iUp = Nearest(moves, PmRange);
            string sTitle = fOne ? "Stress test: " + sSymbol + " moves -50% .. +50%, implied volatility held"
                : "Stress test: every underlying moves together, implied volatility held";
            sb.Append("<text x='").Append(L).Append("' y='15' font-weight='bold' fill='#333'>").Append(Esc(sTitle)).Append("</text>");
            string sLine = total[iWorst] < 0
                ? "Worst: " + Money(total[iWorst]) + " at " + Pct(moves[iWorst]) + OfNetLiq(total[iWorst], netLiq)
                : "No loss anywhere from -50% to +50%";
            sLine += "     At -15%: " + Money(total[iDn]) + "   at +15%: " + Money(total[iUp]) + " (portfolio margin range)";
            if (pos.Count < all.Count) sLine += "     " + (all.Count - pos.Count) + " symbol(s) without a price left out";
            sb.Append("<text x='").Append(L).Append("' y='31' fill='").Append(total[iWorst] < 0 ? "#b3261e" : "#1e8e3e").Append("'>")
              .Append(Esc(sLine)).Append("</text>");
            sb.Append("</svg>");
            return sb.ToString();
        }

        private static string Polyline(List<double> xs, IList<double> ys, Func<double, double> X, Func<double, double> Y, string sColor, double dWidth, string sTitle)
        {
            var sb = new StringBuilder("<polyline fill='none' stroke='" + sColor + "' stroke-width='" + F(dWidth) + "' stroke-linejoin='round' points='");
            for (int i = 0; i < xs.Count; i++) sb.Append(F(X(xs[i]))).Append(',').Append(F(Y(ys[i]))).Append(' ');
            sb.Append("'><title>").Append(Esc(sTitle)).Append("</title></polyline>");
            return sb.ToString();
        }

        private static void Rect(StringBuilder sb, double x, double y, double w, double h, string sFill)
        {
            sb.Append("<rect x='").Append(F(x)).Append("' y='").Append(F(y)).Append("' width='").Append(F(w)).Append("' height='").Append(F(h))
              .Append("' fill='").Append(sFill).Append("'/>");
        }

        private static void Line(StringBuilder sb, double x1, double y1, double x2, double y2, string sColor, string sDash)
        {
            sb.Append("<line x1='").Append(F(x1)).Append("' y1='").Append(F(y1)).Append("' x2='").Append(F(x2)).Append("' y2='").Append(F(y2))
              .Append("' stroke='").Append(sColor).Append("'").Append(sDash != "" ? " stroke-dasharray='" + sDash + "'" : "").Append("/>");
        }

        // Round tick values (1, 2, 2.5, 5 x 10^n) covering [lo, hi].
        private static List<double> NiceTicks(double lo, double hi, int nTarget)
        {
            var list = new List<double>();
            double raw = (hi - lo) / Math.Max(1, nTarget);
            double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * mag).First(s => s >= raw);
            for (double v = Math.Ceiling(lo / step) * step; v <= hi; v += step) list.Add(Math.Abs(v) < step / 1e6 ? 0 : v);
            return list;
        }

        private static int Nearest(List<double> moves, double d)
        {
            int best = 0;
            for (int i = 1; i < moves.Count; i++) if (Math.Abs(moves[i] - d) < Math.Abs(moves[best] - d)) best = i;
            return best;
        }

        private static string OfNetLiq(double d, double? netLiq)
        {
            return netLiq > 0 ? " (" + (d / netLiq.Value * 100).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "% of net liq)" : "";
        }

        private static string Money(double d)
        {
            return d.ToString("+$#,0;-$#,0;$0", CultureInfo.InvariantCulture);
        }

        private static string Price(double d)
        {
            return d.ToString("#,0.00", CultureInfo.InvariantCulture);
        }

        private static string Pct(double d)
        {
            return (d * 100).ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture) + "%";
        }

        private static string F(double d)
        {
            return d.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static string Esc(string s)
        {
            return WebUtility.HtmlEncode(s);
        }
    }
}
