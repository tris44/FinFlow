using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Services.Security;

/// <summary>Use case "Đăng nhập / đăng xuất".</summary>
public class AuthService
{
    // Cùng một câu cho mọi trường hợp sai, để không lộ "tên đăng nhập này có tồn tại".
    private const string InvalidCredentialsMessage = "Sai tên đăng nhập hoặc mật khẩu.";

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly UserSession _session;

    public AuthService(IUserRepository users, IPasswordHasher hasher, UserSession session)
    {
        _users = users;
        _hasher = hasher;
        _session = session;
    }

    public User Login(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            throw new DomainException("Hãy nhập tên đăng nhập và mật khẩu.");
        }

        User? user = _users.FindByUsername(username.Trim());
        if (user is null || !_hasher.Verify(password, user.PasswordHash))
        {
            throw new DomainException(InvalidCredentialsMessage);
        }

        _session.SignIn(user);
        return user;
    }

    public void Logout()
    {
        _session.SignOut();
    }

    /// <summary>
    /// Người đang đăng nhập tự đổi mật khẩu (mọi vai trò đều được, kể cả người xem).
    /// Phải nhập đúng mật khẩu hiện tại; mật khẩu mới theo <see cref="PasswordPolicy"/> và khác mật khẩu cũ.
    /// </summary>
    public void ChangePassword(string currentPassword, string newPassword)
    {
        User user = RequireSignedIn();
        if (!_hasher.Verify(currentPassword ?? string.Empty, user.PasswordHash))
        {
            throw new DomainException("Mật khẩu hiện tại không đúng.");
        }

        PasswordPolicy.Validate(newPassword);
        if (newPassword == currentPassword)
        {
            throw new DomainException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        user.ChangePasswordHash(_hasher.Hash(newPassword));
        _users.Update(user);
    }

    /// <summary>Người đang đăng nhập đổi tên hiển thị của mình.</summary>
    public void UpdateDisplayName(string? displayName)
    {
        User user = RequireSignedIn();
        user.ChangeDisplayName(displayName);
        _users.Update(user);
    }

    private User RequireSignedIn()
    {
        return _session.CurrentUser ?? throw new PermissionDeniedException("Bạn cần đăng nhập trước.");
    }
}
