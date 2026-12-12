// SPDX-License-Identifier: MIT

pragma solidity ^0.8.20;

import "@openzeppelin/contracts/token/ERC721/IERC721.sol";

import "@openzeppelin/contracts/token/ERC721/extensions/ERC721URIStorage.sol";
//import "@openzeppelin/contracts/token/ERC721/IERC721.sol";
//import "@openzeppelin/contracts/token/ERC721/IERC721.sol";

import "@openzeppelin/contracts/access/Ownable.sol";
import "@openzeppelin/contracts/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts/token/ERC20/IERC20.sol";

contract BBPNFT is ERC721, ERC721URIStorage, Ownable 
{

    address public constant DEAD_ADDRESS = 0x000000000000000000000000000000000000dEaD;

    // THE ERC-20 TOKEN on BNB:
    IERC20 bbp_token = IERC20(0xF103aEEc556412087747f0B3079088aDCB28137c);
    uint256 public deposit_count;
    mapping (address => uint) private mapBalances;
    mapping (uint256 => uint256) private mapTreasureChest;
    mapping (uint256 => bool) private mapIsDeleted;
    mapping (uint256 => bool) private mapIsMarketable;
    mapping (uint256 => bool) private mapIsSoulBound;
    mapping (uint256 => uint256) private mapBuyItNowAmount;
    mapping (uint256 => int) private mapNumberOfTransfers;
    mapping (uint256 => uint256) private mapOwner;

    uint256 public total_deposits;
    address public deployer;
    event Deposited(address indexed user, uint256 amount);
    event Withdrawn(address indexed user, uint256 amount);
    event Minted(address indexed user, uint256 tokenid);
    event Transferred(address indexed userfrom, address indexed userto, uint256 amount);

    constructor(string memory name, string memory symbol) ERC721(name,symbol)
    Ownable(msg.sender)
    {
        deployer = msg.sender;
    }

    // The following functions are overrides required by Solidity.
    function tokenURI(uint256 tokenId)
        public
        view
        override(ERC721, ERC721URIStorage)
        returns (string memory)
    {
        return super.tokenURI(tokenId);
    }

    function supportsInterface(bytes4 interfaceId)
        public
        view
        override(ERC721, ERC721URIStorage)
        returns (bool)
    {
        return super.supportsInterface(interfaceId);
    }

    //todo during next recompile and deploy, add the NFTTYPE (General, Orphan, Christian) as a property.
    

    function safeMint(address to, uint256 tokenId, string memory uri) public onlyOwner
    {
        _safeMint(to, tokenId);
        _setTokenURI(tokenId, uri); 
        emit Minted(to, tokenId);
    }

    function updateTokenURI(uint256 tokenId, string memory newUri) public onlyOwner {
        _setTokenURI(tokenId, newUri);
    }

    function MakeDeposit(address _from, uint AmountIn) public returns (uint)
    {
        require(AmountIn > 0, "Sorry, the amount you are depositing is too low [2].");
        require(bbp_token.transferFrom(msg.sender, address(this), AmountIn), "Collateral not found");
        deposit_count = deposit_count + 1;
        total_deposits += AmountIn;
        mapBalances[_from] += AmountIn;
        emit Deposited(_from, AmountIn);
        return mapBalances[_from];
    }

    function withdraw(address _to, uint withdrawAmount) public payable 
    {
        require(mapBalances[_to] >= withdrawAmount, "Sorry, the amount you requested exceeds your NFT storage balance.");
        uint256 curbal = bbp_token.balanceOf(address(this));
        require(curbal >= withdrawAmount, "Sorry, the amount you requested exceeds the NFT repository.");
        mapBalances[_to] -= withdrawAmount;
        total_deposits -= withdrawAmount;
        bbp_token.transfer(address(_to), withdrawAmount);
        emit Withdrawn(_to, withdrawAmount);
    }
    
    function getUserBalance(address userAddress) public view returns(uint){
        return mapBalances[userAddress];
    }

    // Checks how much BBP is in the master contract.
    function getContractBalance() public view returns(uint){
        return bbp_token.balanceOf(address(this));
    }

    function addressToUint256(address addr) public pure returns (uint256) 
    {
        return uint256(uint160(addr)); 
    }

    function isOwnerOrMinter(address _user, uint256 tokenid) public view returns (bool) 
    {
        return _user == deployer || addressToUint256(_user) == mapOwner[tokenid];
    }

    function getTreasureChest(uint256 tokenId) public view returns(uint256)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "TreasureChest::Caller is not owner nor approved");
        // If there is a baseURI but no tokenURI, concatenate the tokenID to the baseURI.
        return mapTreasureChest[tokenId];
    }

    function setTreasureChest(uint256 tokenId, uint256 treasureChestID) public returns(uint256)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapTreasureChest[tokenId] = treasureChestID;
        return mapTreasureChest[tokenId];
    }

    function setBuyItNowAmount(uint256 tokenId, uint256 buyItNowAmount) public returns(uint256)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapBuyItNowAmount[tokenId] = buyItNowAmount;
        return mapBuyItNowAmount[tokenId];
    }

    function getBuyItNowAmount(uint256 tokenId) public view returns(uint256)
    {
         return mapBuyItNowAmount[tokenId];
    }

    function getIsMarketable(uint256 tokenId) public view returns(bool)
    {
        return mapIsMarketable[tokenId];
    }

    function setIsMarketable(uint256 tokenId, bool isMarketable) public returns(bool)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapIsMarketable[tokenId] = isMarketable;
        return mapIsMarketable[tokenId];
    }

    function getNumberOfTransfers(uint256 tokenId) public view returns(int)
    {
        return mapNumberOfTransfers[tokenId];
    }

    function getIsDeleted(uint256 tokenId) public view returns(bool)
    {
        return mapIsDeleted[tokenId];
    }

    function setIsDeleted(uint256 tokenId, bool isDeleted) public returns(bool)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapIsDeleted[tokenId] = isDeleted;
        return mapIsDeleted[tokenId];
    }

    function getIsSoulBound(uint256 tokenId) public view returns(bool)
    {
        return mapIsSoulBound[tokenId];
    }

    function setIsSoulBound(uint256 tokenId, bool isSoulBound) public returns(bool)
    {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        require(mapIsSoulBound[tokenId] != true, "Sorry, once the token is soulbound, it cannot be changed back to a normal NFT.");
        mapIsSoulBound[tokenId] = isSoulBound;
        return mapIsSoulBound[tokenId];
    }

    function BuyItNow(address from, address to, uint256 tokenId) public payable 
    {
        // If the caller already paid >= the ARB Buyitnow amount, allow them to buy this NFT.
        require(mapIsMarketable[tokenId], "Sorry, this NFT is not marketable");
        require(mapIsDeleted[tokenId] == false, "Sorry, this NFT is deleted");

        // Soul bound token can go from 0 address to first minter, then from minter to first sponsor but never to a successive party
        if (mapIsSoulBound[tokenId])
        {
            require(mapNumberOfTransfers[tokenId] < 2, "Sorry, this NFT is soul bound, therefore it cannot be transferred.");
        }
        require(mapBuyItNowAmount[tokenId] > 0, "Sorry, the buy it now price must be set in order to buy it now.");
        require(mapBalances[to] >= mapBuyItNowAmount[tokenId], "Sorry, the buy it now price exceeds your balance.");
        //require(isOwnerOrMinter(_msgSender(), tokenId), "ERC721: transfer caller is not owner nor approved to transfer this NFT.");
        //require(isApprovedForAll(_msgSender(), from), "ERC721: Operator not approved to transfer this NFT.");

        mapBalances[to] -= mapBuyItNowAmount[tokenId];
        total_deposits -= mapBuyItNowAmount[tokenId];
     	// Once the buyer is debited and the seller credited, transfer the token:        
        // Sending the Old owner the money:
        bbp_token.approve(address(this), mapBuyItNowAmount[tokenId]);
        bbp_token.transfer(address(from), mapBuyItNowAmount[tokenId]);
        // approve the sale to the new buyer
        setApprovalForAll(to, true);

        // Execute the safe transfer
        _transfer(from, to, tokenId);

        //IERC721 nft = IERC721(nftContract);
        //nft.safeTransferFrom(from, to, tokenId);
        // Set the buyitnow back to 0, and marketable back to false
        emit Transferred(from, to, mapBuyItNowAmount[tokenId]);
        mapBuyItNowAmount[tokenId] = 0;
        mapIsMarketable[tokenId] = false;
    }

    /*
    function _beforeTokenTransfer(address from, address to, uint256 tokenId) internal virtual override(ERC721) 
    {
        //SOUL BOUND NFTS:
        if (mapIsSoulBound[tokenId])
        {
            require(mapNumberOfTransfers[tokenId] < 2 || from == address(0) || to == address(0)
             || to == DEAD_ADDRESS, "Sorry, this NFT is soul bound, therefore it cannot be transferred.");
        }
        mapNumberOfTransfers[tokenId]++;
        mapOwner[tokenId] = to;
        
        super._beforeTokenTransfer(from, to, tokenId);
    }
    */

}

