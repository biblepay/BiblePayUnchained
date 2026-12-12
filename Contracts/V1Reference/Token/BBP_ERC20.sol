// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "@openzeppelin/contracts/token/ERC20/ERC20.sol";
import "@openzeppelin/contracts/token/ERC20/extensions/ERC20Capped.sol";
import "@openzeppelin/contracts/access/Ownable.sol";

/**
 * @title BIBLEPAY ERC 20 TOKEN WITH 1B MAX SUPPLY
 * @dev ERC20 token with a hard cap on total supply and public minting based on SHIBA deposits.
 * @dev AUTHOR: rob@biblepay.org
 **/
contract BIBLEPAYERC220 is ERC20Capped, Ownable {
    
    string coin_name = "BIBLEPAY";
    string coin_symbol = "BIBLEPAY";
    uint256 max_supply = 1000000000;      // 1B
    uint256 daily_emission_cap = 1000000; // 1M
    uint256 deploy_time = 1775404755;     // APR 2026

    uint256 COIN = 10 ** decimals();
    IERC20 tokenShiba = IERC20(0x2859e4544C4bB03966803b044A93563Bd2D0DD4D);
    mapping(address => uint256) public balanceMinted;
    mapping(address => uint256) public balanceShiba;

    // Constructor sets the name, symbol, and max cap
    // Cap is defined as an absolute number (1B * 10**18)
    constructor() ERC20(coin_name, coin_symbol) 
      ERC20Capped(max_supply * COIN)
      Ownable(msg.sender) 
      {
        // Make it a fair release where our users can mint their own coins based on deposited SHIBA INU.
      }

    /**
     * Anyone can mint up to 1M per day, if they deposit that quantity of SHIBA INU first.
     * The shiba inu is LOCKED for 4 years and can be withdrawn only by the depositor when lock up ends.
     * Each mint requires MORE shiba to be locked.  Shiba/BBP mint ratio is 1:1.
     */
    function GetSoftCap() public view returns (uint256) 
    {
        uint256 live_days = (block.timestamp - deploy_time) / 86400;
        uint256 soft_cap = daily_emission_cap * live_days;
        return soft_cap * COIN;
    }

    function GetBlockTime() public view returns (uint256) {
        return block.timestamp;
    }

    function AckDeposit(uint256 AmountIn) public 
    {
        uint256 curbal = tokenShiba.balanceOf(address(this));
        uint256 dep_amt = curbal - balanceShiba[msg.sender];
        require(dep_amt >= AmountIn, "Deposit not found.");
        balanceShiba[msg.sender] += AmountIn;
    }

    function GetSavingsBalance() public view returns (uint256)
    {
        return balanceShiba[msg.sender];
    }
    
    function GetAmountMinted() public view returns (uint256)
    {
        return balanceMinted[msg.sender];
    }
    
    function GetMaxSupply() public view returns (uint256)
    {
        uint256 maxSupply = cap();
        return maxSupply;
    }

    function MineCoins(uint256 mint_amount) public 
    {
        uint256 maxSupply = cap();
        uint256 supply = totalSupply();
        require((supply + mint_amount) < maxSupply, "Unable to mint more tokens.  Supply exceeded.");
        require(mint_amount < daily_emission_cap*COIN, "Unable to mint more than this per day.");
        uint256 soft_cap = GetSoftCap();
        // They must have more SHIBA on deposit than amount being minted.
        require((supply + mint_amount) < soft_cap, "Total supply would exceed daily soft cap");
        require(balanceMinted[msg.sender] < balanceShiba[msg.sender], "Amount minted > shiba on deposit.");
        balanceMinted[msg.sender] += mint_amount;
        _mint(msg.sender, mint_amount);
    }

    function RequestFullyVestedRewards(uint256 amount) public 
    {
        uint256 allow_time = deploy_time + (86400 * 365 * 4);
        require(block.timestamp > allow_time, "Shiba not mature yet.");
        require(balanceShiba[msg.sender] >= amount, "Your balance is lower than the requested amount.");
        uint256 curbal = tokenShiba.balanceOf(address(this));
        require(curbal >= amount, "Contract balance too low.");
        balanceShiba[msg.sender] -= amount;
        tokenShiba.transfer(msg.sender, amount);
    }
}
