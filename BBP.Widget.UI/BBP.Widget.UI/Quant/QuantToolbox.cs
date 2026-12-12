using BBPModelShared.Quant;
using System;
using System.Collections.Generic;
using System.Drawing;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // Toolbox (Home tab, wrench button): tools that work on the position held in one symbol. The symbol starts as the
    // one being viewed and can be typed over. One launch button per tool.
    //   Lighten Position      - one order of up to 4 legs that trims the position (QuantLightenPosition).
    //   Close Entire Position - "get me out of here": closing orders for everything held (QuantCloseAllPosition).
    public class QuantToolbox : Form
    {
        // A real order was sent from a tool (its trade id), and a tool's trade to finish on the Trade tab (legs, note).
        public event Action<string> OrderPlaced;
        public event Action<List<QuantOrderLeg>, string> OpenInTradeTab;

        private readonly TextBox txtSymbol = new TextBox();

        public QuantToolbox(string sSymbol)
        {
            Text = "Toolbox";
            ClientSize = new Size(420, 300);   // the Close hint ends ~250; the report button sits under it
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Fixed;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new Label { Text = "Symbol", Location = new Point(16, 22), Size = new Size(70, 20) });
            txtSymbol.Location = new Point(90, 16);
            txtSymbol.Size = new Size(120, 30);
            txtSymbol.CharacterCasing = CharacterCasing.Upper;
            txtSymbol.MaxLength = 10;
            txtSymbol.Text = sSymbol ?? "";
            txtSymbol.Watermark = "e.g. SPY";
            Controls.Add(txtSymbol);
            Controls.Add(new Label
            {
                Text = "Type another symbol to work on that position instead.",
                Location = new Point(16, 52), Size = new Size(390, 20), ForeColor = Color.Gray,
            });

            AddTool("Lighten Position", "Trim the position with one order of up to 4 legs: choose how much to close and the change in delta and theta.",
                80, true, (s, e) => OpenLighten());
            AddTool("Close Entire Position", "Get me out of here: close everything held in the symbol with 4-leg orders, each delta neutral, auto-worked to a fill.",
                170, true, (s, e) => OpenCloseAll());
            var btnReport = new Button
            {
                Text = "Get Me Out Report", Location = new Point(206, 254), Size = new Size(200, 30),
                ImageSource = "resource.wx/Wisej.Ext.FontAwesome/bar-chart.svg",
                ToolTipText = "How your Get Me Out runs filled against the mid when sent (each run's own orders only)",
            };
            btnReport.Click += (s, e) => new QuantCloseReport("").Show();
            Controls.Add(btnReport);
        }

        private void AddTool(string sName, string sHint, int y, bool fEnabled, EventHandler click)
        {
            var b = new Button
            {
                Text = sName, Location = new Point(16, y), Size = new Size(180, 40), Enabled = fEnabled,
                ImageSource = sName.StartsWith("Close") ? "resource.wx/Wisej.Ext.FontAwesome/sign-out.svg" : "resource.wx/Wisej.Ext.FontAwesome/sliders.svg",
            };
            if (click != null) b.Click += click;
            Controls.Add(b);
            Controls.Add(new Label { Text = sHint, Location = new Point(206, y - 2), Size = new Size(200, 80), ForeColor = fEnabled ? Color.Black : Color.Gray });
        }

        private string Symbol()
        {
            return (txtSymbol.Text ?? "").Trim().ToUpperInvariant();
        }

        private void OpenLighten()
        {
            if (Symbol() == "") { AlertBox.Show("Enter a symbol.", MessageBoxIcon.Warning); return; }
            var f = new QuantLightenPosition(Symbol());
            f.OrderPlaced += id => { if (OrderPlaced != null) OrderPlaced(id); };
            f.OpenInTradeTab += (legs, note) => { if (OpenInTradeTab != null) OpenInTradeTab(legs, note); };
            f.Show();
        }

        private void OpenCloseAll()
        {
            if (Symbol() == "") { AlertBox.Show("Enter a symbol.", MessageBoxIcon.Warning); return; }
            var f = new QuantCloseAllPosition(Symbol());
            f.OrderPlaced += id => { if (OrderPlaced != null) OrderPlaced(id); };
            f.Show();
        }
    }
}
