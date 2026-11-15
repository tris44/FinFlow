using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Kho chỉ giữ dữ liệu trong bộ nhớ, tắt chương trình là mất.
/// Dùng cho kiểm thử: test chạy nhanh và không đụng tới ổ đĩa.
/// </summary>
public class InMemoryRepository<T> : IRepository<T>
    where T : class, IEntity
{
    private readonly List<T> _items = [];

    public IReadOnlyList<T> GetAll()
    {
        return _items.ToList();
    }

    public T? FindById(Guid id)
    {
        return _items.Find(item => item.Id == id);
    }

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (FindById(item.Id) is not null)
        {
            throw new InvalidOperationException($"Đã tồn tại đối tượng có mã {item.Id}.");
        }

        _items.Add(item);
    }

    public void Update(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int index = _items.FindIndex(existing => existing.Id == item.Id);
        if (index < 0)
        {
            throw new InvalidOperationException($"Không tìm thấy đối tượng có mã {item.Id} để cập nhật.");
        }

        _items[index] = item;
    }

    public void Remove(Guid id)
    {
        _items.RemoveAll(item => item.Id == id);
    }
}
