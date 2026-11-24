using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Domain.Security;

/// <summary>Kho người dùng: ngoài các thao tác chung còn tìm được theo tên đăng nhập.</summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>Tìm theo tên đăng nhập, không phân biệt hoa thường; không có thì trả về null.</summary>
    User? FindByUsername(string username);
}
