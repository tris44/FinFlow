using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Services;

internal static class RepositoryExtensions
{
    /// <summary>Tìm theo mã; không có thì báo lỗi nghiệp vụ thay vì trả về null.</summary>
    public static T Require<T>(this IRepository<T> repository, Guid id, string label)
        where T : class, IEntity
    {
        return repository.FindById(id)
            ?? throw new DomainException($"Không tìm thấy {label} đã chọn.");
    }
}
