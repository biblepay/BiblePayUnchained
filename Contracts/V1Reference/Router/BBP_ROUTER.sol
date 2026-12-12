// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "@openzeppelin/contracts/token/ERC20/IERC20.sol";
import "https://raw.githubusercontent.com/OpenZeppelin/openzeppelin-contracts/refs/heads/master/contracts/utils/ReentrancyGuard.sol";
import "@openzeppelin/contracts/utils/Strings.sol";
import "@openzeppelin/contracts/token/ERC20/utils/SafeERC20.sol";

using SafeERC20 for IERC20;


contract BBPROUTER is ReentrancyGuard {

    using Strings for uint256; // Attach the library to uint256
    using Strings for address; // OpenZeppelin 4.9+ supports address.toHexString()
    address public owner;

    // BBP / SHIBA TRADING ROOM
    uint256 TOKEN1_SCALE = 10000000000;   //10 bbp
    uint256 TOKEN2_SCALE = 10000000000;   //10 shiba

    uint256 UI_SCALE = 10000;

    IERC20 token1 = IERC20(0xF103aEEc556412087747f0B3079088aDCB28137c); // BBP
    IERC20 token2 = IERC20(0x2859e4544C4bB03966803b044A93563Bd2D0DD4D); // SHIBA INU
    mapping(address => uint256) public balancesToken1;
    mapping(address => uint256) public balancesToken2;

    struct Trade
    {
        address userid;
        uint256 bidAmount;
        uint256 Qty;
        uint256 time;
    }

    Trade[] public tradesBuy;
    Trade[] public tradesSell;
  
    
    event Deposited(address indexed user, uint256 amount);
    event Withdrawn(address indexed user, uint256 amount);
    event TradeExecuted(address indexed buyer, address indexed seller, uint256 amountToken1, uint256 amountToken2);
    event OrderCanceled(address indexed user, uint256 orderId, bool isBuyOrder);

    constructor() 
    {
        owner = msg.sender;
    }
    
    function isOwner(address _user) public view returns (bool) 
    {
        // Allows the exchange to cancel and refund every order, in case we need to upgrade.
        return _user == owner;
    }

    function GetToken1ContractBalance() public view returns (uint256)
    {
        return token1.balanceOf(address(this));
    }

    function GetToken2ContractBalance() public view returns (uint256)
    {
        return token2.balanceOf(address(this));
    }

    function CleanOrderBook() external nonReentrant 
    {
          require(msg.sender == owner, "Owner only function.");

          for (uint i = tradesBuy.length-1; i >= 0; i--)
          {
                if (tradesBuy[i].Qty == 0)
                {
                    tradesBuy[i] = tradesBuy[tradesBuy.length - 1];
                    tradesBuy.pop();
                }
          }
          for (uint i = tradesSell.length-1; i >= 0; i--)
          {
                if (tradesSell[i].Qty == 0)
                {
                    tradesSell[i] = tradesSell[tradesSell.length - 1];
                    tradesSell.pop();
                }
          }
    }

    function placeBuyOrder(uint256 bidAmount, uint256 Qty) external nonReentrant   
    {
        // Qty is derived from increase in token2 deposit.
        // User is BUYING BBP (Tok1) WITH Shiba (Tok2) - and sending Tok2 now as collateral.
         uint256 EscrowQty256 = Qty * bidAmount * TOKEN2_SCALE;
         require(bidAmount > 0, "Bid must be > 0");
         require(Qty > 0, "Qty must be > 0");
         require(EscrowQty256 > 0, "Buy Order Qty must be > 0");
         require(token2.transferFrom(msg.sender, address(this), EscrowQty256), "Transfer Token2 collateral not found");
         tradesBuy.push(Trade(msg.sender, bidAmount, Qty, block.timestamp));
         balancesToken2[msg.sender] += (EscrowQty256);
         emit Deposited(msg.sender, EscrowQty256);
    }

    function placeSellOrder(uint256 bidAmount, uint256 Qty) external nonReentrant   
    {
         uint256 Qty256 = Qty * TOKEN1_SCALE * UI_SCALE;
         // Qty is derived from increase in token1 deposit.
         // User is SELLING SHIBA (Tok2) and Buying BBP (Tok1) - and sending Tok1 as collateral.
         require(Qty256 > 0, "Sell Order Qty must be > 0");
         require(bidAmount > 0, "Bid must be > 0");
         require(Qty > 0, "Qty must be > 0");
         require(token1.transferFrom(msg.sender, address(this), Qty256), "Transfer Token1 collateral not found");
         tradesSell.push(Trade(msg.sender, bidAmount, Qty, block.timestamp));
         balancesToken1[msg.sender] += Qty256;
         emit Deposited(msg.sender, Qty256);
    }
    

    function ListBuys(uint256 offset) external view returns (string[] memory)
    {
        string[] memory rows = new string[](tradesBuy.length);
        for (uint256 i = offset; i < tradesBuy.length; i++)
        {
            Trade memory tBuy = tradesBuy[i];
            string memory sUID = tBuy.userid.toHexString();
            string memory sQty = tBuy.Qty.toString();
            string memory sBid = tBuy.bidAmount.toString();
            string memory sTime = tBuy.time.toString();
            string memory dlm = ",";
            string memory result = string.concat('BUY',dlm,sUID,dlm,sQty,dlm,sBid,dlm,sTime);
            rows[i] = result;
        }
        return rows;
    }

    function ListSells(uint256 offset) external view returns (string[] memory)
    {
        string[] memory rows = new string[](tradesSell.length);
        for (uint256 i = offset; i < tradesSell.length; i++)
        {
            Trade memory t = tradesSell[i];
            string memory sUID = t.userid.toHexString();
            string memory sQty = t.Qty.toString();
            string memory sBid = t.bidAmount.toString();
            string memory sTime = t.time.toString();
            string memory dlm = ",";
            string memory result = string.concat('SELL',dlm,sUID,dlm,sQty,dlm,sBid,dlm,sTime);
            rows[i] = result;
        }
        return rows;
    }

    function ExecuteCancelBuyTrade(uint256 ptr) external nonReentrant 
    {
        require(ptr < tradesBuy.length, "Buy index higher than collection");
        Trade memory t = tradesBuy[ptr];
        uint256 age = (block.timestamp - tradesBuy[ptr].time) / 86400;
        require(t.userid == msg.sender || age > 30 || msg.sender == owner, 
            "User who owns tx can cancel it || age of tx needs to be > 30 days. || exchange is canceling");

        uint256 EscrowQty = tradesBuy[ptr].Qty * tradesBuy[ptr].bidAmount * TOKEN2_SCALE;

        require(balancesToken2[t.userid] >= EscrowQty, "Buy Escrow not present");
        require(token2.balanceOf(address(this)) >= EscrowQty, "Contract buy escrow not present");
        balancesToken2[t.userid] -= EscrowQty;

        // SHIBA does not REQUIRE 1 extra decimal
        uint256 Token2SellQtyFinal = EscrowQty * 1;
        tradesBuy[ptr].Qty = 0;

        if (tradesBuy.length > 1)
        {
            tradesBuy[ptr] = tradesBuy[tradesBuy.length-1];
            tradesBuy.pop();
        }

        emit OrderCanceled(t.userid, ptr, true); 
        token2.safeTransfer(t.userid, Token2SellQtyFinal);
    }

    function ExecuteCancelSellTrade(uint256 ptr) external nonReentrant 
    {
        require(ptr < tradesSell.length, "Sell index higher than collection");
        Trade memory t = tradesSell[ptr];

        uint256 age = (block.timestamp - tradesSell[ptr].time) / 86400;
        require(t.userid == msg.sender || age > 30 || msg.sender == owner, 
            "User who owns tx can cancel it || age of tx needs to be > 30 days. || exchange is canceling");
        uint256 Token1Qty  = tradesSell[ptr].Qty * TOKEN1_SCALE * UI_SCALE;
        
        require(balancesToken1[t.userid] >= Token1Qty, "Sell Escrow not present");
        require(token1.balanceOf(address(this)) >= Token1Qty, "Sell Contract escrow not present");
        balancesToken1[t.userid] -= Token1Qty;
        //token1.transfer(t.userid, Token1Qty);

        tradesSell[ptr].Qty = 0;

        if (tradesSell.length > 1)
        {
            tradesSell[ptr] = tradesSell[tradesSell.length-1];
            tradesSell.pop();
        }

        emit OrderCanceled(t.userid, ptr, true); 
        token1.safeTransfer(t.userid, Token1Qty);

    }

    function ExecuteBuyTrade(uint256 ptrBuy, uint256 ptrSell) external nonReentrant 
    {
        require(ptrBuy < tradesBuy.length, "Buy index higher than collection");
        require(ptrSell < tradesSell.length, "Sell index higher than collection");
        // BUYING BBP WITH SHIBA.
        Trade memory tBuy = tradesBuy[ptrBuy];
        Trade memory tSell = tradesSell[ptrSell];

        uint256  tok1Bal = token1.balanceOf(address(this));
        uint256  tok2Bal = token2.balanceOf(address(this));
    
        require(tBuy.Qty > 0, "Buy qty must be > 0");
        require(tSell.Qty > 0, "Sell qty must be > 0");
        
        // if this will result in a fractional sale:
        uint256 AgreedQuantity = tradesSell[ptrSell].Qty;
        if (tradesSell[ptrSell].Qty > tradesBuy[ptrBuy].Qty)
        {
            AgreedQuantity = tradesBuy[ptrBuy].Qty;
        }

        // NOTE!  Right here we take the Buyers Bid Amount, which is sometimes higher than the sellers offer.
        // We do this so we can keep our books clean (no extra tokens in the contract floating around).
        uint256  Token2SellQty = AgreedQuantity * tBuy.bidAmount * TOKEN2_SCALE;
        uint256  Token1BuyQty  = AgreedQuantity * TOKEN1_SCALE * UI_SCALE;

        require(tok1Bal >= Token1BuyQty, "Contract Balance too low for coin 1");
        require(tok2Bal >= Token2SellQty, "Contract Balance too low for coin 2");

        require(balancesToken1[tSell.userid] >= Token1BuyQty, "Sellers balance too low for coin 1");
        require(balancesToken2[tBuy.userid] >= Token2SellQty, "Buyers balance too low for coin 2");
        
        // Enforce the buyer must be paying at or above the offer.
        require(tBuy.bidAmount >= tSell.bidAmount, "Execution pair has too low of an offer");

        tradesBuy[ptrBuy].Qty -= AgreedQuantity;
        tradesSell[ptrSell].Qty -= AgreedQuantity;

        // Remove the coins from the user balance (since they are now in the wallet and not in the contract).
        balancesToken1[tSell.userid] -= Token1BuyQty;  // BBP is sent.
        balancesToken2[tBuy.userid]  -= Token2SellQty;   // SHIBA is sent.
        

        // Remove empty structs.
        if (tradesSell[ptrSell].Qty == 0)
        {
            if (tradesSell.length > 1)
            {
                tradesSell[ptrSell] = tradesSell[tradesSell.length-1];
                tradesSell.pop();
            }
        }

        if (tradesBuy[ptrBuy].Qty == 0)
        {
            if (tradesBuy.length > 1)
            {
                tradesBuy[ptrBuy] = tradesBuy[tradesBuy.length-1];
                tradesBuy.pop();
            }
        }

        // SHIBA does not require 1 extra decimal
        uint256 Token2SellQtyFinal = Token2SellQty * 1;
        emit TradeExecuted(tBuy.userid, tSell.userid, Token1BuyQty, Token2SellQty);
        token1.safeTransfer(tBuy.userid,  Token1BuyQty);
        token2.safeTransfer(tSell.userid, Token2SellQtyFinal);
   }
}

