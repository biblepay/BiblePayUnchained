using System;
using Wisej.Web;


namespace BBP.WIDGET.UI.Resources
{
    public class MetaMask
    {
        public static string GetConnectToMetaMaskJS()
        {
            string sJS = @"

            function stringToHex(str) 
            {
                if (typeof str !== 'string') 
                {
                    throw new TypeError('Input must be a string');
                }
                return Array.from(str)
                    .map(char => char.charCodeAt(0).toString(16).padStart(2, '0'))
                    .join('');
            }


            async function ConnectToMetaMask() 
            {
                // 1. Check if MetaMask is installed
                if (typeof window.ethereum !== 'undefined') 
                {
                    try 
                    {
                        // 2. Connect to MetaMask
                        const accounts = await window.ethereum.request({ method: 'eth_requestAccounts' });
                        const address = accounts[0];
                        // Message to sign
                        const message = 'unchained.biblepay.org.wallet';
                        const hexMessage = stringToHex(message);
                        // 3. Request signature
                        const signature = await window.ethereum.request({
                            method: 'personal_sign',
                            params: [hexMessage, address],
                        });
                        var myAuth = { Address: address, Sig: signature };
                        // Static [WebMethod] in Program.cs (2026-11-22; was App.MainMenu, which went stale after re-login).
                        App.ERC20Authenticate(myAuth);
                        return signature;
                     }
                     catch (error) 
                     {
                        console.error(error);
                     }
                 } 
                else 
               {
                alert('Please install MetaMask!');
               }
            }
            ";
            return sJS;
        }







        public static string Exchange_GetContract1Balance(string sRouterContract)
        {
            string sJS = @"

            function stringToHex(str) 
            {
                if (typeof str !== 'string') 
                {
                    throw new TypeError('Input must be a string');
                }
                return Array.from(str)
                    .map(char => char.charCodeAt(0).toString(16).padStart(2, '0'))
                    .join('');
            }

            console.log(ethers.version);

            const contractABI = [
                {
                    ""inputs"": [],
                    ""name"": ""GetToken1ContractBalance"",
                    ""outputs"": [
                  {
                        ""internalType"": ""uint256"",
                        ""name"": """",
                        ""type"": ""uint256""
                  }
            ],
                ""stateMutability"": ""view"",
                ""type"": ""function""
              }
        ];

        const contractAddress = [ROUTER_CONTRACT]
        async function GetContract1Bal() 
        {
             const provider = new ethers.JsonRpcProvider('https://bsc-dataseed.binance.org');
             const contract = new ethers.Contract(contractAddress, contractABI, provider);
             const value = await contract.GetToken1ContractBalance();
             console.log(""Contract value:"", value.toString());
             App.Contract1BalanceCallback(value.toString());
             return value.toString();
        }

        ";
        sJS = sJS.Replace("[ROUTER_CONTRACT]", "'" + sRouterContract + "'");
        return sJS;
      }





        public static string Exchange_PlaceBuyTrade(string sRouterContract, double nQty, double nBidAmt)
        {
            string sJS = @"

            
        const abi = [
          ""function GetToken1ContractBalance() view returns (uint256)"",
          ""function placeBuyOrder(uint256 bidAmount, uint256 Qty) public"",
          ""function approve(address spender, uint256 value) public returns (bool)""
        ];


        const contractAddress = [ROUTER_CONTRACT]


       async function ApproveShiba(qtyShiba)
       {
            const provider = new ethers.BrowserProvider(window.ethereum); 
            const signer = await provider.getSigner(); 
            var ShibaContract = '0x2859e4544C4bB03966803b044A93563Bd2D0DD4D';
            const contractShiba = new ethers.Contract(ShibaContract, abi, signer);
            const tx1 = await contractShiba.approve(contractAddress, qtyShiba);
            const receipt = await tx1.wait();
            console.log(tx1.hash);
            return tx1.hash;
        }


        async function GetContract1TokenBalance()
        {
            const contract = new ethers.Contract(contractAddress, abi, signer);
            const balance = await contract.GetToken1ContractBalance();
            return balance;
        }

        async function PlaceBuyTrade() 
        {
            try
            {
                const provider = new ethers.BrowserProvider(window.ethereum); 
                const signer = await provider.getSigner(); 
                const qty =    ethers.parseUnits(""[QTY]"", 4);
                const bidamt = ethers.parseUnits(""[BIDAMOUNT]"", 4); 
                const dQty = parseFloat(""[QTY]"");
                const dBid = parseFloat(""[BIDAMOUNT]"");
                const totalShiba = ethers.parseUnits(  ((dQty * dBid) + 1).toString(), 18);
                console.log(totalShiba);
                await ApproveShiba(totalShiba);
                const contract = new ethers.Contract(contractAddress, abi, signer);
                const tx = await contract.placeBuyOrder(bidamt, qty);
                // Wait for the transaction to be mined
                const receipt = await tx.wait();
                console.log(""Transaction confirmed in block:"", receipt.blockNumber);
                console.log(receipt);
                return tx.hash;
            }
            catch(ex)
            {
                alert(ex);
                return '0';
            }
        }

        ";
            sJS = sJS.Replace("[ROUTER_CONTRACT]", "'" + sRouterContract + "'");
            sJS = sJS.Replace("[QTY]", nQty.ToString());
            sJS = sJS.Replace("[BIDAMOUNT]", nBidAmt.ToString());
            return sJS;
        }

















        public static string Exchange_PlaceSellTrade(string sRouterContract, double nQty, double nBidAmt)
        {
            string sJS = @"

            
        const abi = [
          ""function GetToken1ContractBalance() view returns (uint256)"",
          ""function placeSellOrder(uint256 bidAmount, uint256 Qty) public"",
          ""function approve(address spender, uint256 value) public returns (bool)""
        ];

        const contractAddress = [ROUTER_CONTRACT]

       async function ApproveBBP(qtyBBP)
       {
            const provider = new ethers.BrowserProvider(window.ethereum); 
            const signer = await provider.getSigner(); 
            var bbpContract = '0x4D5aAADBAaFB7B06257Eef14932a5a2C870f1c0B';   // BBP token V2 (2026-11-20)
            const contractBBP = new ethers.Contract(bbpContract, abi, signer);
            const tx1 = await contractBBP.approve(contractAddress, qtyBBP);
            console.log('approval',tx1.hash);
            const receipt = await tx1.wait();
            console.log(tx1.hash);
            return tx1.hash;
        }


        async function PlaceSellTrade() 
        {
            try
            {
                const qty =  ethers.parseUnits(""[QTY]"", 4);
                const bidamt = ethers.parseUnits(""[BIDAMOUNT]"", 4); 
                const dQty = parseFloat(""[QTY]"");
                const dBid = parseFloat(""[BIDAMOUNT]"");
                const approveAmt = ethers.parseUnits((dQty+1).toString(), 18);
                console.log(qty,bidamt, approveAmt);
                await ApproveBBP(approveAmt);
                const provider = new ethers.BrowserProvider(window.ethereum); 
                const signer = await provider.getSigner(); 
                const contract = new ethers.Contract(contractAddress, abi, signer);
                const tx = await contract.placeSellOrder(bidamt, qty);
                console.log(`Transaction submitted: ${tx.hash}`);
                // Wait for the transaction to be mined
                const receipt = await tx.wait();
                console.log(""Transaction confirmed in block:"", receipt.blockNumber);
                console.log(receipt);
                return tx.hash;
            }
            catch(ex)
            {
                alert(ex);
                return '0';
            }

        }

        ";
            sJS = sJS.Replace("[ROUTER_CONTRACT]", "'" + sRouterContract + "'");
            sJS = sJS.Replace("[QTY]", nQty.ToString());
            sJS = sJS.Replace("[BIDAMOUNT]", nBidAmt.ToString());
            return sJS;
        }






        // ---- Non-custodial (2026-11-21): these run entirely in the user's MetaMask; the API never sees a key. ----

        // Cancel the user's own buy or sell order on the router. ptr = the order's index in the router list.
        // (Replaces the API CancelTrade path, which signed with the server-derived key - a different address from the
        // MetaMask address that placed the order, so the contract refused it.)
        public static string Exchange_CancelTrade(string sRouterContract, int nPtr, bool fBuy)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const abi = [
                        'function ExecuteCancelBuyTrade(uint256 ptr)',
                        'function ExecuteCancelSellTrade(uint256 ptr)'
                    ];
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const router = new ethers.Contract('[ROUTER_CONTRACT]', abi, signer);
                    const ptr = BigInt([PTR]);
                    const tx = [ISBUY] ? await router.ExecuteCancelBuyTrade(ptr) : await router.ExecuteCancelSellTrade(ptr);
                    const receipt = await tx.wait();
                    if (receipt.status !== 1) { alert('Cancel failed on-chain. TX: ' + tx.hash); return; }
                    alert('Order cancelled. TX: ' + tx.hash + '. Click Refresh to update the order book.');
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Cancel failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            sJS = sJS.Replace("[ROUTER_CONTRACT]", sRouterContract);
            sJS = sJS.Replace("[PTR]", nPtr.ToString(System.Globalization.CultureInfo.InvariantCulture));
            sJS = sJS.Replace("[ISBUY]", fBuy ? "true" : "false");
            return sJS;
        }

        // Mint BBP with SHIBA from the user's own MetaMask wallet: approve SHIBA (only if needed), DepositShiba, MineCoins.
        // The SHIBA is credited to the MetaMask address, so in 2030 the user can withdraw it themselves
        // (RequestFullyVestedRewards) without depending on the server. MineCoins allows at most 1,000,000 BBP per call,
        // so larger amounts are minted in chunks.
        public static string Mint_WithMetaMask(string sBBPContract, string sShibaContract, double nQty)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const shiba = new ethers.Contract('[SHIBA]', [
                        'function approve(address spender, uint256 value) returns (bool)',
                        'function allowance(address owner, address spender) view returns (uint256)',
                        'function balanceOf(address owner) view returns (uint256)'
                    ], signer);
                    const bbp = new ethers.Contract('[BBP]', [
                        'function DepositShiba(uint256 amount)',
                        'function MineCoins(uint256 mint_amount)'
                    ], signer);
                    const amount = ethers.parseUnits('[QTY]', 18);
                    if (amount <= 0n) { alert('Amount must be greater than zero.'); return; }
                    const have = await shiba.balanceOf(me);
                    if (have < amount) { alert('Not enough SHIBA in your MetaMask wallet (' + me + ').'); return; }

                    // 1. Allow the BBP contract to pull this SHIBA (skipped if an allowance is already in place).
                    const allowed = await shiba.allowance(me, '[BBP]');
                    if (allowed < amount)
                    {
                        const t1 = await shiba.approve('[BBP]', amount);
                        if ((await t1.wait()).status !== 1) { alert('SHIBA approve failed. TX: ' + t1.hash); return; }
                    }
                    // 2. Lock the SHIBA (credited to this MetaMask address).
                    const t2 = await bbp.DepositShiba(amount);
                    if ((await t2.wait()).status !== 1) { alert('SHIBA deposit failed. TX: ' + t2.hash); return; }
                    // 3. Mint BBP 1:1, at most 1,000,000 BBP per call.
                    const maxPerCall = ethers.parseUnits('1000000', 18);
                    let remaining = amount;
                    let lastHash = '';
                    while (remaining > 0n)
                    {
                        const chunk = remaining > maxPerCall ? maxPerCall : remaining;
                        const t3 = await bbp.MineCoins(chunk);
                        if ((await t3.wait()).status !== 1) { alert('Mint failed. TX: ' + t3.hash + ' (your SHIBA is deposited; you can mint again).'); return; }
                        lastHash = t3.hash;
                        remaining -= chunk;
                    }
                    alert('Minted [QTY] BBP to ' + me + '. TX: ' + lastHash + '. Click Refresh to update your balances.');
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Mint failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            sJS = sJS.Replace("[BBP]", sBBPContract);
            sJS = sJS.Replace("[SHIBA]", sShibaContract);
            sJS = sJS.Replace("[QTY]", nQty.ToString("0.##################", System.Globalization.CultureInfo.InvariantCulture));
            return sJS;
        }

        // Pay the user's own staking reward (2026-11-21). The staker contract always pays the address passed in, so the
        // MetaMask address pays its own (small) gas and receives the reward; no server key is involved.
        public static string Staker_PayStake(string sStakerContract)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const staker = new ethers.Contract('[STAKER]', [
                        'function PayStake(address staker)',
                        'function GetNextStakeAmount(address staker) view returns (uint256)'
                    ], signer);
                    const owed = await staker.GetNextStakeAmount(me);
                    if (owed <= 0n) { alert('No stake reward is owed to ' + me + ' yet.'); return; }
                    const tx = await staker.PayStake(me);
                    const receipt = await tx.wait();
                    if (receipt.status !== 1) { alert('Stake payment failed on-chain. TX: ' + tx.hash); return; }
                    alert('Paid ' + ethers.formatUnits(owed, 18) + ' BBP to ' + me + '. TX: ' + tx.hash + '. Click Refresh to update.');
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Stake payment failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            return sJS.Replace("[STAKER]", sStakerContract);
        }

        // Non-custodial bridge BEP-20 -> native (2026-11-21): MetaMask sends BBP to the foundation's BEP-20 address, then
        // signs "BBPBRIDGE|<deposit txid>|<native address>" so the API can prove this wallet made the deposit; the page then
        // calls App.BridgeClaimBEP20(txid, nativeAddress, signature), which asks the API to verify and pay native BBP.
        public static string Bridge_BEP20ToNative(string sBBPContract, string sFoundationBEP20, string sNativeAddress, double nQty)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const bbp = new ethers.Contract('[BBP]', [
                        'function transfer(address to, uint256 value) returns (bool)',
                        'function balanceOf(address owner) view returns (uint256)'
                    ], signer);
                    const amount = ethers.parseUnits('[QTY]', 18);
                    if (amount <= 0n) { alert('Amount must be greater than zero.'); return; }
                    if ((await bbp.balanceOf(me)) < amount) { alert('Not enough BEP-20 BBP in your MetaMask wallet (' + me + ').'); return; }

                    // 1. Deposit: send the BBP to the bridge (the foundation's BEP-20 address).
                    const tx = await bbp.transfer('[FOUNDATION]', amount);
                    const receipt = await tx.wait();
                    if (receipt.status !== 1) { alert('The deposit failed on-chain. TX: ' + tx.hash); return; }

                    // 2. Sign the claim, binding this deposit to the native address (proves you sent it).
                    const txid = tx.hash.toLowerCase();
                    const sig = await signer.signMessage('BBPBRIDGE|' + txid + '|' + '[NATIVE]');

                    // 3. Ask the server to verify on-chain and pay native BBP (it shows the result).
                    App.BridgeClaimBEP20(txid, '[NATIVE]', sig);
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Bridge failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sJS = sJS.Replace("[BBP]", sBBPContract).Replace("[FOUNDATION]", sFoundationBEP20);
            sJS = sJS.Replace("[NATIVE]", SafeAddress(sNativeAddress));
            sJS = sJS.Replace("[QTY]", nQty.ToString("0.########", inv));
            return sJS;
        }

        // Send a BEP-20 asset from the user's own MetaMask (2026-11-22). Replaces the server-signed api/exchange/SendBEP20Asset.
        // sSymbol: "BBP" or "SHIBA" (token transfer) or "BSC" (native BNB). sTokenContract is ignored for BSC.
        public static string Wallet_SendBEP20(string sSymbol, string sTokenContract, string sToAddress, double nQty)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const to = '[TO]';
                    if (!ethers.isAddress(to)) { alert('That is not a valid BSC address.'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const amount = ethers.parseUnits('[QTY]', 18);
                    if (amount <= 0n) { alert('Amount must be greater than zero.'); return; }
                    let tx;
                    if ('[SYMBOL]' === 'BSC')
                    {
                        if ((await provider.getBalance(me)) < amount) { alert('Not enough BNB in your MetaMask wallet (' + me + ').'); return; }
                        tx = await signer.sendTransaction({ to: to, value: amount });
                    }
                    else
                    {
                        const token = new ethers.Contract('[TOKEN]', [
                            'function transfer(address to, uint256 value) returns (bool)',
                            'function balanceOf(address owner) view returns (uint256)'
                        ], signer);
                        if ((await token.balanceOf(me)) < amount) { alert('Not enough [SYMBOL] in your MetaMask wallet (' + me + ').'); return; }
                        tx = await token.transfer(to, amount);
                    }
                    const receipt = await tx.wait();
                    if (receipt.status !== 1) { alert('The send failed on-chain. TX: ' + tx.hash); return; }
                    alert('Sent [QTY] [SYMBOL] to ' + to + '. TX: ' + tx.hash + '. Click Refresh to update your balance.');
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Send failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            string sSym = (sSymbol == "BBP" || sSymbol == "SHIBA") ? sSymbol : "BSC";
            sJS = sJS.Replace("[SYMBOL]", sSym);
            sJS = sJS.Replace("[TOKEN]", SafeAddress(sTokenContract));
            sJS = sJS.Replace("[TO]", SafeAddress(sToAddress));
            sJS = sJS.Replace("[QTY]", nQty.ToString("0.##################", System.Globalization.CultureInfo.InvariantCulture));
            return sJS;
        }

        // Native BBP addresses go straight into the script: base58 characters only.
        private static string SafeAddress(string s)
        {
            if (String.IsNullOrEmpty(s) || s.Length > 64) return String.Empty;
            foreach (char ch in s) if (!char.IsLetterOrDigit(ch)) return String.Empty;
            return s;
        }

        // Token ids go straight into the script: digits only (anything else becomes 0, which no NFT uses).
        private static string SafeTokenId(string sTokenID)
        {
            if (String.IsNullOrEmpty(sTokenID) || sTokenID.Length > 30) return "0";
            foreach (char ch in sTokenID) if (ch < '0' || ch > '9') return "0";
            return sTokenID;
        }

        // ---- Non-custodial NFTs (2026-11-21) ----
        // After each successful change the script calls App.NFTChainUpdated(tokenId), which asks the API to copy
        // the NFT's on-chain state (owner, price, flags) into the NFT table and refreshes the open NFT list.

        // Buy an NFT at its on-chain Buy It Now price, from the user's own MetaMask: approve BBP, MakeDeposit (only the
        // part not already deposited), then BuyItNow(owner, me, tokenId). NFT v2 only lets the buyer spend their own deposit.
        public static string NFT_BuyItNow(string sNFTContract, string sBBPContract, string sTokenID)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const tokenId = BigInt([TOKEN]);
                    const nft = new ethers.Contract('[NFT]', [
                        'function ownerOf(uint256 tokenId) view returns (address)',
                        'function getBuyItNowAmount(uint256 tokenId) view returns (uint256)',
                        'function getIsMarketable(uint256 tokenId) view returns (bool)',
                        'function getIsDeleted(uint256 tokenId) view returns (bool)',
                        'function getUserBalance(address userAddress) view returns (uint256)',
                        'function MakeDeposit(address _from, uint256 AmountIn) returns (uint256)',
                        'function BuyItNow(address from, address to, uint256 tokenId)'
                    ], signer);
                    const bbp = new ethers.Contract('[BBP]', [
                        'function approve(address spender, uint256 value) returns (bool)',
                        'function allowance(address owner, address spender) view returns (uint256)',
                        'function balanceOf(address owner) view returns (uint256)'
                    ], signer);

                    const seller = await nft.ownerOf(tokenId);
                    if (seller.toLowerCase() === me.toLowerCase()) { alert('You already own this NFT.'); return; }
                    if (!(await nft.getIsMarketable(tokenId)) || (await nft.getIsDeleted(tokenId))) { alert('This NFT is not for sale.'); return; }
                    const price = await nft.getBuyItNowAmount(tokenId);
                    if (price <= 0n) { alert('This NFT has no Buy It Now price.'); return; }

                    // Deposit only what's missing from the buyer's existing NFT-contract balance.
                    const deposited = await nft.getUserBalance(me);
                    const need = price > deposited ? price - deposited : 0n;
                    if (need > 0n)
                    {
                        if ((await bbp.balanceOf(me)) < need) { alert('Not enough BBP in your MetaMask wallet. Price: ' + ethers.formatUnits(price, 18) + ' BBP.'); return; }
                        if ((await bbp.allowance(me, '[NFT]')) < need)
                        {
                            const t1 = await bbp.approve('[NFT]', need);
                            if ((await t1.wait()).status !== 1) { alert('BBP approve failed. TX: ' + t1.hash); return; }
                        }
                        const t2 = await nft.MakeDeposit(me, need);
                        if ((await t2.wait()).status !== 1) { alert('BBP deposit failed. TX: ' + t2.hash); return; }
                    }
                    const t3 = await nft.BuyItNow(seller, me, tokenId);
                    if ((await t3.wait()).status !== 1) { alert('Purchase failed. TX: ' + t3.hash); return; }
                    App.NFTChainUpdated('[TOKEN]');
                    alert('Congratulations, you bought this NFT for ' + ethers.formatUnits(price, 18) + ' BBP. TX: ' + t3.hash);
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Purchase failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            sJS = sJS.Replace("[NFT]", sNFTContract).Replace("[BBP]", sBBPContract);
            sJS = sJS.Replace("[TOKEN]", SafeTokenId(sTokenID));
            return sJS;
        }

        // The owner changes their NFT's Buy It Now price / marketable / deleted flags from MetaMask. Only the values that
        // actually differ from the chain are sent (one MetaMask confirmation each). NFT v2 lets the current owner do this.
        public static string NFT_Edit(string sNFTContract, string sTokenID, double nBuyItNow, bool fMarketable, bool fDeleted)
        {
            string sJS = @"
            (async function() {
                try
                {
                    if (typeof window.ethereum === 'undefined') { alert('Please install MetaMask!'); return; }
                    const provider = new ethers.BrowserProvider(window.ethereum);
                    const signer = await provider.getSigner();
                    const me = await signer.getAddress();
                    const tokenId = BigInt([TOKEN]);
                    const nft = new ethers.Contract('[NFT]', [
                        'function ownerOf(uint256 tokenId) view returns (address)',
                        'function getBuyItNowAmount(uint256 tokenId) view returns (uint256)',
                        'function getIsMarketable(uint256 tokenId) view returns (bool)',
                        'function getIsDeleted(uint256 tokenId) view returns (bool)',
                        'function setBuyItNowAmount(uint256 tokenId, uint256 buyItNowAmount) returns (uint256)',
                        'function setIsMarketable(uint256 tokenId, bool isMarketable) returns (bool)',
                        'function setIsDeleted(uint256 tokenId, bool isDeleted) returns (bool)'
                    ], signer);
                    const owner = await nft.ownerOf(tokenId);
                    if (owner.toLowerCase() !== me.toLowerCase()) { alert('Only the owner of this NFT can edit it (owner: ' + owner + ').'); return; }

                    const wantPrice = ethers.parseUnits('[PRICE]', 18);
                    const wantMarketable = [MARKETABLE];
                    const wantDeleted = [DELETED];
                    let changes = 0;
                    if ((await nft.getBuyItNowAmount(tokenId)) !== wantPrice)
                    {
                        const t = await nft.setBuyItNowAmount(tokenId, wantPrice);
                        if ((await t.wait()).status !== 1) { alert('Setting the price failed. TX: ' + t.hash); return; }
                        changes++;
                    }
                    if ((await nft.getIsMarketable(tokenId)) !== wantMarketable)
                    {
                        const t = await nft.setIsMarketable(tokenId, wantMarketable);
                        if ((await t.wait()).status !== 1) { alert('Setting marketable failed. TX: ' + t.hash); return; }
                        changes++;
                    }
                    if ((await nft.getIsDeleted(tokenId)) !== wantDeleted)
                    {
                        const t = await nft.setIsDeleted(tokenId, wantDeleted);
                        if ((await t.wait()).status !== 1) { alert('Setting deleted failed. TX: ' + t.hash); return; }
                        changes++;
                    }
                    if (changes === 0) { alert('Nothing to change.'); return; }
                    App.NFTChainUpdated('[TOKEN]');
                    alert('Saved ' + changes + ' change(s) to your NFT.');
                }
                catch (ex)
                {
                    console.log(ex);
                    alert('Edit failed: ' + (ex.shortMessage || ex.message || ex));
                }
            })();
            ";
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sJS = sJS.Replace("[NFT]", sNFTContract).Replace("[TOKEN]", SafeTokenId(sTokenID));
            sJS = sJS.Replace("[PRICE]", nBuyItNow.ToString("0.##################", inv));
            sJS = sJS.Replace("[MARKETABLE]", fMarketable ? "true" : "false").Replace("[DELETED]", fDeleted ? "true" : "false");
            return sJS;
        }

        // Exchange_CancelBuyTrade removed 2026-11-22: it scaled the order index by 10^18 (parseUnits) and referenced tx
        // outside its scope. Exchange_CancelTrade above replaces it.







    }
}
