using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Cửa vào của tầng lưu trữ SQL Server. Bên ngoài (Program.cs) chỉ nhận về các interface
/// <see cref="IRepository{T}"/> và <see cref="IUnitOfWork"/>, không thấy bất kỳ chi tiết SQL nào.
/// </summary>
public sealed class SqlServerDataStore : IDataStore
{
    private SqlServerDataStore(SqlServerSession session)
    {
        var accounts = new SqlAccountRepository(session);
        var categories = new SqlCategoryRepository(session);
        var holdings = new SqlHoldingRepository(session);

        Accounts = accounts;
        Categories = categories;
        Transactions = new SqlTransactionRepository(session, accounts, categories);
        Budgets = new SqlBudgetRepository(session, categories);
        Holdings = holdings;
        Trades = new SqlTradeRepository(session, holdings, accounts);
        Bills = new SqlBillRepository(session, accounts, categories);
        Goals = new SqlGoalRepository(session);
        Rules = new SqlCategoryRuleRepository(session, categories);
        Users = new SqlUserRepository(session);
        AuditLog = new SqlAuditLog(session);
        UnitOfWork = new SqlUnitOfWork(session);
    }

    public IRepository<Account> Accounts { get; }

    public IRepository<Category> Categories { get; }

    public IRepository<Transaction> Transactions { get; }

    public IRepository<Budget> Budgets { get; }

    public IRepository<Holding> Holdings { get; }

    public IRepository<Trade> Trades { get; }

    public IRepository<Bill> Bills { get; }

    public IRepository<SavingsGoal> Goals { get; }

    public IRepository<CategoryRule> Rules { get; }

    public IUserRepository Users { get; }

    public IAuditLog AuditLog { get; }

    public IUnitOfWork UnitOfWork { get; }

    /// <summary>
    /// Mở một bộ kho mới trên CSDL đã sẵn sàng, không chạy script nào. Ứng dụng web gọi hàm này
    /// cho mỗi lượt yêu cầu, để hai người dùng cùng lúc không dùng chung một kết nối.
    /// </summary>
    public static SqlServerDataStore Connect(string connectionString)
    {
        return new SqlServerDataStore(new SqlServerSession(connectionString));
    }

    /// <summary>
    /// Chuẩn bị CSDL (tạo database, bảng, dữ liệu mẫu nếu cần) rồi trả về bộ kho dữ liệu.
    /// Ném <see cref="RepositoryException"/> nếu không kết nối được hoặc script lỗi.
    /// </summary>
    public static SqlServerDataStore Open(string connectionString, string scriptsDirectory, bool seedSampleData)
    {
        DatabaseInitializer.EnsureReady(connectionString, scriptsDirectory, seedSampleData);
        return new SqlServerDataStore(new SqlServerSession(connectionString));
    }
}
