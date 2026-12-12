using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPModelShared
{
    public class OptionChart
    {

        public List<BankHistory> history { get; set; } = new List<BankHistory>();
        public string Title { get; set; } = String.Empty;
        public string Legend1 { get; set; } = String.Empty;
        public string Legend2 { get; set; } = String.Empty;
        public string YAxisLegend { get; set; } = String.Empty;
        public string XAxisLegend { get; set; } = String.Empty;
    }

    public class BankHistory
    {
        public int Sequence { get; set; }
        public double Balance { get; set; }
        public double BalanceFuture { get; set; }
        public double PMRequirements { get; set; } = 0;
        public DateTime AsOf { get; set; }
    }

}
