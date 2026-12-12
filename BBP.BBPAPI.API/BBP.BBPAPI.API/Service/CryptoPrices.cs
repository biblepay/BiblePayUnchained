namespace BBP.CORE.API.Service
{
    using BMSCommon.Model;

    // (2026-11-22) Was in Service/Doge.cs. The rest of that file (Dogone atomic trades, DOGELegacy, BlockCypher DOGE UTXO
    // models) was exchange design 1.0, unused since the MetaMask exchange, and was deleted. The namespace is kept as it was
    // so callers (PriceController, PricingService) keep compiling.
    namespace BBP.CORE.API.Utilities
    {
        public static class CryptoPriceFunction
        {
            public static BinancePrice GetBinancePrice(string symbol)
            {
                string sURL = "https://api.binance.us/api/v3/ticker/price?symbol=" + symbol;
                string sData = BMSCommon.Functions.ExecuteMVCCommand(sURL);
                BinancePrice bp = Newtonsoft.Json.JsonConvert.DeserializeObject<BinancePrice>(sData);
                return bp;
            }

            public static GeminiPrice GetGeminiPrice(string symbol)
            {
                string sURL = "https://api.gemini.com/v1/pubticker/" + symbol;
                string sData = BMSCommon.Functions.ExecuteMVCCommand(sURL);
                GeminiPrice bp = Internal.Utils.Deserialize<GeminiPrice>(sData);
                return bp;
            }

            private static Dictionary<string, HomogenizedPrice> dictHomogenizedPrices = new Dictionary<string, HomogenizedPrice>();
            public static HomogenizedPrice GetCryptoPrice(string symbol)
            {
                symbol = symbol.ToUpper();
                HomogenizedPrice hp = new HomogenizedPrice();
                if (dictHomogenizedPrices.ContainsKey(symbol))
                {
                    hp = dictHomogenizedPrices[symbol];
                    TimeSpan ts = DateTime.Now - hp.Dt;
                    if (ts.TotalSeconds < 60*60)
                    {
                        return hp;
                    }
                }
                if (symbol == "BTCUSD" || symbol == "XLMUSD")
                {
                    BinancePrice bp = GetBinancePrice(symbol);
                    hp.Symbol = symbol;
                    hp.MidPoint = Convert.ToDouble(bp.price);
                }
                else if (symbol == "XRPUSD")
                {
                    GeminiPrice gp = GetGeminiPrice(symbol);
                    hp.Symbol = symbol;
                    hp.MidPoint = Convert.ToDouble(gp.bid);
                }
                else if (symbol == "BBPUSD")
                {
                    HomogenizedPrice dogeusd = GetCryptoPrice("DOGEUSD");
                    HomogenizedPrice bbpdoge = GetCryptoPrice("BBPDOGE");
                    hp.Symbol = "BBPUSD";
                    hp.MidPoint = dogeusd.MidPoint * bbpdoge.MidPoint;
                }
                else if (symbol == "DOGEUSD")
                {
                    BinancePrice gp = GetBinancePrice(symbol);
                    hp.Symbol = symbol;
                    hp.MidPoint = Convert.ToDouble(gp.price);
                }
                if (hp.MidPoint > 0)
                {
                    dictHomogenizedPrices[symbol] = hp;
                }
                return hp;
            }
        }
    }
}
