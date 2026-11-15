using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

public class ManagementServiceTests
{
    private readonly ServiceTestContext _context = new();

    [Fact]
    public void AccountService_Create_StoresAccountOfRequestedKind()
    {
        Account card = _context.AccountService.Create(AccountKind.Credit, "Visa", 0m, creditLimit: 5_000_000m);

        Assert.IsType<CreditAccount>(card);
        Assert.Same(card, Assert.Single(_context.AccountService.GetAll()));
    }

    [Fact]
    public void AccountService_Create_InvalidData_ThrowsAndStoresNothing()
    {
        Assert.Throws<DomainException>(() => _context.AccountService.Create(AccountKind.Cash, "  ", 0m));

        Assert.Empty(_context.AccountService.GetAll());
    }

    [Fact]
    public void AccountService_Rename_ChangesName()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 0m);

        _context.AccountService.Rename(wallet.Id, "Ví chính");

        Assert.Equal("Ví chính", wallet.Name);
    }

    [Fact]
    public void AccountService_Delete_UnusedAccount_Removes()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 0m);

        _context.AccountService.Delete(wallet.Id);

        Assert.Empty(_context.AccountService.GetAll());
    }

    [Fact]
    public void AccountService_Delete_AccountWithTransactions_Throws()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 100_000m);
        Account bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 100_000m, bankName: "BIDV");
        _context.TransactionService.AddTransfer(ServiceTestContext.SomeDay, 50_000m, bank.Id, wallet.Id);

        Assert.Throws<DomainException>(() => _context.AccountService.Delete(wallet.Id));
        Assert.Throws<DomainException>(() => _context.AccountService.Delete(bank.Id));
    }

    [Fact]
    public void CategoryService_CreateDefaultsIfEmpty_SeedsOnlyOnce()
    {
        _context.CategoryService.CreateDefaultsIfEmpty();
        int count = _context.CategoryService.GetAll().Count;

        _context.CategoryService.CreateDefaultsIfEmpty();

        Assert.Equal(9, count);
        Assert.Equal(9, _context.CategoryService.GetAll().Count);
    }

    [Fact]
    public void CategoryService_Create_DuplicateName_Throws()
    {
        _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);

        Assert.Throws<DomainException>(() => _context.CategoryService.Create(" ăn uống ", CategoryKind.Expense));
    }

    [Fact]
    public void CategoryService_Delete_UsedByTransactionOrBudget_Throws()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 100_000m);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        Category transport = _context.CategoryService.Create("Đi lại", CategoryKind.Expense);
        Category unused = _context.CategoryService.Create("Giải trí", CategoryKind.Expense);
        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 10_000m, wallet.Id, food.Id);
        _context.BudgetService.Create(transport.Id, 2026, 10, 500_000m);

        Assert.Throws<DomainException>(() => _context.CategoryService.Delete(food.Id));
        Assert.Throws<DomainException>(() => _context.CategoryService.Delete(transport.Id));

        _context.CategoryService.Delete(unused.Id);
        Assert.Equal(2, _context.CategoryService.GetAll().Count);
    }

    [Fact]
    public void BudgetService_Create_DuplicateForSameMonth_Throws()
    {
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _context.BudgetService.Create(food.Id, 2026, 10, 1_000_000m);

        Assert.Throws<DomainException>(() => _context.BudgetService.Create(food.Id, 2026, 10, 2_000_000m));

        _context.BudgetService.Create(food.Id, 2026, 11, 2_000_000m);
        Assert.Equal(2, _context.Budgets.GetAll().Count);
    }

    [Fact]
    public void BudgetService_GetSummaries_ReportsSpentRemainingAndStatus()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 5_000_000m);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        Budget budget = _context.BudgetService.Create(food.Id, 2026, 10, 1_000_000m);
        _context.TransactionService.AddExpense(ServiceTestContext.SomeDay, 850_000m, wallet.Id, food.Id);

        BudgetSummary summary = Assert.Single(_context.BudgetService.GetSummaries(2026, 10));

        Assert.Same(budget, summary.Budget);
        Assert.Equal(850_000m, summary.Spent);
        Assert.Equal(150_000m, summary.Remaining);
        Assert.Equal(BudgetStatus.Warning, summary.Status);
        Assert.Empty(_context.BudgetService.GetSummaries(2026, 11));
    }

    [Fact]
    public void BudgetService_ChangeLimitAndDelete()
    {
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        Budget budget = _context.BudgetService.Create(food.Id, 2026, 10, 1_000_000m);

        _context.BudgetService.ChangeLimit(budget.Id, 3_000_000m);
        Assert.Equal(3_000_000m, budget.Limit);

        _context.BudgetService.Delete(budget.Id);
        Assert.Empty(_context.Budgets.GetAll());
    }
}
