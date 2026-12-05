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
/// Bộ kho dữ liệu đầy đủ của chương trình. Có hai cách cài đặt:
/// <see cref="SqlServer.SqlServerDataStore"/> (dùng thật) và <see cref="InMemoryDataStore"/> (chạy thử, kiểm thử).
/// Phần lắp ráp (Program.cs) chỉ làm việc với interface này.
/// </summary>
public interface IDataStore
{
    IRepository<Account> Accounts { get; }

    IRepository<Category> Categories { get; }

    IRepository<Transaction> Transactions { get; }

    IRepository<Budget> Budgets { get; }

    IRepository<Holding> Holdings { get; }

    IRepository<Trade> Trades { get; }

    IRepository<Bill> Bills { get; }

    IRepository<SavingsGoal> Goals { get; }

    /// <summary>Quy tắc tự phân loại (từ khóa → hạng mục).</summary>
    IRepository<CategoryRule> Rules { get; }

    IUserRepository Users { get; }

    IAuditLog AuditLog { get; }

    IUnitOfWork UnitOfWork { get; }
}
