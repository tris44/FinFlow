using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Tests.Persistence;

public class JsonDataStoreTests : IDisposable
{
    private static readonly DateOnly SomeDay = new(2026, 10, 15);

    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "PersonalFinanceTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Open_OnEmptyDirectory_CreatesItAndReturnsEmptyRepositories()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);

        Assert.True(Directory.Exists(_directory));
        Assert.Empty(store.Accounts.GetAll());
        Assert.Empty(store.Categories.GetAll());
        Assert.Empty(store.Transactions.GetAll());
        Assert.Empty(store.Budgets.GetAll());
        Assert.Empty(store.Holdings.GetAll());
        Assert.Empty(store.Trades.GetAll());
    }

    [Fact]
    public void Reopen_RestoresEveryAccountKindWithItsOwnData()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        store.Accounts.Add(new CashAccount(Guid.NewGuid(), "Ví", 150_000m));
        store.Accounts.Add(new BankAccount(Guid.NewGuid(), "Lương", 2_000_000m, "Vietcombank"));
        store.Accounts.Add(new CreditAccount(Guid.NewGuid(), "Visa", -300_000m, creditLimit: 10_000_000m));

        IReadOnlyList<Account> reloaded = JsonDataStore.Open(_directory).Accounts.GetAll();

        Assert.Equal(3, reloaded.Count);

        var cash = Assert.IsType<CashAccount>(reloaded[0]);
        Assert.Equal("Ví", cash.Name);
        Assert.Equal(150_000m, cash.Balance);

        var bank = Assert.IsType<BankAccount>(reloaded[1]);
        Assert.Equal("Vietcombank", bank.BankName);
        Assert.Equal(2_000_000m, bank.Balance);

        var credit = Assert.IsType<CreditAccount>(reloaded[2]);
        Assert.Equal(10_000_000m, credit.CreditLimit);
        Assert.Equal(-300_000m, credit.Balance);
    }

    [Fact]
    public void Reopen_RestoresTransactionsLinkedToTheSameAccountObjects()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 500_000m);
        var bank = new BankAccount(Guid.NewGuid(), "Lương", 1_000_000m, "BIDV");
        var salary = new Category(Guid.NewGuid(), "Lương", CategoryKind.Income);
        var food = new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
        store.Accounts.Add(wallet);
        store.Accounts.Add(bank);
        store.Categories.Add(salary);
        store.Categories.Add(food);
        store.Transactions.Add(new IncomeTransaction(Guid.NewGuid(), SomeDay, 300_000m, bank, salary, "thưởng"));
        store.Transactions.Add(new ExpenseTransaction(Guid.NewGuid(), SomeDay, 40_000m, wallet, food));
        store.Transactions.Add(new TransferTransaction(Guid.NewGuid(), SomeDay, 200_000m, bank, wallet));
        store.Budgets.Add(new Budget(Guid.NewGuid(), food, 2026, 10, 1_500_000m, 0.75m));

        JsonDataStore reopened = JsonDataStore.Open(_directory);
        IReadOnlyList<Transaction> transactions = reopened.Transactions.GetAll();

        Assert.Equal(3, transactions.Count);

        var income = Assert.IsType<IncomeTransaction>(transactions[0]);
        Assert.Equal(300_000m, income.Amount);
        Assert.Equal(SomeDay, income.Date);
        Assert.Equal("thưởng", income.Note);
        Assert.Same(reopened.Accounts.FindById(bank.Id), income.Account);
        Assert.Same(reopened.Categories.FindById(salary.Id), income.Category);

        var expense = Assert.IsType<ExpenseTransaction>(transactions[1]);
        Assert.Same(reopened.Accounts.FindById(wallet.Id), expense.Account);

        var transfer = Assert.IsType<TransferTransaction>(transactions[2]);
        Assert.Same(reopened.Accounts.FindById(bank.Id), transfer.FromAccount);
        Assert.Same(reopened.Accounts.FindById(wallet.Id), transfer.ToAccount);

        Budget budget = Assert.Single(reopened.Budgets.GetAll());
        Assert.Equal(1_500_000m, budget.Limit);
        Assert.Equal(0.75m, budget.WarningThreshold);
        Assert.Same(reopened.Categories.FindById(food.Id), budget.Category);
    }

    [Fact]
    public void Reopen_DoesNotApplyTransactionsAgain()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 500_000m);
        var food = new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
        store.Accounts.Add(wallet);
        store.Categories.Add(food);
        var expense = new ExpenseTransaction(Guid.NewGuid(), SomeDay, 40_000m, wallet, food);
        expense.Apply();
        store.Transactions.Add(expense);
        store.Accounts.Update(wallet);

        Account reloaded = JsonDataStore.Open(_directory).Accounts.FindById(wallet.Id)!;

        Assert.Equal(460_000m, reloaded.Balance);
    }

    [Fact]
    public void Reopen_RestoresHoldingsWithLotsAndTradesLinkedToThem()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        var bank = new BankAccount(Guid.NewGuid(), "Đầu tư", 5_000_000m, "BIDV");
        var holding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 30_000m));
        holding.Buy(new DateOnly(2026, 1, 10), 100m, 10_000m);
        holding.Buy(new DateOnly(2026, 2, 10), 100m, 20_000m);
        decimal profit = holding.Sell(new DateOnly(2026, 3, 10), 50m, 30_000m, new FifoCostStrategy());
        store.Accounts.Add(bank);
        store.Holdings.Add(holding);
        store.Trades.Add(new Trade(
            Guid.NewGuid(), new DateOnly(2026, 3, 10), TradeSide.Sell, holding, bank, 50m, 30_000m, profit));

        JsonDataStore reopened = JsonDataStore.Open(_directory);
        Holding reloaded = Assert.Single(reopened.Holdings.GetAll());
        Trade trade = Assert.Single(reopened.Trades.GetAll());

        Assert.IsType<Stock>(reloaded.Asset);
        Assert.Equal("FPT", reloaded.Asset.Symbol);
        Assert.Equal(30_000m, reloaded.Asset.CurrentPrice);
        Assert.Equal(2, reloaded.Lots.Count);
        Assert.Equal(150m, reloaded.Quantity);
        Assert.Equal(2_500_000m, reloaded.CostBasis);
        Assert.Equal(TradeSide.Sell, trade.Side);
        Assert.Equal(1_000_000m, trade.RealizedProfit);
        Assert.Same(reloaded, trade.Holding);
        Assert.Same(reopened.Accounts.FindById(bank.Id), trade.Account);
    }

    [Fact]
    public void Remove_IsPersisted()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 0m);
        store.Accounts.Add(wallet);

        store.Accounts.Remove(wallet.Id);

        Assert.Empty(JsonDataStore.Open(_directory).Accounts.GetAll());
    }

    [Fact]
    public void Save_WritesReadableVietnameseAndLeavesNoTempFile()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        store.Categories.Add(new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense));

        string json = File.ReadAllText(Path.Combine(_directory, "categories.json"));

        Assert.Contains("Ăn uống", json);
        Assert.Contains("\"Expense\"", json);
        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public void Open_WhenFileIsNotValidJson_ThrowsRepositoryException()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "accounts.json"), "[ { \"Id\": ");

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }

    [Fact]
    public void Open_WhenDataBreaksBusinessRule_ThrowsRepositoryException()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            Path.Combine(_directory, "accounts.json"),
            $$"""[ { "Id": "{{Guid.NewGuid()}}", "Kind": "Cash", "Name": "Ví", "Balance": -5 } ]""");

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }

    [Fact]
    public void Open_WhenTransactionPointsToMissingAccount_ThrowsRepositoryException()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);
        var wallet = new CashAccount(Guid.NewGuid(), "Ví", 500_000m);
        var food = new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
        store.Accounts.Add(wallet);
        store.Categories.Add(food);
        store.Transactions.Add(new ExpenseTransaction(Guid.NewGuid(), SomeDay, 40_000m, wallet, food));
        store.Accounts.Remove(wallet.Id);

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }
}
