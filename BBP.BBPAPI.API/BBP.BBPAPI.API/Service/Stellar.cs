using BBPModelShared;
using BMSCommon.Model;
using LaunchDarkly.EventSource;
using Newtonsoft.Json.Linq;
using StellarDotnetSdk;
using StellarDotnetSdk.Accounts;
using StellarDotnetSdk.Assets;
using StellarDotnetSdk.Operations;
using StellarDotnetSdk.Requests;
using StellarDotnetSdk.Responses;
using StellarDotnetSdk.Transactions;
using System.Text;
using Xrpl.Wallet;
using static BMSCommon.Common;

namespace BBP.CORE.API.Service
{

    public class AltcoinMoneyOps
    {
        private static string msStellarServer = "https://horizon.stellar.org";
        private static string msStellarMainNetPassPhrase = "Public Global Stellar Network ; September 2015";

        private static async Task<bool> CreateStellarAccount(Server server,
                KeyPair destination, KeyPair source)
        {
            var sourceAccount = await server.Accounts.Account(source.AccountId).ConfigureAwait(false);

            var transaction = new TransactionBuilder(sourceAccount)
                .AddOperation(new CreateAccountOperation(destination, "1"))
                .Build();
            #pragma warning disable
            Network nc = new Network(msStellarMainNetPassPhrase);
            transaction.Sign(source, nc);
            var response = await server.SubmitTransaction(transaction).ConfigureAwait(false);
            if (response.IsSuccess)
            {
                BMSCommon.Common.Log("Create account response: " + response.Hash);
                return true;
            }
            else
            {
                BMSCommon.Common.Log("TransactionResultCode: " +
                    response.SubmitTransactionResponseExtras.ExtrasResultCodes.TransactionResultCode ?? "null");

                return false;
            }
        }






        public static async Task<DACResult> SendStellar(string sPrivKey, string sDest, string sMemo, string sAmt)
        {
            DACResult b1 = new DACResult();
            try
            {
                var server = new  Server(msStellarServer);
                KeyPair kpSource = Stellar.GetStellarKeyPair(sPrivKey);
                KeyPair kpDest = KeyPair.FromAccountId(sDest);
                AccountsRequestBuilder arb = server.Accounts;
                var sourceAccount = await server.Accounts.Account(kpSource.AccountId);
                try
                {
                    var destAccount = await server.Accounts.Account(kpDest.AccountId);
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("Not Found"))
                    {
                        bool fOK = await CreateStellarAccount(server, kpDest, kpSource);
                    }
                }

                string sMyBal = sourceAccount.Balances[0].BalanceString;
                string sMyAddress = kpSource.Address.ToString();
                TransactionBuilder txBuilder = new TransactionBuilder(sourceAccount);
                var tx = txBuilder.AddOperation(new PaymentOperation(kpDest,
                    new AssetTypeNative(), sAmt)).AddMemo(StellarDotnetSdk.Memos.Memo.Text(sMemo)).Build();
                Network nc = new Network(msStellarMainNetPassPhrase);
                tx.Sign(kpSource, nc);
                SubmitTransactionResponse? str = await server.SubmitTransaction(tx);
                if (str == null)
                {
                    b1.Error = "Unknown response.";
                    b1.Result = false;
                    return b1;
                }
                b1.TXID = str.Hash;
                b1.Response = str.Result.ToString();

                if (b1.Response==null)
                {
                    throw new Exception("null");
                }
                if (b1.Response.Contains("Success"))
                {
                    b1.Result = true;
                }
                return b1;
            }
            catch (Exception ex)
            {
                b1.Result = false;
                b1.Error = ex.Message;
                return b1;
            }
        }
    }
    public class Stellar
    {

        public static KeyPair GetStellarKeyPair(string sSeed)
        {
            byte[] b = Encoding.ASCII.GetBytes(sSeed);
            byte[] c = new byte[32];
            Array.Copy(b, c, 32);
            KeyPair s1 = KeyPair.FromSecretSeed(c);
            return s1;
        }
        public static XrplWallet XRPWalletFromSeed(string seed)
        {
            byte[] b = Encoding.ASCII.GetBytes(seed);
            byte[] c = new byte[16];
            Array.Copy(b, c, 16);
            XrplWallet wallet = XrplWallet.FromEntropy(c);
            return wallet;
        }

        public static async Task<double> GetXRPBalance(string sXRPAddress)
        {
            try
            {
                HttpClient client = new HttpClient();
                string url = "https://s1.ripple.com:51234/";
                var request = new
                {
                        method = "account_info",
                        @params = new[]
                    {
                        new
                        {
                            account = sXRPAddress,
                            ledger_index = "validated"
                        }   
                    }
                };

                var response = await client.PostAsJsonAsync(url, request);
                var responseString = await response.Content.ReadAsStringAsync();
                var jsonResponse = JObject.Parse(responseString);
                if (jsonResponse != null)
                {
                    var node = jsonResponse["result"];
                    if (node != null)
                    {
                        #pragma warning disable 8602
                        var balance = node["account_data"]["Balance"].ToString();
                        double nBalance = GetDouble(balance) / 1000000;
                        return nBalance;
                    }
                }
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return 0;
        }

        public static async Task<double> GetXLMBalance(string sAddress)
        {
            var server = new StellarDotnetSdk.Server("https://horizon.stellar.org");
            double nBalance = 0;
            try
            {
                // Load the account details
                var account = await server.Accounts.Account(sAddress);

                // Iterate through the balances and print them
                foreach (var balance in account.Balances)
                {
                    nBalance += GetDouble(balance.BalanceString);
                    BMSCommon.Common.Log($"Asset Type: {balance.AssetType}, Balance: {balance.BalanceString}");
                }
                return nBalance;
            }
            catch (Exception e)
            {
                BMSCommon.Common.Log($"Error: {e.Message}");
                return 0;
            }
        }
    }
}
