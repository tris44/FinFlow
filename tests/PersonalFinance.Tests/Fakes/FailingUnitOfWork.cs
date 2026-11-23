using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Tests.Fakes;

/// <summary>
/// Unit of Work giả: giả lập CSDL hỏng đúng lúc lưu. Không chạy công việc nào và ném lỗi lưu trữ,
/// giống như SQL Server đã rollback toàn bộ.
/// </summary>
internal sealed class FailingUnitOfWork : IUnitOfWork
{
    public int Attempts { get; private set; }

    public void Execute(Action work)
    {
        Attempts++;
        throw new RepositoryException("Giả lập: mất kết nối CSDL giữa chừng.");
    }
}
