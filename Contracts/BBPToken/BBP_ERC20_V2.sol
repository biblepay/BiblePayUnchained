// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

// Remix resolves these versioned npm imports automatically.
import "@openzeppelin/contracts@5.4.0/token/ERC20/ERC20.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/extensions/ERC20Capped.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/IERC20.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts@5.4.0/utils/ReentrancyGuard.sol";

/**
 * @title BIBLEPAY BEP-20 TOKEN V2 (symbol BBP), 1B max supply
 * @dev Replaces V1 (BIBLEPAYERC220 at 0xF103aEEc556412087747f0B3079088aDCB28137c).
 *      Fair release: anyone can mint BBP 1:1 against SHIBA INU they lock in this contract.
 *      Locked SHIBA can be withdrawn only by its depositor, 4 years after this contract is deployed.
 *      No owner / admin functions: nobody can mint without SHIBA, pause, or move anyone's funds.
 *
 * Changes from V1 (2026-11-20 review):
 *  1. Deposits are pulled with transferFrom in DepositShiba (approve first). V1's AckDeposit credited
 *     "contract SHIBA balance minus MY credit", ignoring other users' credit, so anyone could claim SHIBA
 *     deposited by others - and even with that fixed, a plain transfer + ack can be front-run. Removed.
 *  2. MineCoins checks minted + mint_amount <= deposited. V1 checked minted < deposited BEFORE adding,
 *     so a tiny deposit allowed one mint of up to ~1M BBP.
 *  3. totalShibaLocked tracks all credited SHIBA; withdrawals use SafeERC20 and are reentrancy-guarded.
 *  4. Symbol "BBP". Soft cap and 4-year lock keep V1's launch time (see LAUNCH_TIME).
 *  5. Events for deposits, mints and withdrawals. No Ownable (V1's owner had no functions anyway).
 */
contract BIBLEPAYBEP20V2 is ERC20Capped, ReentrancyGuard {
    using SafeERC20 for IERC20;

    uint256 public constant MAX_SUPPLY_COINS = 1_000_000_000;      // 1B
    uint256 public constant DAILY_EMISSION_COINS = 1_000_000;      // soft cap grows 1M per day
    uint256 public constant MAX_MINT_PER_CALL_COINS = 1_000_000;   // largest single mint
    uint256 public constant LOCK_SECONDS = 86400 * 365 * 4;        // SHIBA lock: 4 years

    // The soft cap and the SHIBA lock run from the ORIGINAL BBP launch (V1, April 2026), so V2 continues the same
    // emission schedule and lock-end date (2030), and minting works on day one (a cap that started at deployment
    // would allow 0 BBP for the first 24 hours). With the 1:1 SHIBA fix, the soft cap is a pace limit, not a safeguard.
    uint256 public constant LAUNCH_TIME = 1775404755;

    IERC20 public immutable tokenShiba;

    mapping(address => uint256) public balanceShiba;   // SHIBA locked by each depositor
    mapping(address => uint256) public balanceMinted;  // BBP minted by each depositor
    uint256 public totalShibaLocked;                   // sum of balanceShiba

    event ShibaDeposited(address indexed user, uint256 amount);
    event CoinsMined(address indexed user, uint256 amount);
    event ShibaWithdrawn(address indexed user, uint256 amount);

    constructor(address shibaToken)
        ERC20("BIBLEPAY", "BBP")
        ERC20Capped(MAX_SUPPLY_COINS * 1e18)
    {
        require(shibaToken != address(0), "SHIBA address required");
        tokenShiba = IERC20(shibaToken);
    }

    // Total supply allowed so far: 1M BBP per full day since the original BBP launch.
    function GetSoftCap() public view returns (uint256) {
        if (block.timestamp <= LAUNCH_TIME) return 0;
        uint256 liveDays = (block.timestamp - LAUNCH_TIME) / 86400;
        return DAILY_EMISSION_COINS * liveDays * 1e18;
    }

    function GetBlockTime() public view returns (uint256) {
        return block.timestamp;
    }

    // Lock SHIBA in this contract. Call tokenShiba.approve(thisContract, amount) first.
    function DepositShiba(uint256 amount) external nonReentrant {
        require(amount > 0, "Amount must be > 0");
        uint256 before = tokenShiba.balanceOf(address(this));
        tokenShiba.safeTransferFrom(msg.sender, address(this), amount);
        uint256 received = tokenShiba.balanceOf(address(this)) - before;   // exact amount actually received
        require(received > 0, "Deposit not received");
        balanceShiba[msg.sender] += received;
        totalShibaLocked += received;
        emit ShibaDeposited(msg.sender, received);
    }

    // Mint BBP 1:1 against your locked SHIBA (both 18 decimals).
    function MineCoins(uint256 mint_amount) external nonReentrant {
        require(mint_amount > 0, "Amount must be > 0");
        require(mint_amount <= MAX_MINT_PER_CALL_COINS * 1e18, "Unable to mint more than this per call.");
        require(balanceMinted[msg.sender] + mint_amount <= balanceShiba[msg.sender], "Not enough SHIBA on deposit.");
        require(totalSupply() + mint_amount <= GetSoftCap(), "Total supply would exceed daily soft cap");
        balanceMinted[msg.sender] += mint_amount;
        _mint(msg.sender, mint_amount);   // ERC20Capped enforces the 1B hard cap
        emit CoinsMined(msg.sender, mint_amount);
    }

    // After the 4-year lock, depositors take back their SHIBA. Minted BBP is theirs to keep.
    function RequestFullyVestedRewards(uint256 amount) external nonReentrant {
        require(block.timestamp > LAUNCH_TIME + LOCK_SECONDS, "Shiba not mature yet.");
        require(amount > 0 && balanceShiba[msg.sender] >= amount, "Your balance is lower than the requested amount.");
        balanceShiba[msg.sender] -= amount;
        totalShibaLocked -= amount;
        tokenShiba.safeTransfer(msg.sender, amount);
        emit ShibaWithdrawn(msg.sender, amount);
    }

    function GetSavingsBalance() external view returns (uint256) {
        return balanceShiba[msg.sender];
    }

    function GetAmountMinted() external view returns (uint256) {
        return balanceMinted[msg.sender];
    }

    function GetMaxSupply() external view returns (uint256) {
        return cap();
    }
}
