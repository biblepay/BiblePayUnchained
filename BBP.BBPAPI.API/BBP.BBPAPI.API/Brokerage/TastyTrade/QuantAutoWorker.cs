namespace BBP.CORE.API.Brokerage.TastyTrade
{
    // Works auto-work trades (OrderService.AutoWorkTick) every few seconds, whether or not anyone has Quant open.
    // Off when bms.conf quant_autowork = 0 (e.g. on a second API server, so two servers never step the same order).
    public class QuantAutoWorker : BackgroundService
    {
        public static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(5);

        protected override async Task ExecuteAsync(CancellationToken stop)
        {
            if (!QuantSettings.AutoWorkEnabled)
            {
                BMSCommon.Common.Log("QuantAutoWorker: off (bms.conf quant_autowork = 0).");
                return;
            }
            using var timer = new PeriodicTimer(CheckEvery);
            while (await timer.WaitForNextTickAsync(stop))
            {
                try
                {
                    await OrderService.AutoWorkTick();
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("QuantAutoWorker: " + ex.Message);
                }
            }
        }
    }
}
