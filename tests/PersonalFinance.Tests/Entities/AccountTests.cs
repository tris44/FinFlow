using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Entities;

public class AccountTests
{
    [Fact]
    public void Deposit_PositiveAmount_IncreasesBalance()
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        account.Deposit(50_000m);

        Assert.Equal(150_000m, account.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Deposit_NonPositiveAmount_Throws(int amount)
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(() => account.Deposit(amount));
        Assert.Equal(100_000m, account.Balance);
    }

    [Fact]
    public void Withdraw_WithinBalance_DecreasesBalance()
    {
        var account = new BankAccount(Guid.NewGuid(), "Lương", 500_000m, "Vietcombank");

        account.Withdraw(200_000m);

        Assert.Equal(300_000m, account.Balance);
    }

    [Fact]
    public void Withdraw_ExactlyBalance_LeavesZero()
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        account.Withdraw(100_000m);

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_ThrowsAndKeepsBalance()
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(() => account.Withdraw(100_001m));
        Assert.Equal(100_000m, account.Balance);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Withdraw_NonPositiveAmount_Throws(int amount)
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(() => account.Withdraw(amount));
    }

    [Fact]
    public void CreditAccount_WithdrawWithinLimit_BalanceGoesNegative()
    {
        var card = new CreditAccount(Guid.NewGuid(), "Visa", 0m, creditLimit: 10_000_000m);

        card.Withdraw(4_000_000m);

        Assert.Equal(-4_000_000m, card.Balance);
        Assert.Equal(4_000_000m, card.Debt);
        Assert.Equal(6_000_000m, card.AvailableToSpend);
    }

    [Fact]
    public void CreditAccount_WithdrawBeyondLimit_ThrowsAndKeepsBalance()
    {
        var card = new CreditAccount(Guid.NewGuid(), "Visa", -4_000_000m, creditLimit: 10_000_000m);

        Assert.Throws<DomainException>(() => card.Withdraw(7_000_000m));
        Assert.Equal(-4_000_000m, card.Balance);
    }

    [Fact]
    public void AnyAccountKind_UsedThroughBaseType_ObeysItsOwnSpendingRule()
    {
        // Đa hình: cùng một lời gọi Withdraw trên kiểu Account, mỗi loại tự áp quy tắc của mình.
        Account[] accounts =
        [
            new CashAccount(Guid.NewGuid(), "Ví", 1_000m),
            new BankAccount(Guid.NewGuid(), "Lương", 1_000m, "BIDV"),
            new CreditAccount(Guid.NewGuid(), "Visa", 0m, creditLimit: 1_000m),
        ];

        foreach (Account account in accounts)
        {
            decimal before = account.Balance;

            account.Withdraw(1_000m);

            Assert.Equal(before - 1_000m, account.Balance);
            Assert.Equal(0m, account.AvailableToSpend);
            Assert.Throws<DomainException>(() => account.Withdraw(1m));
        }
    }

    [Fact]
    public void DetailText_IsSpecificToEachAccountKind()
    {
        Assert.Equal(string.Empty, new CashAccount(Guid.NewGuid(), "Ví", 0m).DetailText);
        Assert.Equal("BIDV", new BankAccount(Guid.NewGuid(), "Lương", 0m, "BIDV").DetailText);
        Assert.Equal("Hạn mức 5.000.000", new CreditAccount(Guid.NewGuid(), "Visa", 0m, 5_000_000m).DetailText);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_BlankName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => new CashAccount(Guid.NewGuid(), name, 0m));
    }

    [Fact]
    public void Constructor_NegativeOpeningBalanceForCash_Throws()
    {
        Assert.Throws<DomainException>(() => new CashAccount(Guid.NewGuid(), "Ví", -1m));
    }

    [Fact]
    public void Constructor_CreditLimitNotPositive_Throws()
    {
        Assert.Throws<DomainException>(() => new CreditAccount(Guid.NewGuid(), "Visa", 0m, creditLimit: 0m));
    }

    [Fact]
    public void Constructor_CreditDebtBeyondLimit_Throws()
    {
        Assert.Throws<DomainException>(() => new CreditAccount(Guid.NewGuid(), "Visa", -11m, creditLimit: 10m));
    }

    [Fact]
    public void Rename_TrimsAndRejectsBlank()
    {
        var account = new CashAccount(Guid.NewGuid(), "Ví", 0m);

        account.Rename("  Ví chính ");

        Assert.Equal("Ví chính", account.Name);
        Assert.Throws<DomainException>(() => account.Rename(" "));
    }
}
