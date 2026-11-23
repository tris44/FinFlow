using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Bản dùng cho kiểm thử cùng <see cref="InMemoryRepository{T}"/>: chỉ chạy công việc, không có CSDL để huỷ.
/// </summary>
public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public void Execute(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        work();
    }
}
