using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Cài đặt <see cref="IUnitOfWork"/> bằng giao dịch của SQL Server.</summary>
internal sealed class SqlUnitOfWork : IUnitOfWork
{
    private readonly SqlServerSession _session;

    public SqlUnitOfWork(SqlServerSession session)
    {
        _session = session;
    }

    public void Execute(Action work)
    {
        _session.InTransaction(work);
    }
}
