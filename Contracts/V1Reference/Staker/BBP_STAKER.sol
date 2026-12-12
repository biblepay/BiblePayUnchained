// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "@openzeppelin/contracts/token/ERC20/IERC20.sol";
import "https://raw.githubusercontent.com/OpenZeppelin/openzeppelin-contracts/refs/heads/master/contracts/utils/ReentrancyGuard.sol";
import "@openzeppelin/contracts/utils/Strings.sol";
import "@openzeppelin/contracts/token/ERC20/utils/SafeERC20.sol";
import "https://raw.githubusercontent.com/smartcontractkit/chainlink-evm/refs/heads/develop/contracts/src/v0.8/shared/interfaces/AggregatorV3Interface.sol";

using SafeERC20 for IERC20;

contract BBPSTAKER is ReentrancyGuard 
{

    using Strings for uint256; // Attach the library to uint256
    using Strings for address; // OpenZeppelin 4.9+ supports address.toHexString()
    address public owner;

    // The community can Donate BEP-20 BBP to this contract using the Deposit function.
    // This contract accrues Stake rewards once per day.  The web site needs to call ScanForStakes once per day.
    // To pay rewards out the user types a bible verse and calls PayStakeReward (address) which pays the reward.

    uint256 BBP_PRICE = 0x00000000000000000001;
    uint256 APR = 0x00000000000000000001;
    uint256 factor = 1000000000000000000;

    IERC20 tokenBBP = IERC20(0xF103aEEc556412087747f0B3079088aDCB28137c); // BBP

    mapping(address => uint256) public balancesBBP;
    Staker[] public Stakers;
    StakableAsset[] public StakableAssets;
    mapping(uint256 => UserAsset) public UserAssets;

    struct Staker
    {
        address userid;
        uint256 LastStakeTime;
        uint256 FirstStakeTime;
    }

    struct UserAsset
    {
        string Symbol;
        uint256 AvgPrice;
        uint256 AvgQty;
        uint256 LastPrice;
        uint256 LastQty;
        uint256 Count;
        uint256 time;
    }

    struct StakableAsset
    {
        address ERC20Coin;
        address ChainLinkOracle;
        string Symbol;
        uint256 Decimals;
    }

    event Deposited(address indexed user, uint256 amount);
    event Withdrawn(address indexed user, uint256 amount);
    event StakeAdded(address indexed user, uint256 time);
    event StakePaid(address indexed user, uint256 amount);

    constructor() 
    {
        owner = msg.sender;
        // Add the base stakable assets here.
        // BBP = Ordinal 0 so we can easily calculate "Coverage %".
        StakableAssets.push(StakableAsset(0xF103aEEc556412087747f0B3079088aDCB28137c, 0xF103aEEc556412087747f0B3079088aDCB28137c, "BBP",  11)); 
        StakableAssets.push(StakableAsset(0x2859e4544C4bB03966803b044A93563Bd2D0DD4D, 0xA615Be6cb0f3F36A641858dB6F30B9242d0ABeD8, "SHIB", 11)); 
        StakableAssets.push(StakableAsset(0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE, 0x0567F2323251f0Aab15c8dFb1967E4e8A7D42aeE, "BNB",  11)); 
        StakableAssets.push(StakableAsset(0x55d398326f99059fF775485246999027B3197955, 0x501e21126486424567f40D490856094D72986E41, "USDT",  1));
        // Add the ability to Add more stakable assets or remove an asset.
    }

    function AddStakableAsset(address ERC20Token, address ChainLinkOracle, string calldata Symbol, uint256 decimals) external
    {
         require(msg.sender == owner, "Must be owner to add more assets.");
         StakableAssets.push(StakableAsset(ERC20Token, ChainLinkOracle, Symbol, decimals));
    }

    function DeleteStakableAsset(uint256 index) external
    {
        require(index < StakableAssets.length, "Index out of bounds");
        require(msg.sender == owner, "Must be owner to delete assets.");
        StakableAssets[index] = StakableAssets[StakableAssets.length - 1];
        StakableAssets.pop();
    }

    function SetBBPPrice(uint256 price) external
    {
         require(msg.sender == owner, "Must be owner");
         BBP_PRICE = price;
    }

    function GetBBPPrice() public view returns (uint256)
    {
        StakableAsset memory sa = StakableAssets[0];
        uint256 priceFactor = 10 ** sa.Decimals;
        uint256 totalPriceOut = priceFactor * BBP_PRICE;
        return totalPriceOut;
    }

    function GetAPR() external view returns (uint256)
    {
        return APR;
    }

    function SetAPR(uint256 apr) external 
    {
         require(msg.sender == owner, "Must be owner");
         APR = apr;
    }

    
    // Get the BNB balance of an address.
    function getBnbBalance(address target) public view returns (uint256) {
        return target.balance; 
    }

    // Check the BNB balance of the smart contract itself
    function getContractBnbBalance() public view returns (uint256) {
        return address(this).balance;
    }

    function getAssetBalance(address a) public view returns (uint256) {
       return tokenBBP.balanceOf(a);
    }

    function isOwner(address _user) public view returns (bool) 
    {
        return _user == owner;
    }

    function GetBBPContractBalance() public view returns (uint256)
    {
        return tokenBBP.balanceOf(address(this));
    }

    function ListStakers(uint256 offset) external view returns (string[] memory)
    {
        string[] memory rows = new string[](Stakers.length);
        for (uint256 i = offset; i < Stakers.length; i++)
        {
            Staker memory s = Stakers[i];
            string memory sUID = s.userid.toHexString();
            string memory sLST = s.LastStakeTime.toString();
            string memory sFST = s.FirstStakeTime.toString();
            string memory dlm = ",";
            string memory result = string.concat('Staker',dlm,sUID,dlm,sLST,dlm,sFST);
            rows[i] = result;
        }
        return rows;
    }

    function GetStaker(address addr) internal returns (Staker storage)
    {
        for (uint256 i = 0; i < Stakers.length; i++)
        {
            if (Stakers[i].userid == addr)
            {
                return Stakers[i];
            }
        }
        Stakers.push(Staker(addr,0,block.timestamp));
        return Stakers[Stakers.length-1];
    }

    
    function uintToInt(uint256 value) public pure returns (int256)
    {
        require(value <= uint256(type(int256).max), "Overflow: value too large");
        return int256(value);
    }

    function addressToUint256(address addr) public pure returns (uint256) 
    {
        return uint256(uint160(addr)); 
    }

    function GetStakes(address addr) external view returns (string[] memory)
    {
        string memory dlm = ",";
        string[] memory rows = new string[](StakableAssets.length);
        for (uint256 j = 0; j < StakableAssets.length; j++)
        {
            StakableAsset memory sa = StakableAssets[j];
            UserAsset memory ua = UserAssets[addressToUint256(addr) + j];
            {
                uint256 covRat = GetStakeCoverageRatio(addr);
                string memory result1 = string.concat('UserAssets',dlm,sa.Symbol,dlm,
                     ua.AvgPrice.toString(),dlm,ua.AvgQty.toString(),
                     dlm,ua.LastPrice.toString());
                string memory result2 = string.concat(dlm,ua.LastQty.toString(),dlm,
                     ua.time.toString(), dlm, ua.Count.toString(), dlm, covRat.toString());
                string memory result3 = string.concat(result1,result2);
                rows[j] = result3;
            }
        }
        return rows;
    }

    function int256ToString(int256 value) public pure returns (string memory) {
        return Strings.toString(uint256(value));
    }

    function GetAssetQuantity(StakableAsset memory stak, address myStaker) internal view returns (uint256)
    {
       if (keccak256(bytes(stak.Symbol)) == keccak256(bytes("BNB")))
        {
            // special case for binance BSC chain.
            uint256 theQ = getBnbBalance(myStaker);
            return theQ;
        }
        IERC20 tokenERC = IERC20(stak.ERC20Coin); 
        uint256 theQty = tokenERC.balanceOf(myStaker);
        return theQty;
    }

    function GetAssetPrice(StakableAsset memory stak) internal view returns (uint256)
    {
        if (keccak256(bytes(stak.Symbol)) == keccak256(bytes("BBP")))
        {
            // Special feed for BBP.
            return GetBBPPrice();
        }
        AggregatorV3Interface assetPriceFeed = AggregatorV3Interface(stak.ChainLinkOracle);
        int256 assetPrice = 0;
        (, assetPrice, , , ) = assetPriceFeed.latestRoundData();
        uint256 priceOut = (uint256)(assetPrice);
        uint256 priceFactor = 10 ** stak.Decimals;
        uint256 totalPriceOut = priceFactor * priceOut;
        return totalPriceOut;
    }

    function AddStakes(address mystaker) external returns (uint256)
    {
        // Ensures staker is on file.
        Staker storage s0 = GetStaker(mystaker);
        // Prevent Staking if they have staked in the last 24 hours.
        uint256 nElapsed = block.timestamp - s0.LastStakeTime;
        require(nElapsed > (86400-3600), "User can only stake once per day.");
        s0.LastStakeTime = block.timestamp;

        for (uint256 j = 0; j < StakableAssets.length; j++)
        {
            StakableAsset memory stakAsset = StakableAssets[j];
            UserAsset memory ua = UserAssets[addressToUint256(mystaker) + j];
            ua.LastPrice = GetAssetPrice(stakAsset);
            ua.LastQty = GetAssetQuantity(stakAsset, mystaker);
            ua.AvgPrice = (ua.LastPrice + ua.AvgPrice) / 2;
            ua.AvgQty = (ua.LastQty + ua.AvgQty) / 2;
            ua.Count = ua.Count + 1;
            ua.time = block.timestamp;
            UserAssets[addressToUint256(mystaker) + j] = ua;
        }
        return 1;
    }

    function DepositBBP(uint256 Amount) external nonReentrant
    {
         require(Amount > 0, "Amt must be > 0");
         require(tokenBBP.transferFrom(msg.sender, address(this), Amount), "Collateral not found");
         balancesBBP[msg.sender] += Amount;
         emit Deposited(msg.sender, Amount);
    }

    function WithdrawBBP(uint256 Amount) external nonReentrant 
    {
        require(balancesBBP[msg.sender] >= Amount, "Escrow not present");
        require(tokenBBP.balanceOf(address(this)) >= Amount, "Contract withdraw escrow not present");
        balancesBBP[msg.sender] -= Amount;
        tokenBBP.safeTransfer(msg.sender, Amount);
        emit Withdrawn(msg.sender, Amount);
    }

    function GetBBPUSDValue(address staker) public view returns (uint256)
    {
        UserAsset memory userBBPStake = UserAssets[addressToUint256(staker)+0];
        //uint256 APR = 1100;  //11%
        uint256 BBPUSDValue = userBBPStake.AvgQty * userBBPStake.AvgPrice;
        return BBPUSDValue;
    }
    function GetTotalForeign(address staker) public view returns (uint256)
    {
        uint256 TotalForeign = 0;
        for (uint256 j = 1; j < StakableAssets.length; j++)
        {
            UserAsset memory ua = UserAssets[addressToUint256(staker)+j];
            if (ua.time > 0 && ua.Count > 0)
            {
                uint256 ForeignValue = ua.AvgQty * ua.AvgPrice;
                TotalForeign += ForeignValue;
            }
        }
        return TotalForeign;
    }
    function GetStakeDayCount(address staker) public view returns(uint256)
    {
        uint256 DayCount = 0;        
        for (uint256 j = 1; j < StakableAssets.length; j++)
        {
            UserAsset memory ua = UserAssets[addressToUint256(staker)+j];
            if (ua.time > 0 && ua.Count > 0)
            {
                DayCount = ua.Count;
            }
        }
        return DayCount;
    }

    function GetStakeCoverageRatio(address staker) public view returns (uint256)
    {
        uint256 BBPUSDValue = GetBBPUSDValue(staker);
        uint256 TotalForeign = GetTotalForeign(staker);
        uint256 CoverageRatio = (BBPUSDValue * factor)/(TotalForeign+1);
        if (BBPUSDValue > TotalForeign)
        {
            CoverageRatio = factor / 2;
        }
        return CoverageRatio;
    }

    function GetNextStakeAmount(address staker) public view returns (uint256)
    {
        uint256 DayCount = GetStakeDayCount(staker);
        uint256 CoverageRatio = GetStakeCoverageRatio(staker);
        uint256 myFactor = 10 ** 22;
        StakableAsset memory sa = StakableAssets[0];
        uint256 BBPQty = GetAssetQuantity(sa, staker);
        uint256 TotalOwedBBP = (BBPQty * CoverageRatio * APR * DayCount) / (365 * myFactor);
        return TotalOwedBBP;
    }

    function PayStake(address staker) external nonReentrant
    {
        uint256 TotalOwed = GetNextStakeAmount(staker);

        require(TotalOwed > 0, "No stake owed");
        require(tokenBBP.balanceOf(address(this)) >= TotalOwed, "Contract pay escrow not present");

        // Mark as paid.
        for (uint256 j = 0; j < StakableAssets.length; j++)
        {
            UserAsset storage ua = UserAssets[addressToUint256(staker)+j];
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
