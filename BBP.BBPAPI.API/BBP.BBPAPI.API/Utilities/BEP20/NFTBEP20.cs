using BBP.CORE.API.Database;
using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Nethereum.ABI.FunctionEncoding.Attributes;
using Nethereum.Contracts;
using Nethereum.Web3;
using System.Numerics;
using static BBP.CORE.API.Utilities.Ethereum;
using static BBPAPI.DB;
using static BMSCommon.Encryption;

namespace BBP.CORE.API.Utilities.BEP20
{
    public class NFTBEP20
    {
        public class NFTPayload
        {
            public string name { get; set; }
            public string external_url { get; set; } = String.Empty;
            public string description { get; set; }
            public List<AttributeValue> attributes { get; set; }
            public double royalty { get; set; }
            public List<string> creator { get; set; }
            public string image { get; set; }
            public string fileType { get; set; }
            public string preview { get; set; }
            public NFTPayload()
            {
                name = String.Empty;
                description = String.Empty;
                attributes = new List<AttributeValue>();
                royalty = 0;
                creator = new List<string>();
                image = String.Empty;
                fileType = String.Empty;
                preview = String.Empty;
            }

            public static string CreateJsonPayload(RetiredNFT n, string sURL)
            {
                NFTPayload p = new NFTPayload();
                p.name = n.Name;
                p.external_url = sURL;
                p.description = n.Description;
                p.attributes.Add(new AttributeValue { trait_type = "Type", value = n.Type });
                if (n.TreasureChestURL != null && n.TreasureChestURL.Length > 2)
                {
                    p.attributes.Add(new AttributeValue { trait_type = "Treasure Chest", value = "Contains Treasure Chest" });
                    p.attributes.Add(new AttributeValue { trait_type = "Treasure Chest Description", value = n.TreasureChestDescription });
                }
                if (n.SoulBound == 1)
                {
                    p.attributes.Add(new AttributeValue { trait_type = "Soul Bound", value = "True" });
                }
                p.creator.Add("BiblePay User");
                p.fileType = BMSCommon.Encryption.GetContentType(n.AssetURL);
                p.image = GetImageEncodedURL(n.AssetURL);
                string data = Newtonsoft.Json.JsonConvert.SerializeObject(p, Newtonsoft.Json.Formatting.Indented);
                return data;
            }
            public static string CreateJsonPayloadTreasureChest(RetiredNFT n)
            {
                NFTPayload p = new NFTPayload();
                p.name = n.Name;
                p.description = n.TreasureChestDescription;
                p.attributes.Add(new AttributeValue { trait_type = "Type", value = n.Type });
                p.attributes.Add(new AttributeValue { trait_type = "Treasure Chest", value = "Contains Treasure Chest" });
                p.attributes.Add(new AttributeValue { trait_type = "Treasure Chest URL", value = GetImageEncodedURL(n.TreasureChestURL) });
                p.fileType = BMSCommon.Encryption.GetContentType(n.TreasureChestURL);
                if (p.fileType.Contains("image"))
                {
                    p.image = n.TreasureChestURL;
                }
                string data = Newtonsoft.Json.JsonConvert.SerializeObject(p, Newtonsoft.Json.Formatting.Indented);
                return data;
            }

            public static string sCDN = "https://api.biblepay.org/api/pin/getdata/";
            public static string GetImageEncodedURL(string sURL)
            {
                sURL = sURL.ToStr();
                string sURLLow = sCDN + HexadecimalEncoding.StringToHex(sURL);
                return sURLLow;
            }

            public static async Task<bool> SetNFTJsonProperties(RetiredNFT n)
            {
                try
                {
                    string sTempDir = System.IO.Path.GetTempPath();
                    //int nTokenID = -1;
                    //n.TokenID = nTokenID.ToString();
                    string sPath = n.TokenID.ToString() + ".json";
                    string sFullPath = System.IO.Path.Combine(sTempDir, sPath);
                    string sFullURL = "https://api.biblepay.org/api/pin/getnft/" + n.TokenID.ToString();
                    string sData = CreateJsonPayload(n, sFullURL);
                    System.IO.File.WriteAllText(sFullPath, sData);
                    string sDest = "nft/" + n.TokenID.ToString();
                    string sStorageKey = BMSCommon.Common.GetConfigKeyValue("foundationprivkey");

                    string url = await StorjIO.StorjUpload(sFullPath, sDest, sStorageKey);
                    n.JSONURL = url;
                    // TreasureChest
                    int nTCID = BMSCommon.Common.UnixTimestamp();
                    string sTCPath = nTCID.ToString() + ".json";
                    string sTCFullPath = System.IO.Path.Combine(sTempDir, sTCPath);
                    string sDestTC = "nft/" + nTCID.ToString();
                    string sDataTC = CreateJsonPayloadTreasureChest(n);
                    System.IO.File.WriteAllText(sTCFullPath, sDataTC);
                    string urlTC = await StorjIO.StorjUpload(sTCFullPath, sDestTC, sStorageKey);
                    n.TreasureChestJSONURL = urlTC;
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }

        }

        [Function("safeMint", "bool")]
        public class safeMintFunction : FunctionMessage
        {
            [Parameter("address", "to", 0)]
            public string to { get; set; } = String.Empty;

            [Parameter("uint256", "tokenId", 1)]
            public BigInteger tokenId { get; set; }

            [Parameter("string", "uri", 2)]
            public string uri { get; set; } = String.Empty;
        }


        public class AttributeValue
        {
            public string trait_type { get; set; }
            public string value { get; set; }
            public AttributeValue()
            {
                trait_type = String.Empty;
                value = String.Empty;

            }
        }

            private static Contract GetNft712Contract(Web3 web, string sContractAddress)
            {
                string sJson = EthereumProcs.GetContractABI("NFT-GENERAL");
                var contract = web.Eth.GetContract(sJson, sContractAddress);
                return contract;
            }


            public static string GetNFTContractAddress(RetiredNFT n)
            {
                // store the type of nft on the server.
                return msBBPNFTContract;
            }

            public static async Task<bool> SetApproveNFTBNB(string sContractAddress,
                string sApproveAddress, int nTokenID, BBPKeyPair bpk)
            {
                try
                {
                    // Allows the storefront to manipulate the properties of the NFT
                    Web3 web3 = GetWeb3ConnectionBSC(bpk);
                    BigInteger binTokenID = new BigInteger(nTokenID.ToInt32());
                    var binHandler = web3.Eth.GetContractTransactionHandler<ApproveFunction>();
                    var binObj = new ApproveFunction()
                    {
                        TokenID = binTokenID,
                        to = sApproveAddress
                    };
                    var transactionReceipt = await binHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, binObj);
                    Ethereum.EnsureReceiptSucceeded(transactionReceipt, "NFT approve");   // reverted = failure (2026-11-21)
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public static async Task<OrderResult> SetBNBNFT(string sContractAddress, RetiredNFT n, int nTokenIDIn, BBPKeyPair EthPair)
            {
                OrderResult or = new OrderResult();
                try
                {
                    BigInteger nTokenID = new BigInteger(nTokenIDIn.ToInt32());
                    RetiredNFT nOld = await GetBNBNFT(sContractAddress, nTokenID);
                    Web3 web3 = GetWeb3ConnectionBSC(EthPair);
                    var contract = GetNft712Contract(web3, sContractAddress);
                    if (nOld.BuyItNowAmount != n.BuyItNowAmount)
                    {
                        BigInteger bin = ToWei(n.BuyItNowAmount);
                        var binHandler = web3.Eth.GetContractTransactionHandler<SetBuyItNowAmountFunction>();
                        var binObj = new SetBuyItNowAmountFunction()
                        {
                            TokenID = nTokenID,
                            buyItNowAmount = bin
                        };
                        var transactionReceipt = await binHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, binObj);
                        var transferValidityStatus = transactionReceipt.Status.Value;
                    if (transferValidityStatus.ToString() != "1")
                    {
                        or.Error = "Cannot set buy it now amount.";
                        return or;
                    }
                }

                    // Field 2
                    if (nOld.Marketable != n.Marketable)
                    {
                        var marketableHandler = web3.Eth.GetContractTransactionHandler<SetIsMarketableFunction>();
                        var marketableObj = new SetIsMarketableFunction()
                        {
                            TokenID = nTokenID,
                            isMarketable = n.Marketable.IntToBoolean()
                        };
                        if (nOld.SoulBound == 1 && n.Marketable == 1)
                        {
                        or.Error = "Sorry you cannot update marketable on soulbound nft";
                        return or;
                    }
                        var f2 = await marketableHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, marketableObj);
                        Ethereum.EnsureReceiptSucceeded(f2, "Set marketable");
                }
                    // Field 3
                    if (nOld.Deleted != n.Deleted)
                    {
                        var deletedHandler = web3.Eth.GetContractTransactionHandler<SetIsDeletedFunction>();
                        var deletedObj = new SetIsDeletedFunction()
                        {
                            TokenID = nTokenID,
                            isDeleted = n.Deleted.IntToBoolean()
                        };
                        var f5 = await deletedHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, deletedObj);
                        Ethereum.EnsureReceiptSucceeded(f5, "Set deleted");
                    }
                    // Field 4
                    if (nOld.SoulBound != n.SoulBound)
                    {
                        var soulBoundHandler = web3.Eth.GetContractTransactionHandler<SetIsSoulBoundFunction>();
                        var soulBoundObj = new SetIsSoulBoundFunction()
                        {
                            TokenID = nTokenID,
                            isSoulBound = n.SoulBound.IntToBoolean()
                        };
                        try
                        {
                            var f8 = await soulBoundHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, soulBoundObj);
                            Ethereum.EnsureReceiptSucceeded(f8, "Set soulbound");
                        }
                        catch (Exception ex)
                        {
                            or.Error = "Cannot set soulbound to false if it is true.";
                            return or;
                        }
                }

                    if (nOld.TreasureChest != n.TreasureChest)
                    {
                        // field 5
                        BigInteger tc = BigInteger.Parse(n.TreasureChest);
                        var tcHandler = web3.Eth.GetContractTransactionHandler<SetTreasureChestFunction>();
                        var tcObj = new SetTreasureChestFunction()
                        {
                            TokenID = nTokenID,
                            TreasureChestID = tc
                        };
                        var f11 = await tcHandler.SendRequestAndWaitForReceiptAsync(sContractAddress, tcObj);
                        Ethereum.EnsureReceiptSucceeded(f11, "Set treasure chest");
                    }
                }
                catch (Exception ex)
                {
                or.Error = ex.Message;
                return or;
                }
            return or;

            }


        [Function("BuyItNow", "uint256")]
        public class BuyItNowFunction2 : FunctionMessage
        {
            [Parameter("address", "from", 0)]
            public string from { get; set; } = String.Empty;

            [Parameter("address", "to", 1)]
            public string to { get; set; } = String.Empty;

            [Parameter("uint256", "tokenId", 2)]
            public BigInteger tokenId { get; set; }
        }


        [Function("withdraw", "uint256")]
        public class WithdrawFunction2 : FunctionMessage
        {
            [Parameter("address", "to", 0)]
            public string to { get; set; } = String.Empty;

                [Parameter("uint256", "withdrawAmount", 1)]
                public BigInteger withdrawAmount { get; set; }
        }

            [Function("MakeDeposit", "uint256")]
            public class MakeDepositFunction : FunctionMessage
            {
                [Parameter("address", "_from", 1)]
                public string From { get; set; } = String.Empty;

                [Parameter("uint", "AmountIn", 2)]
                public BigInteger Amount { get; set; }
            }


        [Function("setApprovalForAll")]
        public class SetApprovalForAllFunction : FunctionMessage
        {
            [Parameter("address", "_operator", 1)]
            public string Operator { get; set; }

            [Parameter("bool", "_approved", 2)]
            public bool Approved { get; set; }
        }


        public static async Task<OrderResult> SetApproveForAllNFT(BBPKeyPair ercbp, string sNFTContractAddress, string to, string from)
        {
            OrderResult or = new OrderResult();

            try
            {
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, sNFTContractAddress);

                var setApprovalMessage = new SetApprovalForAllFunction
                {
                    Operator = to,
                    Approved = true, // Set to false to revoke
                    FromAddress = from
                };

                // Get contract handler and send transaction
                var contractHandler = web3.Eth.GetContractHandler(sNFTContractAddress);
                var transactionReceipt = await contractHandler.SendRequestAndWaitForReceiptAsync(setApprovalMessage);
                Ethereum.EnsureReceiptSucceeded(transactionReceipt, "NFT approval for all");
                or.TXID2 = transactionReceipt.TransactionHash.ToStr();
                return or;
            }
            catch(Exception ex)
            {
                or.Error = ex.Message;
                return or;
            }
        }


        public static async Task<OrderResult> NFT_BuyItNow(BBPKeyPair ercbp, string sNFTContractAddress,
                string from, string to, int tokenId, double nAmount)
            {
                OrderResult or = new OrderResult();
                BBPKeyPair kpFoundation = GetFoundationERC20KeyPair();

                try
                {

                BigInteger bigAmt = ((decimal)nAmount).ToBigIntPower(18);
                Web3 web3 = GetWeb3ConnectionBSC(ercbp);
                var contract = GetERC20Contract2(web3, sNFTContractAddress);

                // approve coins to transfer.
                var contractBBPERC20 = GetERC20BSCGenericContract(web3, msBBPERC20Contract);
                var erc20Service = web3.Eth.ERC20.GetContractService(msBBPERC20Contract);
                var transactionReceiptApprove = await erc20Service.ApproveRequestAndWaitForReceiptAsync(
                    sNFTContractAddress, bigAmt);
                // Each step must really succeed: the controller records the buyer as the new owner when this returns
                // without an error, and EditNFT trusts that stored owner. (2026-11-20)
                Ethereum.EnsureReceiptSucceeded(transactionReceiptApprove, "Approve");

                // Make Deposit

                web3 = GetWeb3ConnectionBSC(ercbp);

                var makeDepositFunction = contract.GetFunction("MakeDeposit");
                    BigInteger amountToTake = ToWei(nAmount);
                    var transferHandler = web3.Eth.GetContractTransactionHandler<MakeDepositFunction>();
                    var transfer = new MakeDepositFunction()
                    {
                        From = ercbp.PubKey,
                        Amount = amountToTake
                    };
                    var transactionReceipt2 = await transferHandler.SendRequestAndWaitForReceiptAsync(sNFTContractAddress, transfer);
                    Ethereum.EnsureReceiptSucceeded(transactionReceipt2, "NFT deposit");
                    or.TXID = transactionReceipt2.TransactionHash.ToString();
                    // End of Make Deposit.

                    var thandler = web3.Eth.GetContractTransactionHandler<BuyItNowFunction2>();
                    var trans = new BuyItNowFunction2()
                    {
                        //nftContract = sNFTContractAddress,
                        from = from,
                        to = to,
                        tokenId = tokenId
                    };

                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(14));
                    var transactionReceipt22 = await thandler.SendRequestAndWaitForReceiptAsync(sNFTContractAddress, trans);
                    Ethereum.EnsureReceiptSucceeded(transactionReceipt22, "NFT purchase");
                    or.TXID2 = transactionReceipt22.TransactionHash.ToString();
                    return or;
                }
                catch (Exception ex)
                {
                    or.Error = ex.Message;
                    return or;
                }
            }

            public static async Task<OrderResult> WithdrawMoneyFromNFTContract(BBPKeyPair bkp, string sNFTContractAddress, string to, double nAmount)
            {
                OrderResult or = new OrderResult();
                try
                {
                    Web3 web3 = Ethereum.GetWeb3ConnectionBSC(bkp);
                    var contract =  GetNft712Contract(web3, sNFTContractAddress);
                    var withdrawFunction = contract.GetFunction("withdraw");
                    BigInteger amountToTake = new BigInteger(nAmount * (1000000000000000000));
                    var transferHandler = web3.Eth.GetContractTransactionHandler<WithdrawFunction2>();
                    var transfer = new WithdrawFunction2()
                    {
                        to = to,
                        withdrawAmount = amountToTake
                    };
                    var transactionReceipt = await transferHandler.SendRequestAndWaitForReceiptAsync(sNFTContractAddress, transfer);
                    Ethereum.EnsureReceiptSucceeded(transactionReceipt, "NFT withdraw");
                    or.TXID = transactionReceipt.TransactionHash.ToString();   // was the status ("1"/"0"), not the txid
                }
                catch (Exception ex)
                {
                    or.Error = ex.Message;
                }
                return or;

            }

            [Function("setIsSoulBound", "bool")]
            public class SetIsSoulBoundFunction : FunctionMessage
            {
                [Parameter("uint256", "tokenId", 1)]
                public BigInteger TokenID { get; set; }

                [Parameter("bool", "isSoulBound", 2)]
                public bool isSoulBound { get; set; }
            }



            // The NFT's current owner, read from the chain (ERC-721 ownerOf). Empty if it can't be read. (2026-11-21)
            public static async Task<string> GetNFTOwner(string sNFTContractAddress, int nTokenID)
            {
                try
                {
                    Web3 web3 = Ethereum.GetWeb3ConnectionBSC(GetFoundationERC20KeyPair());
                    var contract = GetNft712Contract(web3, sNFTContractAddress);
                    return await contract.GetFunction("ownerOf").CallAsync<string>(new BigInteger(nTokenID));
                }
                catch (Exception)
                {
                    return String.Empty;
                }
            }

            public static async Task<RetiredNFT> GetBNBNFT(string sNFTContractAddress, BigInteger nTokenID)
            {
                RetiredNFT n = new RetiredNFT();

                try
                {
                    Web3 web3 = Ethereum.GetWeb3ConnectionBSC(GetFoundationERC20KeyPair());
                    var contract = GetNft712Contract(web3, sNFTContractAddress);
                    var IsMarketableFunction = contract.GetFunction("getIsMarketable");
                    var BuyItNowFunction = contract.GetFunction("getBuyItNowAmount");
                    var IsDeletedFunction = contract.GetFunction("getIsDeleted");
                    var IsSoulBoundFunction = contract.GetFunction("getIsSoulBound");
                    bool bMarketable = await IsMarketableFunction.CallAsync<bool>(nTokenID);
                    n.Marketable = bMarketable.ToInt32();
                    BigInteger bin = await BuyItNowFunction.CallAsync<BigInteger>(nTokenID);
                    n.BuyItNowAmount = FromWei(bin);
                    bool bIsDeleted = await IsDeletedFunction.CallAsync<bool>(nTokenID);
                    n.Deleted = bIsDeleted.ToInt32();
                    bool bIsSoulBound = await IsSoulBoundFunction.CallAsync<bool>(nTokenID);
                    n.SoulBound = bIsSoulBound.ToInt32();
                }
                catch (Exception ex)
                {
                    BMSCommon.Common.Log("GetBNBNFT " + nTokenID.ToString() + ": " + ex.Message);
                }
                return n;
            }



            [Function("setTreasureChest", "uint256")]
            public class SetTreasureChestFunction : FunctionMessage
            {
                [Parameter("uint256", "tokenId", 1)]
                public BigInteger TokenID { get; set; }

                [Parameter("uint256", "treasureChestID", 2)]
                public BigInteger TreasureChestID { get; set; }
            }


            [Function("setIsMarketable", "bool")]
            public class SetIsMarketableFunction : FunctionMessage
            {

                [Parameter("uint256", "tokenId", 1)]
                public BigInteger TokenID { get; set; }

                [Parameter("bool", "isMarketable", 2)]
                public bool isMarketable { get; set; }

            }

            [Function("setIsDeleted", "bool")]
            public class SetIsDeletedFunction : FunctionMessage
            {

                [Parameter("uint256", "tokenId", 1)]
                public BigInteger TokenID { get; set; }

                [Parameter("bool", "isDeleted", 2)]
                public bool isDeleted { get; set; }
            }


            [Function("setBuyItNowAmount", "uint256")]
            public class SetBuyItNowAmountFunction : FunctionMessage
            {
                [Parameter("uint256", "tokenId", 1)]
                public BigInteger TokenID { get; set; }

                [Parameter("uint256", "buyItNowAmount", 2)]
                public BigInteger buyItNowAmount { get; set; }
            }


            [Function("approve", "uint256")]
            public class ApproveFunction : FunctionMessage
            {
            [Parameter("address", "to", 1)]
            public string to { get; set; } = String.Empty;

                [Parameter("uint256", "tokenId", 2)]
                public BigInteger TokenID { get; set; }
            }

            public static async Task<OrderResult> MintNFT(BBPKeyPair bkpMinter, RetiredNFT n)
            {
                string sContract = GetNFTContractAddress(n);
                await NFTPayload.SetNFTJsonProperties(n);
                BBPKeyPair kp = Ethereum.GetFoundationERC20KeyPair();
                n.OwnerERC20Address = bkpMinter.PubKey;
                OrderResult or = await MintNFTInternal(sContract, n, n.TokenID, kp, n.JSONURL, bkpMinter.PubKey);
                // Record the NFT (and its owner) only if the mint actually happened on-chain.
                if (String.IsNullOrEmpty(or.Error))
                {
                    NFTProcs.UpsertNFT(n);
                }

                return or;
            }

            private static async Task<OrderResult> MintNFTInternal(string sNFTContractAddress,
                RetiredNFT n, string nTokenID, BBPKeyPair kpMinter, string sURI, string sFirstOwner)
            {
                OrderResult or = new OrderResult();
                try
                {
                    Web3 web3 = GetWeb3ConnectionBSC(kpMinter);
                    var contract = GetNft712Contract(web3, sNFTContractAddress);
                    BigInteger tin = new BigInteger(nTokenID.ToInt32());

                    var mintHandler = web3.Eth.GetContractTransactionHandler<safeMintFunction>();
                    var mObj = new safeMintFunction()
                    {
                        to = sFirstOwner,
                        tokenId = tin,
                        uri = sURI
                    };
               
                    var transactionReceipt = await mintHandler.SendRequestAndWaitForReceiptAsync(sNFTContractAddress, mObj);
                    Ethereum.EnsureReceiptSucceeded(transactionReceipt, "NFT mint");   // reverted = failure (2026-11-21)
                    or.TXID = transactionReceipt.TransactionHash.ToString();
                    //await SetApproveNFTBNB(sNFTContractAddress, kpMinter.PubKey, nTokenID.ToInt32(), kpMinter);

                    await SetBNBNFT(sNFTContractAddress, n, nTokenID.ToInt32(), kpMinter);
                    return or;
                }
                catch (Exception ex)
                {
                    or.Error = ex.Message;
                    return or;
                }
            }


        }

    }

