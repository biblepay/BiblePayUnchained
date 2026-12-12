// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import "@openzeppelin/contracts@5.4.0/token/ERC20/IERC20.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts@5.4.0/utils/ReentrancyGuard.sol";
import "@openzeppelin/contracts@5.4.0/utils/Strings.sol";
import "./AggregatorV3Interface.sol";

/**
 * @title BBP STAKER V2
 * @dev Replaces V1 (BBPSTAKER at 0x43aDaF0C971714A039320aA5eD3a6b2B675b4fa6), which hardcoded the V1 BBP token.
 *      Same model: holders keep BBP (and foreign assets) in their own wallet; the foundation snapshots holdings once a day
 *      (AddStakes) and anyone can trigger PayStake(staker), which always pays the staker. Rewards come from BBP donated
 *      to this contract with DepositBBP.
 *
 * Changes from V1 (2026-11-20 review):
 *  1. The BBP token is a constructor argument (and stakable asset 0), not a hardcoded address.
 *  2. AddStakes is owner-only. In V1 anyone could snapshot any address at a moment of their choosing (e.g. right after
 *     moving a large balance in), and the API already calls it with the foundation key.
 *  3. Payout uses min(current BBP balance, averaged snapshot BBP), not just the balance at payout time, so moving a big
 *     balance in right before PayStake no longer multiplies the reward.
 *  4. Asset 0 (BBP) can't be deleted (V1's swap-and-pop would have moved another asset into the BBP slot).
 *  5. Per-user asset data uses a nested mapping instead of uint256(address) + index keys.
 *  6. Chainlink prices must be positive; owner can be transferred; npm imports instead of GitHub master.
 */
contract BBPSTAKERV2 is ReentrancyGuard {
    using SafeERC20 for IERC20;
    using Strings for uint256;
    using Strings for address;

    address public owner;

    uint256 BBP_PRICE = 1;
    uint256 APR = 1;
    uint256 constant factor = 1e18;

    IERC20 public immutable tokenBBP;

    mapping(address => uint256) public balancesBBP;
    Staker[] public Stakers;
    mapping(address => uint256) private stakerIndexPlusOne;   // 0 = not on file
    StakableAsset[] public StakableAssets;
    mapping(address => mapping(uint256 => UserAsset)) public UserAssets;

    struct Staker {
        address userid;
        uint256 LastStakeTime;
        uint256 FirstStakeTime;
    }

    struct UserAsset {
        string Symbol;
        uint256 AvgPrice;
        uint256 AvgQty;
        uint256 LastPrice;
        uint256 LastQty;
        uint256 Count;
        uint256 time;
    }

    struct StakableAsset {
        address ERC20Coin;
        address ChainLinkOracle;
        string Symbol;
        uint256 Decimals;
    }

    event Deposited(address indexed user, uint256 amount);
    event Withdrawn(address indexed user, uint256 amount);
    event StakeAdded(address indexed user, uint256 time);
    event StakePaid(address indexed user, uint256 amount);
    event OwnershipTransferred(address indexed previousOwner, address indexed newOwner);

    modifier onlyOwner() {
        require(msg.sender == owner, "Must be owner");
        _;
    }

    constructor(address bbpToken) {
        require(bbpToken != address(0), "BBP token required");
        owner = msg.sender;
        tokenBBP = IERC20(bbpToken);
        // BBP = ordinal 0 so we can easily calculate "Coverage %". The other assets are the same as V1.
        StakableAssets.push(StakableAsset(bbpToken, bbpToken, "BBP", 11));
        StakableAssets.push(StakableAsset(0x2859e4544C4bB03966803b044A93563Bd2D0DD4D, 0xA615Be6cb0f3F36A641858dB6F30B9242d0ABeD8, "SHIB", 11));
        StakableAssets.push(StakableAsset(0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE, 0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE, "BNB", 11));
        StakableAssets.push(StakableAsset(0x55d398326f99059fF775485246999027B3197955, 0x501e21126486424567f40D490856094D72986E41, "USDT", 1));
    }

    function transferOwnership(address newOwner) external onlyOwner {
        require(newOwner != address(0), "New owner required");
        emit OwnershipTransferred(owner, newOwner);
        owner = newOwner;
    }

    function AddStakableAsset(address ERC20Token, address ChainLinkOracle, string calldata Symbol, uint256 decimals) external onlyOwner {
        StakableAssets.push(StakableAsset(ERC20Token, ChainLinkOracle, Symbol, decimals));
    }

    function DeleteStakableAsset(uint256 index) external onlyOwner {
        require(index > 0, "BBP (asset 0) cannot be deleted");
        require(index < StakableAssets.length, "Index out of bounds");
        StakableAssets[index] = StakableAssets[StakableAssets.length - 1];
        StakableAssets.pop();
    }

    function SetBBPPrice(uint256 price) external onlyOwner {
        BBP_PRICE = price;
    }

    function GetBBPPrice() public view returns (uint256) {
        return (10 ** StakableAssets[0].Decimals) * BBP_PRICE;
    }

    function GetAPR() external view returns (uint256) {
        return APR;
    }

    function SetAPR(uint256 apr) external onlyOwner {
        APR = apr;
    }

    function getBnbBalance(address target) public view returns (uint256) {
        return target.balance;
    }

    function getContractBnbBalance() public view returns (uint256) {
        return address(this).balance;
    }

    function getAssetBalance(address a) public view returns (uint256) {
        return tokenBBP.balanceOf(a);
    }

    function isOwner(address _user) public view returns (bool) {
        return _user == owner;
    }

    function GetBBPContractBalance() public view returns (uint256) {
        return tokenBBP.balanceOf(address(this));
    }

    // Same output format as V1: "Staker,<address>,<LastStakeTime>,<FirstStakeTime>".
    function ListStakers(uint256 offset) external view returns (string[] memory) {
        string[] memory rows = new string[](Stakers.length);
        for (uint256 i = offset; i < Stakers.length; i++) {
            Staker memory s = Stakers[i];
            rows[i] = string.concat("Staker", ",", s.userid.toHexString(), ",", s.LastStakeTime.toString(), ",", s.FirstStakeTime.toString());
        }
        return rows;
    }

    function GetStaker(address addr) internal returns (Staker storage) {
        uint256 ix = stakerIndexPlusOne[addr];
        if (ix > 0) return Stakers[ix - 1];
        Stakers.push(Staker(addr, 0, block.timestamp));
        stakerIndexPlusOne[addr] = Stakers.length;
        return Stakers[Stakers.length - 1];
    }

    function uintToInt(uint256 value) public pure returns (int256) {
        require(value <= uint256(type(int256).max), "Overflow: value too large");
        return int256(value);
    }

    function addressToUint256(address addr) public pure returns (uint256) {
        return uint256(uint160(addr));
    }

    // Same output format as V1.
    function GetStakes(address addr) external view returns (string[] memory) {
        string[] memory rows = new string[](StakableAssets.length);
        uint256 covRat = GetStakeCoverageRatio(addr);
        for (uint256 j = 0; j < StakableAssets.length; j++) {
            StakableAsset memory sa = StakableAssets[j];
            UserAsset memory ua = UserAssets[addr][j];
            string memory result1 = string.concat("UserAssets", ",", sa.Symbol, ",", ua.AvgPrice.toString(), ",", ua.AvgQty.toString(), ",", ua.LastPrice.toString());
            string memory result2 = string.concat(",", ua.LastQty.toString(), ",", ua.time.toString(), ",", ua.Count.toString(), ",", covRat.toString());
            rows[j] = string.concat(result1, result2);
        }
        return rows;
    }

    function int256ToString(int256 value) public pure returns (string memory) {
        return Strings.toString(uint256(value));
    }

    function GetAssetQuantity(StakableAsset memory stak, address myStaker) internal view returns (uint256) {
        if (keccak256(bytes(stak.Symbol)) == keccak256(bytes("BNB"))) {
            return getBnbBalance(myStaker);   // special case for the BSC native coin
        }
        return IERC20(stak.ERC20Coin).balanceOf(myStaker);
    }

    function GetAssetPrice(StakableAsset memory stak) internal view returns (uint256) {
        if (keccak256(bytes(stak.Symbol)) == keccak256(bytes("BBP"))) {
            return GetBBPPrice();   // special feed for BBP
        }
        (, int256 assetPrice, , , ) = AggregatorV3Interface(stak.ChainLinkOracle).latestRoundData();
        require(assetPrice > 0, "Bad oracle price");
        return (10 ** stak.Decimals) * uint256(assetPrice);
    }

    // Daily snapshot of a staker's holdings (the API's daily job, with the foundation key).
    function AddStakes(address mystaker) external onlyOwner returns (uint256) {
        Staker storage s0 = GetStaker(mystaker);
        require(block.timestamp - s0.LastStakeTime > (86400 - 3600), "User can only stake once per day.");
        s0.LastStakeTime = block.timestamp;

        for (uint256 j = 0; j < StakableAssets.length; j++) {
            StakableAsset memory stakAsset = StakableAssets[j];
            UserAsset memory ua = UserAssets[mystaker][j];
            ua.Symbol = stakAsset.Symbol;
            ua.LastPrice = GetAssetPrice(stakAsset);
            ua.LastQty = GetAssetQuantity(stakAsset, mystaker);
            ua.AvgPrice = (ua.LastPrice + ua.AvgPrice) / 2;
            ua.AvgQty = (ua.LastQty + ua.AvgQty) / 2;
            ua.Count = ua.Count + 1;
            ua.time = block.timestamp;
            UserAssets[mystaker][j] = ua;
        }
        emit StakeAdded(mystaker, block.timestamp);
        return 1;
    }

    // Anyone can donate BBP to fund rewards; the depositor can take back their own deposit.
    function DepositBBP(uint256 Amount) external nonReentrant {
        require(Amount > 0, "Amt must be > 0");
        tokenBBP.safeTransferFrom(msg.sender, address(this), Amount);
        balancesBBP[msg.sender] += Amount;
        emit Deposited(msg.sender, Amount);
    }

    function WithdrawBBP(uint256 Amount) external nonReentrant {
        require(balancesBBP[msg.sender] >= Amount, "Escrow not present");
        require(tokenBBP.balanceOf(address(this)) >= Amount, "Contract withdraw escrow not present");
        balancesBBP[msg.sender] -= Amount;
        tokenBBP.safeTransfer(msg.sender, Amount);
        emit Withdrawn(msg.sender, Amount);
    }

    function GetBBPUSDValue(address staker) public view returns (uint256) {
        UserAsset memory userBBPStake = UserAssets[staker][0];
        return userBBPStake.AvgQty * userBBPStake.AvgPrice;
    }

    function GetTotalForeign(address staker) public view returns (uint256) {
        uint256 TotalForeign = 0;
        for (uint256 j = 1; j < StakableAssets.length; j++) {
            UserAsset memory ua = UserAssets[staker][j];
            if (ua.time > 0 && ua.Count > 0) {
                TotalForeign += ua.AvgQty * ua.AvgPrice;
            }
        }
        return TotalForeign;
    }

    function GetStakeDayCount(address staker) public view returns (uint256) {
        uint256 DayCount = 0;
        for (uint256 j = 1; j < StakableAssets.length; j++) {
            UserAsset memory ua = UserAssets[staker][j];
            if (ua.time > 0 && ua.Count > 0) {
                DayCount = ua.Count;
            }
        }
        return DayCount;
    }

    function GetStakeCoverageRatio(address staker) public view returns (uint256) {
        uint256 BBPUSDValue = GetBBPUSDValue(staker);
        uint256 TotalForeign = GetTotalForeign(staker);
        uint256 CoverageRatio = (BBPUSDValue * factor) / (TotalForeign + 1);
        if (BBPUSDValue > TotalForeign) {
            CoverageRatio = factor / 2;
        }
        return CoverageRatio;
    }

    // Reward is based on the BBP the staker held across the snapshots AND still holds now (the lower of the two).
    function GetNextStakeAmount(address staker) public view returns (uint256) {
        uint256 DayCount = GetStakeDayCount(staker);
        uint256 CoverageRatio = GetStakeCoverageRatio(staker);
        uint256 current = GetAssetQuantity(StakableAssets[0], staker);
        uint256 averaged = UserAssets[staker][0].AvgQty;
        uint256 BBPQty = current < averaged ? current : averaged;
        return (BBPQty * CoverageRatio * APR * DayCount) / (365 * 1e22);
    }

    function PayStake(address staker) external nonReentrant {
        uint256 TotalOwed = GetNextStakeAmount(staker);
        require(TotalOwed > 0, "No stake owed");
        require(tokenBBP.balanceOf(address(this)) >= TotalOwed, "Contract pay escrow not present");

        // Mark as paid.
        for (uint256 j = 0; j < StakableAssets.length; j++) {
            UserAsset storage ua = UserAssets[staker][j];
            ua.Count = 0;
            ua.time = 0;
        }
        Staker storage s0 = GetStaker(staker);
        s0.LastStakeTime = block.timestamp;
        s0.FirstStakeTime = block.timestamp;

        tokenBBP.safeTransfer(staker, TotalOwed);
        emit StakePaid(staker, TotalOwed);
    }
}
