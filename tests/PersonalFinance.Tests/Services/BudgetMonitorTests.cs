using PersonalFinance.Domain.Entities;
using PersonalFinance.Services.Alerts;

namespace PersonalFinance.Tests.Services;

public class BudgetMonitorTests
{
    private readonly ServiceTestContext _context = new();
    private readonly RecordingObserver _observer = new();
    private readonly Account _wallet;
    private readonly Category _food;
    private readonly Category _transport;
    private readonly Budget _foodBudget;

    public BudgetMonitorTests()
    {
        _wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 10_000_000m);
        _food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _transport = _context.CategoryService.Create("Đi lại", CategoryKind.Expense);
        _foodBudget = _context.BudgetService.Create(_food.Id, 2026, 10, limit: 1_000_000m);
        _context.BudgetMonitor.Subscribe(_observer);
    }

    private void Spend(decimal amount, Category category, int day = 15, int month = 10)
    {
        _context.TransactionService.AddExpense(new DateOnly(2026, month, day), amount, _wallet.Id, category.Id);
    }

    [Fact]
    public void ExpenseBelowThreshold_SendsNoAlert()
    {
        Spend(700_000m, _food);

        Assert.Empty(_observer.Alerts);
    }

    [Fact]
    public void ExpenseReachingThreshold_SendsWarning()
    {
        Spend(700_000m, _food);
        Spend(100_000m, _food);

        BudgetAlert alert = Assert.Single(_observer.Alerts);
        Assert.Equal(BudgetStatus.Warning, alert.Status);
        Assert.Equal(800_000m, alert.Spent);
        Assert.Same(_foodBudget, alert.Budget);
    }

    [Fact]
    public void ExpenseBeyondLimit_SendsExceeded()
    {
        Spend(1_200_000m, _food);

        BudgetAlert alert = Assert.Single(_observer.Alerts);
        Assert.Equal(BudgetStatus.Exceeded, alert.Status);
    }

    [Fact]
    public void ExpenseInOtherCategoryOrMonth_SendsNoAlert()
    {
        Spend(5_000_000m, _transport);
        Spend(5_000_000m, _food, month: 9);

        Assert.Empty(_observer.Alerts);
    }

    [Fact]
    public void IncomeAndTransfer_SendNoAlert()
    {
        Category salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
        Account bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 0m, bankName: "BIDV");

        _context.TransactionService.AddIncome(ServiceTestContext.SomeDay, 9_000_000m, bank.Id, salary.Id);
        _context.TransactionService.AddTransfer(ServiceTestContext.SomeDay, 2_000_000m, _wallet.Id, bank.Id);

        Assert.Empty(_observer.Alerts);
    }

    [Fact]
    public void EveryObserverIsNotified()
    {
        var second = new RecordingObserver();
        _context.BudgetMonitor.Subscribe(second);

        Spend(900_000m, _food);

        Assert.Single(_observer.Alerts);
        Assert.Single(second.Alerts);
    }

    [Fact]
    public void UnsubscribedObserver_IsNoLongerNotified()
    {
        _context.BudgetMonitor.Unsubscribe(_observer);

        Spend(900_000m, _food);

        Assert.Empty(_observer.Alerts);
    }

    [Fact]
    public void SubscribingTwice_NotifiesOnlyOnce()
    {
        _context.BudgetMonitor.Subscribe(_observer);

        Spend(900_000m, _food);

        Assert.Single(_observer.Alerts);
    }
}
