using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Services.Security;

/// <summary>Kết quả đăng nhập: người dùng và sổ của họ.</summary>
public sealed record LedgerLogin(Guid LedgerId, User User);

/// <summary>
/// Đăng nhập khi hệ thống có nhiều sổ: danh bạ cho biết tên đăng nhập thuộc sổ nào,
/// rồi <see cref="AuthService"/> của sổ đó kiểm tra mật khẩu như trước.
/// Tên không có trong danh bạ báo cùng một câu với sai mật khẩu, để không lộ tên nào đang có người dùng.
/// </summary>
public sealed class LedgerLoginService
{
    private readonly ILedgerDirectory _directory;
    private readonly Func<Guid, IUserRepository?> _usersOfLedger;
    private readonly IPasswordHasher _hasher;
    private readonly UserSession _session;

    /// <param name="usersOfLedger">Kho người dùng của một sổ; null nếu sổ không còn.</param>
    public LedgerLoginService(
        ILedgerDirectory directory, Func<Guid, IUserRepository?> usersOfLedger, IPasswordHasher hasher, UserSession session)
    {
        _directory = directory;
        _usersOfLedger = usersOfLedger;
        _hasher = hasher;
        _session = session;
    }

    public LedgerLogin Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            throw new DomainException("Hãy nhập tên đăng nhập và mật khẩu.");
        }

        Guid? ledgerId = _directory.FindLedger(username.Trim());
        IUserRepository? users = ledgerId is Guid id ? _usersOfLedger(id) : null;
        if (users is null)
        {
            throw new DomainException(AuthService.InvalidCredentialsMessage);
        }

        User user = new AuthService(users, _hasher, _session).Login(username, password);
        return new LedgerLogin(ledgerId!.Value, user);
    }
}
