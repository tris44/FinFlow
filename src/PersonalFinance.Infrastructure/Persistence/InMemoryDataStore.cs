using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Bộ kho dữ liệu nằm trong bộ nhớ: tắt chương trình là mất. Dùng để chạy thử giao diện khi máy
/// không có SQL Server (cấu hình "UseInMemoryDemo": true) và trong kiểm thử.
/// </summary>
public sealed class InMemoryDataStore : IDataStore
{
    public IRepository<Account> Accounts { get; } = new InMemoryRepository<Account>();

    public IRepository<Category> Categories { get; } = new InMemoryRepository<Category>();

    public IRepository<Transaction> Transactions { get; } = new InMemoryRepository<Transaction>();

    public IRepository<Budget> Budgets { get; } = new InMemoryRepository<Budget>();

    public IRepository<Holding> Holdings { get; } = new InMemoryRepository<Holding>();

    public IRepository<Trade> Trades { get; } = new InMemoryRepository<Trade>();

    public IRepository<Bill> Bills { get; } = new InMemoryRepository<Bill>();

    public IRepository<SavingsGoal> Goals { get; } = new InMemoryRepository<SavingsGoal>();

    public IRepository<CategoryRule> Rules { get; } = new InMemoryRepository<CategoryRule>();

    public IUserRepository Users { get; } = new InMemoryUserRepository();

    public IAuditLog AuditLog { get; } = new InMemoryAuditLog();

    public IUnitOfWork UnitOfWork { get; } = new InMemoryUnitOfWork();
}
