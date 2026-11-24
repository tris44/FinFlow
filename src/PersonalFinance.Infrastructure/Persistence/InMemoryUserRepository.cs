using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>Kho người dùng trong bộ nhớ, dùng cho kiểm thử.</summary>
public sealed class InMemoryUserRepository : InMemoryRepository<User>, IUserRepository
{
    public User? FindByUsername(string username)
    {
        return GetAll().FirstOrDefault(
            user => string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase));
    }
}
