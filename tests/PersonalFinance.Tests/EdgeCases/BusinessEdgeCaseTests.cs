using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.EdgeCases;

/// <summary>Các trường hợp biên của nghiệp vụ mà người chấm hay thử.</summary>
public class BusinessEdgeCaseTests
{
    private readonly ServiceTestContext _context = new();

    [Fact]
    public void MoneyUsesDecimal_SoSmallAmountsAddUpExactly()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 0m);

        wallet.Deposit(0.1m);
        wallet.Deposit(0.2m);

        // Với kiểu double, 0.1 + 0.2 không bằng 0.3; với decimal thì bằng.
        Assert.Equal(0.3m, wallet.Balance);
    }

    [Fact]
    public void VeryLargeAmounts_AreHandledWithoutOverflow()
    {
        var bank = new BankAccount(Guid.NewGuid(), "Lớn", 900_000_000_000_000m, "BIDV");

        bank.Deposit(900_000_000_000_000m);

        Assert.Equal(1_800_000_000_000_000m, bank.Balance);
    }

    [Fact]
    public void DeletingIncomeWhoseMoneyWasAlreadySpent_IsRejectedAndKeepsEverything()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 0m);
        Category salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        Transaction income = _context.TransactionService.AddIncome(
            ServiceTestContext.SomeDay, 1_000_000m, wallet.Id, salary.Id);
        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 800_000m, wallet.Id, food.Id);

        // Xoá khoản thu sẽ phải rút lại 1.000.000 nhưng ví chỉ còn 200.000.
        Assert.Throws<DomainException>(() => _context.TransactionService.Delete(income.Id));

        Assert.Equal(200_000m, wallet.Balance);
        Assert.Equal(2, _context.Transactions.GetAll().Count);
    }

    [Fact]
    public void SameExpenseEnteredTwice_IsRecordedTwice()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 100_000m);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);

        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 30_000m, wallet.Id, food.Id);
        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 30_000m, wallet.Id, food.Id);

        Assert.Equal(40_000m, wallet.Balance);
        Assert.Equal(2, _context.Transactions.GetAll().Count);
    }

    [Fact]
    public void SpendingExactlyTheCreditLimit_IsAllowed_OneMoreIsNot()
    {
        Account card = _context.AccountService.Create(AccountKind.Credit, "Visa", 0m, creditLimit: 1_000_000m);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);

        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 1_000_000m, card.Id, food.Id);

        Assert.Equal(-1_000_000m, card.Balance);
        Assert.Throws<DomainException>(
            () => _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 1m, card.Id, food.Id));
    }

    [Fact]
    public void AverageCostWithNonTerminatingDecimal_KeepsQuantityExact()
    {
        var holding = new Holding(Guid.NewGuid(), new Fund("VFM", "Quỹ VFM", 300m));
        holding.Buy(new DateOnly(2026, 1, 10), 1m, 100m);
        holding.Buy(new DateOnly(2026, 2, 10), 2m, 200m);
        var strategy = new AverageCostStrategy();

        // Giá bình quân là 500/3, một số thập phân vô hạn.
        holding.Sell(new DateOnly(2026, 3, 10), 1m, 300m, strategy);
        Assert.Equal(2m, holding.Quantity);

        holding.Sell(new DateOnly(2026, 3, 11), 2m, 300m, strategy);
        Assert.Equal(0m, holding.Quantity);
        Assert.Empty(holding.Lots);
    }

    [Fact]
    public void NamesWithOnlySpaces_AreRejectedEverywhere()
    {
        Assert.Throws<DomainException>(() => _context.AccountService.Create(AccountKind.Cash, "   ", 0m));
        Assert.Throws<DomainException>(() => _context.CategoryService.Create("   ", CategoryKind.Expense));
        Assert.Throws<DomainException>(
            () => _context.PortfolioService.AddAsset(AssetKind.Stock, "   ", "Tên", 1m));
    }

    [Fact]
    public void UnknownIds_AreRejectedWithBusinessError_NotCrash()
    {
        Assert.Throws<DomainException>(() => _context.AccountService.Delete(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => _context.TransactionService.Delete(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => _context.BudgetService.ChangeLimit(Guid.NewGuid(), 1m));
        Assert.Throws<DomainException>(() => _context.PortfolioService.UpdatePrice(Guid.NewGuid(), 1m));
    }
}
