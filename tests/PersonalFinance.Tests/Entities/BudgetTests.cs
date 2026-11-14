using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Entities;

public class BudgetTests
{
    private readonly Category _food = new(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
    private readonly Category _transport = new(Guid.NewGuid(), "Đi lại", CategoryKind.Expense);
    private readonly Category _salary = new(Guid.NewGuid(), "Lương", CategoryKind.Income);

    private Budget CreateFoodBudget(decimal limit = 1_000_000m)
    {
        return new Budget(Guid.NewGuid(), _food, 2026, 10, limit, warningThreshold: 0.8m);
    }

    [Theory]
    [InlineData(0, BudgetStatus.Ok)]
    [InlineData(799_999, BudgetStatus.Ok)]
    [InlineData(800_000, BudgetStatus.Warning)]
    [InlineData(1_000_000, BudgetStatus.Warning)]
    [InlineData(1_000_001, BudgetStatus.Exceeded)]
    public void Evaluate_ReturnsStatusByAmountSpent(int spent, BudgetStatus expected)
    {
        Budget budget = CreateFoodBudget();

        Assert.Equal(expected, budget.Evaluate(spent));
    }

    [Fact]
    public void CalculateSpent_CountsOnlyExpensesOfSameCategoryAndMonth()
    {
        Budget budget = CreateFoodBudget();
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 10_000_000m);
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 10_000_000m, "BIDV");
        Transaction[] transactions =
        [
            new ExpenseTransaction(Guid.NewGuid(), new DateOnly(2026, 10, 1), 200_000m, wallet, _food),
            new ExpenseTransaction(Guid.NewGuid(), new DateOnly(2026, 10, 31), 300_000m, bank, _food),
            new ExpenseTransaction(Guid.NewGuid(), new DateOnly(2026, 9, 30), 999_000m, wallet, _food),
            new ExpenseTransaction(Guid.NewGuid(), new DateOnly(2026, 10, 5), 999_000m, wallet, _transport),
            new IncomeTransaction(Guid.NewGuid(), new DateOnly(2026, 10, 5), 999_000m, wallet, _salary),
            new TransferTransaction(Guid.NewGuid(), new DateOnly(2026, 10, 5), 999_000m, bank, wallet),
        ];

        Assert.Equal(500_000m, budget.CalculateSpent(transactions));
        Assert.Equal(BudgetStatus.Ok, budget.Evaluate(transactions));
    }

    [Fact]
    public void ChangeLimit_UpdatesLimitAndRejectsNonPositive()
    {
        Budget budget = CreateFoodBudget();

        budget.ChangeLimit(2_000_000m);

        Assert.Equal(2_000_000m, budget.Limit);
        Assert.Throws<DomainException>(() => budget.ChangeLimit(0m));
    }

    [Fact]
    public void Constructor_IncomeCategory_Throws()
    {
        Assert.Throws<DomainException>(() => new Budget(Guid.NewGuid(), _salary, 2026, 10, 1_000_000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void Constructor_InvalidMonth_Throws(int month)
    {
        Assert.Throws<DomainException>(() => new Budget(Guid.NewGuid(), _food, 2026, month, 1_000_000m));
    }

    [Fact]
    public void Constructor_NonPositiveLimit_Throws()
    {
        Assert.Throws<DomainException>(() => new Budget(Guid.NewGuid(), _food, 2026, 10, 0m));
    }

    [Fact]
    public void Constructor_ThresholdOutOfRange_Throws()
    {
        Assert.Throws<DomainException>(() => new Budget(Guid.NewGuid(), _food, 2026, 10, 1_000_000m, 1.5m));
    }
}
