using BBP.CORE.API.Utilities;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;
using System;
using System.Numerics;
using System.Threading.Tasks;
using static BMSCommon.Encryption;

class NethereumSender
{
    public static async Task<bool> SendBaseGAS(decimal amountInEth, string recipientAddress, string sPrivKey)
    {

        // ======== CONFIGURATION ========
        // Infura project id from bms.conf "infuraprojectid" (2026-11-22: was hardcoded in source). Get one at https://infura.io
        string infuraProjectId = BMSCommon.Common.GetConfigKeyValue("infuraprojectid");
        // ======== VALIDATION ========
        try
        {
            // ======== CONNECT TO INFURA ========
            var account = new Account(sPrivKey);
            var web3 = new Web3(account, $"https://base-sepolia.infura.io/v3/{infuraProjectId}");

            BMSCommon.Common.Log($"Connected to Ethereum network via Infura. Sender: {account.Address}");

            // ======== CONVERT ETH TO WEI ========
            BigInteger amountInWei = Web3.Convert.ToWei(amountInEth);

            // ======== SEND TRANSACTION ========
            var txnHash = await web3.Eth.GetEtherTransferService()
                .TransferEtherAndWaitForReceiptAsync(recipientAddress, amountInEth);

            BMSCommon.Common.Log($"✅ Transaction successful!");
            BMSCommon.Common.Log($"Tx Hash: {txnHash.TransactionHash}");
        }
        catch (Exception ex)
        {
            BMSCommon.Common.Log($"❌ Error: {ex.Message}");
        }
        return true;
    }
}