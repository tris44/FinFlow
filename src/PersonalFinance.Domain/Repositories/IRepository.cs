using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Domain.Repositories;

/// <summary>
/// Hợp đồng của một "kho" lưu trữ: chỉ nói kho làm được gì, không nói lưu ở đâu.
/// Tầng Services chỉ biết interface này; lớp cài đặt cụ thể nằm ở tầng Infrastructure.
/// </summary>
/// <typeparam name="T">Loại đối tượng mà kho cất giữ.</typeparam>
public interface IRepository<T>
    where T : class, IEntity
{
    /// <summary>Lấy toàn bộ đối tượng đang có trong kho.</summary>
    IReadOnlyList<T> GetAll();

    /// <summary>Tìm theo mã; không có thì trả về null.</summary>
    T? FindById(Guid id);

    /// <summary>Thêm đối tượng mới và lưu lại.</summary>
    void Add(T item);

    /// <summary>Lưu lại thay đổi của một đối tượng đã có trong kho.</summary>
    void Update(T item);

    /// <summary>Xoá đối tượng theo mã và lưu lại.</summary>
    void Remove(Guid id);
}
