// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import "@openzeppelin/contracts@5.4.0/token/ERC20/IERC20.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts@5.4.0/utils/ReentrancyGuard.sol";
import "@openzeppelin/contracts@5.4.0/utils/Strings.sol";

/**
 * @title BBP ROUTER V2 - BBP / SHIBA order book
 * @dev Replaces V1 (BBPROUTER at 0x64c8F28B2f4a5cfA2c141B406F10CF7fCa816d5b), which hardcoded the V1 BBP token.
 *      Same model and units: buy orders escrow SHIBA (Qty * bid * TOKEN2_SCALE), sell orders escrow BBP
 *      (Qty * TOKEN1_SCALE * UI_SCALE); anyone can match a buy against a sell at or below the buyer's bid.
 *
 * Changes from V1 (2026-11-20 review):
 *  1. Token addresses are constructor arguments (BBP, SHIBA).
 *  2. CleanOrderBook works (V1 looped `for (uint i = len-1; i >= 0; i--)`, which always reverted).
 *  3. Escrow deposits use safeTransferFrom.
 *  4. Filled/canceled orders are always removed (V1 left a zero-quantity order when it was the last one).
 *  5. Sell cancels emit isBuyOrder = false (V1 said true); ownership can be transferred.
 */
contract BBPROUTERV2 is ReentrancyGuard {
    using SafeERC20 for IERC20;
    using Strings for uint256;
    using Strings for address;

    address public owner;

    uint256 constant TOKEN1_SCALE = 10000000000;   // 10 bbp
    uint256 constant TOKEN2_SCALE = 10000000000;   // 10 shiba
    uint256 constant UI_SCALE = 10000;

    IERC20 public immutable token1;   // BBP
    IERC20 public immutable token2;   // SHIBA INU
    mapping(address => uint256) public balancesToken1;
    mapping(address => uint256) public balancesToken2;

    struct Trade {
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
    event OwnershipTransferred(address indexed previousOwner, address indexed newOwner);

    constructor(address bbpToken, address shibaToken) {
        require(bbpToken != address(0) && shibaToken != address(0), "Token addresses required");
        owner = msg.sender;
        token1 = IERC20(bbpToken);
        token2 = IERC20(shibaToken);
    }

    function transferOwnership(address newOwner) external {
        require(msg.sender == owner, "Owner only function.");
        require(newOwner != address(0), "New owner required");
        emit OwnershipTransferred(owner, newOwner);
        owner = newOwner;
    }

    // Allows the exchange to cancel and refund every order, in case we need to upgrade.
    function isOwner(address _user) public view returns (bool) {
        return _user == owner;
    }

    function GetToken1ContractBalance() public view returns (uint256) {
        return token1.balanceOf(address(this));
    }

    function GetToken2ContractBalance() public view returns (uint256) {
        return token2.balanceOf(address(this));
    }

    function _removeBuy(uint256 ptr) private {
        tradesBuy[ptr] = tradesBuy[tradesBuy.length - 1];
        tradesBuy.pop();
    }

    function _removeSell(uint256 ptr) private {
        tradesSell[ptr] = tradesSell[tradesSell.length - 1];
        tradesSell.pop();
    }

    function CleanOrderBook() external nonReentrant {
        require(msg.sender == owner, "Owner only function.");
        uint256 i = tradesBuy.length;
        while (i > 0) {
            i--;
            if (tradesBuy[i].Qty == 0) _removeBuy(i);
        }
        i = tradesSell.length;
        while (i > 0) {
            i--;
            if (tradesSell[i].Qty == 0) _removeSell(i);
        }
    }

    // User is BUYING BBP (Tok1) WITH SHIBA (Tok2), escrowing the SHIBA now.
    function placeBuyOrder(uint256 bidAmount, uint256 Qty) external nonReentrant {
        require(bidAmount > 0, "Bid must be > 0");
        require(Qty > 0, "Qty must be > 0");
        uint256 EscrowQty256 = Qty * bidAmount * TOKEN2_SCALE;
        token2.safeTransferFrom(msg.sender, address(this), EscrowQty256);
        tradesBuy.push(Trade(msg.sender, bidAmount, Qty, block.timestamp));
        balancesToken2[msg.sender] += EscrowQty256;
        emit Deposited(msg.sender, EscrowQty256);
    }

    // User is SELLING BBP (Tok1) for SHIBA (Tok2), escrowing the BBP now.
    function placeSellOrder(uint256 bidAmount, uint256 Qty) external nonReentrant {
        require(bidAmount > 0, "Bid must be > 0");
        require(Qty > 0, "Qty must be > 0");
        uint256 Qty256 = Qty * TOKEN1_SCALE * UI_SCALE;
        token1.safeTransferFrom(msg.sender, address(this), Qty256);
        tradesSell.push(Trade(msg.sender, bidAmount, Qty, block.timestamp));
        balancesToken1[msg.sender] += Qty256;
        emit Deposited(msg.sender, Qty256);
    }

    // Same output format as V1: "BUY,<address>,<Qty>,<bid>,<time>".
    function ListBuys(uint256 offset) external view returns (string[] memory) {
        string[] memory rows = new string[](tradesBuy.length);
        for (uint256 i = offset; i < tradesBuy.length; i++) {
            Trade memory t = tradesBuy[i];
            rows[i] = string.concat("BUY", ",", t.userid.toHexString(), ",", t.Qty.toString(), ",", t.bidAmount.toString(), ",", t.time.toString());
        }
        return rows;
    }

    function ListSells(uint256 offset) external view returns (string[] memory) {
        string[] memory rows = new string[](tradesSell.length);
        for (uint256 i = offset; i < tradesSell.length; i++) {
            Trade memory t = tradesSell[i];
            rows[i] = string.concat("SELL", ",", t.userid.toHexString(), ",", t.Qty.toString(), ",", t.bidAmount.toString(), ",", t.time.toString());
        }
        return rows;
    }

    // The order's owner can cancel any time; anyone (or the exchange) can cancel orders older than 30 days.
    // The refund always goes to the order's owner.
    function ExecuteCancelBuyTrade(uint256 ptr) external nonReentrant {
        require(ptr < tradesBuy.length, "Buy index higher than collection");
        Trade memory t = tradesBuy[ptr];
        uint256 age = (block.timestamp - t.time) / 86400;
        require(t.userid == msg.sender || age > 30 || msg.sender == owner,
            "User who owns tx can cancel it || age of tx needs to be > 30 days. || exchange is canceling");
        uint256 EscrowQty = t.Qty * t.bidAmount * TOKEN2_SCALE;
        require(balancesToken2[t.userid] >= EscrowQty, "Buy Escrow not present");
        balancesToken2[t.userid] -= EscrowQty;
        _removeBuy(ptr);
        emit OrderCanceled(t.userid, ptr, true);
        if (EscrowQty > 0) token2.safeTransfer(t.userid, EscrowQty);
    }

    function ExecuteCancelSellTrade(uint256 ptr) external nonReentrant {
        require(ptr < tradesSell.length, "Sell index higher than collection");
        Trade memory t = tradesSell[ptr];
        uint256 age = (block.timestamp - t.time) / 86400;
        require(t.userid == msg.sender || age > 30 || msg.sender == owner,
            "User who owns tx can cancel it || age of tx needs to be > 30 days. || exchange is canceling");
        uint256 Token1Qty = t.Qty * TOKEN1_SCALE * UI_SCALE;
        require(balancesToken1[t.userid] >= Token1Qty, "Sell Escrow not present");
        balancesToken1[t.userid] -= Token1Qty;
        _removeSell(ptr);
        emit OrderCanceled(t.userid, ptr, false);
        if (Token1Qty > 0) token1.safeTransfer(t.userid, Token1Qty);
    }

    // Match a buy against a sell. The buyer pays their own bid (which must be >= the seller's ask), as in V1.
    function ExecuteBuyTrade(uint256 ptrBuy, uint256 ptrSell) external nonReentrant {
        require(ptrBuy < tradesBuy.length, "Buy index higher than collection");
        require(ptrSell < tradesSell.length, "Sell index higher than collection");
        Trade memory tBuy = tradesBuy[ptrBuy];
        Trade memory tSell = tradesSell[ptrSell];
        require(tBuy.Qty > 0, "Buy qty must be > 0");
        require(tSell.Qty > 0, "Sell qty must be > 0");
        require(tBuy.bidAmount >= tSell.bidAmount, "Execution pair has too low of an offer");

        uint256 AgreedQuantity = tSell.Qty < tBuy.Qty ? tSell.Qty : tBuy.Qty;
        uint256 Token2SellQty = AgreedQuantity * tBuy.bidAmount * TOKEN2_SCALE;
        uint256 Token1BuyQty = AgreedQuantity * TOKEN1_SCALE * UI_SCALE;

        require(balancesToken1[tSell.userid] >= Token1BuyQty, "Sellers balance too low for coin 1");
        require(balancesToken2[tBuy.userid] >= Token2SellQty, "Buyers balance too low for coin 2");

        balancesToken1[tSell.userid] -= Token1BuyQty;   // BBP leaves the seller's escrow
        balancesToken2[tBuy.userid] -= Token2SellQty;   // SHIBA leaves the buyer's escrow

        // Update the orders and remove any that are now fully filled (buys and sells are separate lists).
        tradesBuy[ptrBuy].Qty -= AgreedQuantity;
        tradesSell[ptrSell].Qty -= AgreedQuantity;
        if (tradesSell[ptrSell].Qty == 0) _removeSell(ptrSell);
        if (tradesBuy[ptrBuy].Qty == 0) _removeBuy(ptrBuy);

        emit TradeExecuted(tBuy.userid, tSell.userid, Token1BuyQty, Token2SellQty);
        token1.safeTransfer(tBuy.userid, Token1BuyQty);
        token2.safeTransfer(tSell.userid, Token2SellQty);
    }
}
