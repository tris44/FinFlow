using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Infrastructure.Persistence.Json;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Mở bộ kho JSON trong một thư mục dữ liệu, mỗi loại đối tượng một file.
/// Bên ngoài chỉ nhận về các <see cref="IRepository{T}"/>, không thấy chi tiết JSON.
/// </summary>
public sealed class JsonDataStore
{
    private JsonDataStore(
        IRepository<Account> accounts,
        IRepository<Category> categories,
        IRepository<Transaction> transactions,
        IRepository<Budget> budgets,
        IRepository<Holding> holdings,
        IRepository<Trade> trades)
    {
        Accounts = accounts;
        Categories = categories;
        Transactions = transactions;
        Budgets = budgets;
        Holdings = holdings;
        Trades = trades;
    }

    public IRepository<Account> Accounts { get; }

    public IRepository<Category> Categories { get; }

    public IRepository<Transaction> Transactions { get; }

    public IRepository<Budget> Budgets { get; }

    public IRepository<Holding> Holdings { get; }

    public IRepository<Trade> Trades { get; }

    /// <summary>
    /// Đọc dữ liệu từ <paramref name="dataDirectory"/> (tạo thư mục nếu chưa có).
    /// Ném <see cref="RepositoryException"/> nếu có file hỏng.
    /// </summary>
    public static JsonDataStore Open(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

        try
        {
            Directory.CreateDirectory(dataDirectory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new RepositoryException($"Không tạo được thư mục dữ liệu '{dataDirectory}': {ex.Message}", ex);
        }

        // Thứ tự quan trọng: tài khoản và danh mục phải có trước,
        // vì giao dịch và ngân sách tham chiếu tới chúng.
        var accounts = new JsonRepository<Account, AccountRecord>(
            Path.Combine(dataDirectory, "accounts.json"), new AccountMapper());

        var categories = new JsonRepository<Category, CategoryRecord>(
            Path.Combine(dataDirectory, "categories.json"), new CategoryMapper());

        var transactions = new JsonRepository<Transaction, TransactionRecord>(
            Path.Combine(dataDirectory, "transactions.json"), new TransactionMapper(accounts, categories));

        var budgets = new JsonRepository<Budget, BudgetRecord>(
            Path.Combine(dataDirectory, "budgets.json"), new BudgetMapper(categories));

        var holdings = new JsonRepository<Holding, HoldingRecord>(
            Path.Combine(dataDirectory, "holdings.json"), new HoldingMapper());

        var trades = new JsonRepository<Trade, TradeRecord>(
            Path.Combine(dataDirectory, "trades.json"), new TradeMapper(holdings, accounts));

        return new JsonDataStore(accounts, categories, transactions, budgets, holdings, trades);
    }
}
