using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services.Auditing;

/// <summary>
/// Mẫu Decorator (GoF): "bọc" một kho dữ liệu có sẵn để thêm việc ghi nhật ký,
/// mà KHÔNG sửa kho đó và KHÔNG sửa Service nào.
/// Lớp này cũng là một IRepository&lt;T&gt;, nên Service nhận nó y như kho thật, không biết mình đang bị bọc.
/// Việc đọc (GetAll, FindById) chuyển thẳng cho kho bên trong; việc ghi thì chuyển tiếp rồi ghi thêm một dòng nhật ký.
/// </summary>
public sealed class AuditingRepository<T> : IRepository<T>
    where T : class, IEntity
{
    private readonly IRepository<T> _inner;
    private readonly IAuditLog _log;
    private readonly UserSession _session;
    private readonly IClock _clock;
    private readonly string _entityType;
    private readonly Func<T, string> _describe;

    /// <param name="inner">Kho thật được bọc.</param>
    /// <param name="entityType">Tên loại đối tượng hiển thị trong nhật ký, ví dụ "Tài khoản".</param>
    /// <param name="describe">Cách mô tả ngắn một đối tượng, ví dụ "Ví tiền mặt, số dư 3.910.000".</param>
    public AuditingRepository(
        IRepository<T> inner, IAuditLog log, UserSession session, IClock clock, string entityType, Func<T, string> describe)
    {
        _inner = inner;
        _log = log;
        _session = session;
        _clock = clock;
        _entityType = entityType;
        _describe = describe;
    }

    public IReadOnlyList<T> GetAll()
    {
        return _inner.GetAll();
    }

    public T? FindById(Guid id)
    {
        return _inner.FindById(id);
    }

    public void Add(T item)
    {
        _inner.Add(item);
        Write(AuditAction.Add, item.Id, _describe(item));
    }

    public void Update(T item)
    {
        _inner.Update(item);
        Write(AuditAction.Update, item.Id, _describe(item));
    }

    public void Remove(Guid id)
    {
        // Mô tả phải lấy TRƯỚC khi xoá, vì xoá xong thì không còn gì để mô tả.
        T? existing = _inner.FindById(id);
        string description = existing is null ? "(không còn tồn tại)" : _describe(existing);
        _inner.Remove(id);
        Write(AuditAction.Remove, id, description);
    }

    private void Write(AuditAction action, Guid entityId, string description)
    {
        // Ghi sau khi kho bên trong thành công: kho ném lỗi thì không có dòng nhật ký "ảo".
        // Khi chạy trong Unit of Work, dòng nhật ký nằm cùng giao dịch CSDL nên cũng bị hủy theo nếu có lỗi.
        string username = _session.CurrentUser?.Username ?? "hệ thống";
        if (description.Length > AuditEntry.MaxDescriptionLength)
        {
            description = description[..AuditEntry.MaxDescriptionLength];
        }

        _log.Write(new AuditEntry(_clock.Now, username, action, _entityType, entityId, description));
    }
}
