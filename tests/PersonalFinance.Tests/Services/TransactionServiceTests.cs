using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Tests.Fakes;

namespace PersonalFinance.Tests.Services;

public class TransactionServiceTests
{
    private readonly ServiceTestContext _context = new();
    private readonly Account _wallet;
    private readonly Account _bank;
    private readonly Category _food;
    private readonly Category _salary;

    public TransactionServiceTests()
    {
        _wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 500_000m);
        _bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 2_000_000m, bankName: "BIDV");
        _food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
    }

    [Fact]
    public void AddExpense_UpdatesBalanceAndStoresTransaction()
    {
        Transaction transaction = _context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 120_000m, _wallet.Id, _food.Id, "bún chả");

        Assert.Equal(380_000m, _wallet.Balance);
        Assert.Same(transaction, Assert.Single(_context.Transactions.GetAll()));
        Assert.IsType<ExpenseTransaction>(transaction);
    }

    [Fact]
    public void AddExpense_WhenInsufficient_ThrowsAndStoresNothing()
    {
        Assert.Throws<DomainException>(() => _context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 800_000m, _wallet.Id, _food.Id));

        Assert.Equal(500_000m, _wallet.Balance);
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void AddIncome_IncreasesBalance()
    {
        _context.TransactionService.AddIncome(ServiceTestContext.SomeDay, 1_000_000m, _bank.Id, _salary.Id);

        Assert.Equal(3_000_000m, _bank.Balance);
    }

    [Fact]
    public void AddTransfer_MovesMoneyBetweenAccounts()
    {
        _context.TransactionService.AddTransfer(ServiceTestContext.SomeDay, 300_000m, _bank.Id, _wallet.Id);

        Assert.Equal(1_700_000m, _bank.Balance);
        Assert.Equal(800_000m, _wallet.Balance);
    }

    [Fact]
    public void AddExpense_UnknownAccount_Throws()
    {
        Assert.Throws<EntityNotFoundException>(() => _context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 10_000m, Guid.NewGuid(), _food.Id));
    }

    [Fact]
    public void AddExpense_DatedToday_IsAllowed()
    {
        _context.TransactionService.AddExpense(ServiceTestContext.Today, 10_000m, _wallet.Id, _food.Id);

        Assert.Equal(490_000m, _wallet.Balance);
    }

    [Fact]
    public void AddExpense_DatedTomorrow_ThrowsAndStoresNothing()
    {
        DateOnly tomorrow = ServiceTestContext.Today.AddDays(1);

        Assert.Throws<DomainException>(() => _context.TransactionService.AddExpense(
            tomorrow, 10_000m, _wallet.Id, _food.Id));

        Assert.Equal(500_000m, _wallet.Balance);
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void FutureCheck_FollowsTheClock_NotTheMachineDate()
    {
        DateOnly farFuture = new(2030, 1, 1);
        _context.Clock.Today = farFuture;

        _context.TransactionService.AddIncome(farFuture, 1_000m, _bank.Id, _salary.Id);

        Assert.Equal(2_001_000m, _bank.Balance);
    }

    [Fact]
    public void AddExpense_WhenSavingFails_ReportsErrorAndSendsNoBudgetAlert()
    {
        // Arrange: một bộ service mà CSDL hỏng đúng lúc lưu.
        var failing = new FailingUnitOfWork();
        var context = new ServiceTestContext(failing);
        Account wallet = context.AccountService.Create(AccountKind.Cash, "Ví", 500_000m);
        Category food = context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        context.BudgetService.Create(food.Id, 2026, 10, limit: 100_000m);
        var observer = new RecordingObserver();
        context.BudgetMonitor.Subscribe(observer);

        // Act + Assert: lỗi lưu được báo lên, không có gì được ghi và không phát cảnh báo ngân sách.
        Assert.Throws<RepositoryException>(() => context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 200_000m, wallet.Id, food.Id));

        Assert.Equal(1, failing.Attempts);
        Assert.Empty(context.Transactions.GetAll());
        Assert.Empty(observer.Alerts);
    }

    [Fact]
    public void Delete_RevertsBalanceAndRemovesTransaction()
    {
        Transaction transaction = _context.TransactionService.AddTransfer(
            ServiceTestContext.SomeDay, 300_000m, _bank.Id, _wallet.Id);

        _context.TransactionService.Delete(transaction.Id);

        Assert.Equal(2_000_000m, _bank.Balance);
        Assert.Equal(500_000m, _wallet.Balance);
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void GetAll_ReturnsNewestFirst()
    {
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 1), 10_000m, _wallet.Id, _food.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 20), 20_000m, _wallet.Id, _food.Id);

        IReadOnlyList<Transaction> transactions = _context.TransactionService.GetAll();

        Assert.Equal(new DateOnly(2026, 10, 20), transactions[0].Date);
        Assert.Equal(new DateOnly(2026, 10, 1), transactions[1].Date);
    }
}
