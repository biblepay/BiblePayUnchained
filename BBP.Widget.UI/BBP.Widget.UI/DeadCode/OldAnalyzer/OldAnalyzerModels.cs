using System;
using System.Collections.Generic;

namespace BBP.WIDGET.UI.Models
{
    // Moved from Models/clsModels.cs with the old Options Analyzer (2026-12-12): only the Analyzer used them.
    public class OptionPosition
    {
        public List<OptionLeg> Legs { get; set; } = new List<OptionLeg>();
        public string Symbol { get; set; } = String.Empty;
        public double Price { get; set; } = 0;
    }

    public class OptionLeg
    {
        public string BuySellFlag { get; set; } = String.Empty;
        public int Quantity { get; set; } = 0;
        public DateTime Expiration { get; set; }= DateTime.MinValue;
        public double Strike { get; set; } = 0;
        public string PutCallFlag { get; set; } = String.Empty;
        public WidgetRow myWidgetRow { get; set; } = new WidgetRow();
    }
}