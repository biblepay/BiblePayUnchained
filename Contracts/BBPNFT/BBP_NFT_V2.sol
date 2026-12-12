// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

import "@openzeppelin/contracts@5.4.0/token/ERC721/ERC721.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC721/extensions/ERC721URIStorage.sol";
import "@openzeppelin/contracts@5.4.0/access/Ownable.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/IERC20.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/utils/SafeERC20.sol";
import "@openzeppelin/contracts@5.4.0/utils/ReentrancyGuard.sol";

/**
 * @title BBP NFT V2
 * @dev Replaces V1 (BBPNFT at 0x735b120795c59524e2c7A63a07e7db670803F0dd), which hardcoded the V1 BBP token.
 *      Same model: the foundation mints; buyers deposit BBP into the contract (MakeDeposit) and then BuyItNow
 *      pays the seller from that deposit and transfers the NFT.
 *
 * Changes from V1 (2026-11-20 review):
 *  1. The BBP token is a constructor argument.
 *  2. BuyItNow: only the buyer can spend their own deposit (V1 let anyone call BuyItNow(from, to, id) and force a
 *     purchase with someone else's balance), `from` must be the current owner, and the stray setApprovalForAll
 *     (which made the caller approve `to` as operator of ALL the caller's NFTs) is removed.
 *  3. Soulbound and transfer counting actually work (V1's hook was commented out, so the counter never moved and
 *     soulbound NFTs could be resold). Implemented in the OpenZeppelin 5 _update hook.
 *  4. A listing (marketable + price) is cleared whenever the NFT changes hands, so a new owner's NFT can't be bought
 *     at the previous owner's price.
 *  5. "Owner or minter" means the current ERC721 owner or the deployer (V1's mapOwner was never updated, so only the
 *     deployer could ever manage an NFT).
 *  6. withdraw pays only the caller's own deposit; SafeERC20; reentrancy guard; no payable functions.
 */
contract BBPNFTV2 is ERC721, ERC721URIStorage, Ownable, ReentrancyGuard {
    using SafeERC20 for IERC20;

    address public constant DEAD_ADDRESS = 0x000000000000000000000000000000000000dEaD;

    IERC20 public immutable bbp_token;
    address public immutable deployer;
    uint256 public deposit_count;
    uint256 public total_deposits;

    mapping(address => uint256) private mapBalances;
    mapping(uint256 => uint256) private mapTreasureChest;
    mapping(uint256 => bool) private mapIsDeleted;
    mapping(uint256 => bool) private mapIsMarketable;
    mapping(uint256 => bool) private mapIsSoulBound;
    mapping(uint256 => uint256) private mapBuyItNowAmount;
    mapping(uint256 => int256) private mapNumberOfTransfers;

    event Deposited(address indexed user, uint256 amount);
    event Withdrawn(address indexed user, uint256 amount);
    event Minted(address indexed user, uint256 tokenid);
    event Transferred(address indexed userfrom, address indexed userto, uint256 amount);

    constructor(string memory name, string memory symbol, address bbpToken)
        ERC721(name, symbol)
        Ownable(msg.sender)
    {
        require(bbpToken != address(0), "BBP token required");
        bbp_token = IERC20(bbpToken);
        deployer = msg.sender;
    }

    // ---- OpenZeppelin 5 overrides ----

    function tokenURI(uint256 tokenId) public view override(ERC721, ERC721URIStorage) returns (string memory) {
        return super.tokenURI(tokenId);
    }

    function supportsInterface(bytes4 interfaceId) public view override(ERC721, ERC721URIStorage) returns (bool) {
        return super.supportsInterface(interfaceId);
    }

    // Every mint / transfer / burn passes through here.
    function _update(address to, uint256 tokenId, address auth) internal override returns (address) {
        address from = _ownerOf(tokenId);
        // Soulbound: mint (1st move) and minter -> first sponsor (2nd move) are allowed, then only burning.
        if (from != address(0) && mapIsSoulBound[tokenId]) {
            require(mapNumberOfTransfers[tokenId] < 2 || to == address(0) || to == DEAD_ADDRESS,
                "Sorry, this NFT is soul bound, therefore it cannot be transferred.");
        }
        mapNumberOfTransfers[tokenId]++;
        if (from != address(0)) {
            // New owner: any listing by the previous owner ends.
            mapIsMarketable[tokenId] = false;
            mapBuyItNowAmount[tokenId] = 0;
        }
        return super._update(to, tokenId, auth);
    }

    // ---- Minting (foundation) ----

    function safeMint(address to, uint256 tokenId, string memory uri) public onlyOwner {
        _safeMint(to, tokenId);
        _setTokenURI(tokenId, uri);
        emit Minted(to, tokenId);
    }

    function updateTokenURI(uint256 tokenId, string memory newUri) public onlyOwner {
        _setTokenURI(tokenId, newUri);
    }

    // ---- BBP deposits for buying ----

    // Pulls BBP from the caller (approve first) and credits `_from` (normally the caller).
    function MakeDeposit(address _from, uint256 AmountIn) public nonReentrant returns (uint256) {
        require(AmountIn > 0, "Sorry, the amount you are depositing is too low [2].");
        bbp_token.safeTransferFrom(msg.sender, address(this), AmountIn);
        deposit_count = deposit_count + 1;
        total_deposits += AmountIn;
        mapBalances[_from] += AmountIn;
        emit Deposited(_from, AmountIn);
        return mapBalances[_from];
    }

    // Withdraw your own unused deposit. (`_to` kept for V1 call compatibility; it must be the caller.)
    function withdraw(address _to, uint256 withdrawAmount) public nonReentrant {
        require(_to == msg.sender, "You can only withdraw your own balance.");
        require(mapBalances[_to] >= withdrawAmount, "Sorry, the amount you requested exceeds your NFT storage balance.");
        mapBalances[_to] -= withdrawAmount;
        total_deposits -= withdrawAmount;
        bbp_token.safeTransfer(_to, withdrawAmount);
        emit Withdrawn(_to, withdrawAmount);
    }

    function getUserBalance(address userAddress) public view returns (uint256) {
        return mapBalances[userAddress];
    }

    function getContractBalance() public view returns (uint256) {
        return bbp_token.balanceOf(address(this));
    }

    // ---- NFT properties (current owner or the deployer) ----

    function addressToUint256(address addr) public pure returns (uint256) {
        return uint256(uint160(addr));
    }

    function isOwnerOrMinter(address _user, uint256 tokenid) public view returns (bool) {
        return _user == deployer || (_ownerOf(tokenid) != address(0) && _ownerOf(tokenid) == _user);
    }

    function getTreasureChest(uint256 tokenId) public view returns (uint256) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "TreasureChest::Caller is not owner nor approved");
        return mapTreasureChest[tokenId];
    }

    function setTreasureChest(uint256 tokenId, uint256 treasureChestID) public returns (uint256) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapTreasureChest[tokenId] = treasureChestID;
        return mapTreasureChest[tokenId];
    }

    function setBuyItNowAmount(uint256 tokenId, uint256 buyItNowAmount) public returns (uint256) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapBuyItNowAmount[tokenId] = buyItNowAmount;
        return mapBuyItNowAmount[tokenId];
    }

    function getBuyItNowAmount(uint256 tokenId) public view returns (uint256) {
        return mapBuyItNowAmount[tokenId];
    }

    function getIsMarketable(uint256 tokenId) public view returns (bool) {
        return mapIsMarketable[tokenId];
    }

    function setIsMarketable(uint256 tokenId, bool isMarketable) public returns (bool) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapIsMarketable[tokenId] = isMarketable;
        return mapIsMarketable[tokenId];
    }

    function getNumberOfTransfers(uint256 tokenId) public view returns (int256) {
        return mapNumberOfTransfers[tokenId];
    }

    function getIsDeleted(uint256 tokenId) public view returns (bool) {
        return mapIsDeleted[tokenId];
    }

    function setIsDeleted(uint256 tokenId, bool isDeleted) public returns (bool) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        mapIsDeleted[tokenId] = isDeleted;
        return mapIsDeleted[tokenId];
    }

    function getIsSoulBound(uint256 tokenId) public view returns (bool) {
        return mapIsSoulBound[tokenId];
    }

    function setIsSoulBound(uint256 tokenId, bool isSoulBound) public returns (bool) {
        require(isOwnerOrMinter(_msgSender(), tokenId), "Caller is not owner nor approved");
        require(mapIsSoulBound[tokenId] != true, "Sorry, once the token is soulbound, it cannot be changed back to a normal NFT.");
        mapIsSoulBound[tokenId] = isSoulBound;
        return mapIsSoulBound[tokenId];
    }

    // ---- Purchase ----

    // The buyer (msg.sender == to) pays the listed price from their deposit; the seller is paid and the NFT moves.
    function BuyItNow(address from, address to, uint256 tokenId) public nonReentrant {
        require(to == msg.sender, "Only the buyer can buy, using their own deposit.");
        require(from == ownerOf(tokenId), "Seller is not the current owner.");
        require(from != to, "You already own this NFT.");
        require(mapIsMarketable[tokenId], "Sorry, this NFT is not marketable");
        require(mapIsDeleted[tokenId] == false, "Sorry, this NFT is deleted");
        uint256 price = mapBuyItNowAmount[tokenId];
        require(price > 0, "Sorry, the buy it now price must be set in order to buy it now.");
        require(mapBalances[to] >= price, "Sorry, the buy it now price exceeds your balance.");

        mapBalances[to] -= price;
        total_deposits -= price;
        _transfer(from, to, tokenId);          // soulbound rule enforced; listing cleared in _update
        bbp_token.safeTransfer(from, price);   // pay the seller
        emit Transferred(from, to, price);
    }
}
