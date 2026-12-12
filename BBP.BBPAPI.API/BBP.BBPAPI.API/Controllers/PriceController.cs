using BBP.CORE.API.Internal;
using BBP.CORE.API.Service;
using BBP.CORE.API.Service.BBP.CORE.API.Utilities;
using BBP.CORE.API.Utilities;
using BBPAPI;
using BMSCommon.Model;
using Microsoft.AspNetCore.Mvc;
using static BBP.CORE.API.Internal.BaseApiController;

namespace bbp.core.api.Controllers;

[ApiController]
public class PriceController
{
    public PriceController()
    {
    }

    [RequireUser]
    [HttpGet]
    [Route("api/PriceController/GetCryptoPrice")]
    public string GetCryptoPrice([FromQuery] string symbolpair)
    {
        try
        {
            HomogenizedPrice hp = CryptoPriceFunction.GetCryptoPrice(symbolpair);
            string result = $"{hp.MidPoint:F8}";
            return result;
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log("GCP::" + ex.Message);
            return "-1";
        }
    }


    public static double GetBBPBalance(string sAddress)
    {
        string sBBPUTXO = WebRPC.GetAddressUTXOs(false, sAddress);
        double nBal = WebRPC.GetBalanceFromUtxos(sBBPUTXO);
        return nBal;
    }


    // Retired 2026-11-22 (exchange design 1.0, only the old TCPServer called them): api/PriceController/GetALTBalance
    // (DOGE via BlockCypher, XLM, XRP) and api/AtomicTrading/GetALTPublicKey (took an encrypted private key in a header).


}

