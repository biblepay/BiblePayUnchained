// SPDX-License-Identifier: MIT
pragma solidity ^0.8.24;

// Remix unit tests: open this file in Remix, then "Solidity Unit Testing" plugin -> Run.
import "remix_tests.sol";
import "@openzeppelin/contracts@5.4.0/token/ERC20/ERC20.sol";
import "./BBP_ERC20_V2.sol";

// Stand-in for SHIBA INU (18 decimals) so the tests never touch the real token.
contract MockShiba is ERC20 {
    constructor() ERC20("Mock SHIBA", "SHIB") {}
    function mint(address to, uint256 amount) external { _mint(to, amount); }
}

// A second user, to prove one user cannot use another user's SHIBA.
contract OtherUser {
    function deposit(MockShiba s, BIBLEPAYBEP20V2 t, uint256 amount) external {
        s.approve(address(t), amount);
        t.DepositShiba(amount);
    }
    function tryMint(BIBLEPAYBEP20V2 t, uint256 amount) external returns (bool) {
        try t.MineCoins(amount) { return true; } catch { return false; }
    }
}

contract BBPV2Test {
    MockShiba shib;
    BIBLEPAYBEP20V2 bbp;
    OtherUser bob;

    function beforeEach() public {
        shib = new MockShiba();
        bbp = new BIBLEPAYBEP20V2(address(shib));
        bob = new OtherUser();
        shib.mint(address(this), 1000 ether);
        shib.mint(address(bob), 1000 ether);
    }

    function testSymbolAndCap() public {
        Assert.equal(bbp.symbol(), "BBP", "symbol should be BBP");
        Assert.equal(bbp.cap(), 1_000_000_000 ether, "cap should be 1B");
    }

    function testDepositThenMintOneToOne() public {
        shib.approve(address(bbp), 100 ether);
        bbp.DepositShiba(100 ether);
        Assert.equal(bbp.balanceShiba(address(this)), 100 ether, "deposit credited");
        Assert.equal(bbp.totalShibaLocked(), 100 ether, "total locked");
        bbp.MineCoins(100 ether);
        Assert.equal(bbp.balanceOf(address(this)), 100 ether, "minted 1:1");
    }

    // V1 bug 2: tiny deposit allowed a huge mint. V2 must refuse anything above the deposit.
    function testCannotMintMoreThanDeposit() public {
        shib.approve(address(bbp), 1 ether);
        bbp.DepositShiba(1 ether);
        bool ok = true;
        try bbp.MineCoins(2 ether) { ok = true; } catch { ok = false; }
        Assert.equal(ok, false, "mint above deposit must fail");
        bbp.MineCoins(1 ether);
        try bbp.MineCoins(1) { ok = true; } catch { ok = false; }
        Assert.equal(ok, false, "second mint past deposit must fail");
    }

    // V1 bug 1: another user's SHIBA could be claimed. V2 has no ack: SHIBA only counts when YOU deposit it.
    function testCannotUseOthersShiba() public {
        bob.deposit(shib, bbp, 500 ether);
        // SHIBA sent directly (not via DepositShiba) credits nobody either.
        shib.transfer(address(bbp), 10 ether);
        bool ok = true;
        try bbp.MineCoins(1 ether) { ok = true; } catch { ok = false; }
        Assert.equal(ok, false, "user with no deposit must not mint");
        Assert.equal(bob.tryMint(bbp, 500 ether), true, "depositor can mint own amount");
        Assert.equal(bob.tryMint(bbp, 1), false, "depositor cannot exceed own amount");
    }

    function testWithdrawLockedUntilMaturity() public {
        shib.approve(address(bbp), 10 ether);
        bbp.DepositShiba(10 ether);
        bool ok = true;
        try bbp.RequestFullyVestedRewards(10 ether) { ok = true; } catch { ok = false; }
        Assert.equal(ok, false, "withdraw before 4 years must fail");
    }
}
