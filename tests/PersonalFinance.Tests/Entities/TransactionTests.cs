using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Entities;

public class TransactionTests
{
    private static readonly DateOnly SomeDay = new(2026, 10, 15);

    private readonly Category _salary = new(Guid.NewGuid(), "Lương", CategoryKind.Income);
    private readonly Category _food = new(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);

    [Fact]
    public void Income_Apply_IncreasesBalance()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);
        var income = new IncomeTransaction(Guid.NewGuid(), SomeDay, 50_000m, wallet, _salary);

        income.Apply();

        Assert.Equal(150_000m, wallet.Balance);
    }

    [Fact]
    public void Expense_Apply_DecreasesBalance()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);
        var expense = new ExpenseTransaction(Guid.NewGuid(), SomeDay, 30_000m, wallet, _food, "  bún chả ");

        expense.Apply();

        Assert.Equal(70_000m, wallet.Balance);
        Assert.Equal("bún chả", expense.Note);
    }

    [Fact]
    public void Expense_Apply_WhenInsufficient_ThrowsAndKeepsBalance()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 500_000m);
        var expense = new ExpenseTransaction(Guid.NewGuid(), SomeDay, 800_000m, wallet, _food);

        Assert.Throws<DomainException>(() => expense.Apply());
        Assert.Equal(500_000m, wallet.Balance);
    }

    [Fact]
    public void Expense_Apply_OnCreditAccount_MayGoNegativeWithinLimit()
    {
        var card = new CreditAccount(Guid.NewGuid(), "Visa", 0m, creditLimit: 1_000_000m);
        var expense = new ExpenseTransaction(Guid.NewGuid(), SomeDay, 800_000m, card, _food);

        expense.Apply();

        Assert.Equal(-800_000m, card.Balance);
    }

    [Fact]
    public void Transfer_Apply_MovesMoneyBetweenAccounts()
    {
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 1_000_000m, "Vietcombank");
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 0m);
        var transfer = new TransferTransaction(Guid.NewGuid(), SomeDay, 400_000m, bank, wallet);

        transfer.Apply();

        Assert.Equal(600_000m, bank.Balance);
        Assert.Equal(400_000m, wallet.Balance);
    }

    [Fact]
    public void Transfer_Apply_WhenSourceInsufficient_ChangesNeitherAccount()
    {
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 100_000m, "Vietcombank");
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 0m);
        var transfer = new TransferTransaction(Guid.NewGuid(), SomeDay, 400_000m, bank, wallet);

        Assert.Throws<DomainException>(() => transfer.Apply());
        Assert.Equal(100_000m, bank.Balance);
        Assert.Equal(0m, wallet.Balance);
    }

    [Fact]
    public void Transfer_ToSameAccount_Throws()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(
            () => new TransferTransaction(Guid.NewGuid(), SomeDay, 10_000m, wallet, wallet));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void Constructor_NonPositiveAmount_Throws(int amount)
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(
            () => new ExpenseTransaction(Guid.NewGuid(), SomeDay, amount, wallet, _food));
    }



    [Fact]
    public void Constructor_CategoryOfWrongKind_Throws()
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 100_000m);

        Assert.Throws<DomainException>(
            () => new ExpenseTransaction(Guid.NewGuid(), SomeDay, 10_000m, wallet, _salary));
        Assert.Throws<DomainException>(
            () => new IncomeTransaction(Guid.NewGuid(), SomeDay, 10_000m, wallet, _food));
    }

    [Fact]
    public void PolymorphicMembers_DescribeEachKindWithoutTypeChecks()
    {
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 1_000_000m, "Vietcombank");
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 200_000m);
        Transaction income = new IncomeTransaction(Guid.NewGuid(), SomeDay, 300_000m, bank, _salary);
        Transaction expense = new ExpenseTransaction(Guid.NewGuid(), SomeDay, 50_000m, wallet, _food);
        Transaction transfer = new TransferTransaction(Guid.NewGuid(), SomeDay, 400_000m, bank, wallet);

        Assert.Equal((300_000m, 0m), (income.IncomeAmount, income.ExpenseAmount));
        Assert.Equal((0m, 50_000m), (expense.IncomeAmount, expense.ExpenseAmount));
        Assert.Equal((0m, 0m), (transfer.IncomeAmount, transfer.ExpenseAmount));

        Assert.Same(bank, income.MainAccount);
        Assert.Same(bank, transfer.MainAccount);
        Assert.Equal("Ăn uống", expense.CounterpartyName);
        Assert.Equal("Ví", transfer.CounterpartyName);
        Assert.Same(_food, expense.Category);
        Assert.Null(transfer.Category);
        Assert.Same(wallet, transfer.DestinationAccount);
        Assert.Null(expense.DestinationAccount);
    }

    [Fact]
    public void Revert_UndoesWhatApplyDid()
    {
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 1_000_000m, "Vietcombank");
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 200_000m);
        Transaction[] transactions =
        [
            new IncomeTransaction(Guid.NewGuid(), SomeDay, 300_000m, bank, _salary),
            new ExpenseTransaction(Guid.NewGuid(), SomeDay, 50_000m, wallet, _food),
            new TransferTransaction(Guid.NewGuid(), SomeDay, 400_000m, bank, wallet),
        ];

        foreach (Transaction transaction in transactions)
        {
            transaction.Apply();
        }

        Assert.Equal(900_000m, bank.Balance);
        Assert.Equal(550_000m, wallet.Balance);

        foreach (Transaction transaction in transactions.Reverse())
        {
            transaction.Revert();
        }

        Assert.Equal(1_000_000m, bank.Balance);
        Assert.Equal(200_000m, wallet.Balance);
    }
}
