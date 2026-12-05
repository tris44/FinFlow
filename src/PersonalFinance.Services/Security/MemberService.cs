using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;

namespace PersonalFinance.Services.Security;

/// <summary>
/// Quản lý thành viên của hộ: chỉ chủ sổ (quyền <see cref="Permission.ManageMembers"/>) được dùng.
/// Quy tắc:
/// 1) tên đăng nhập không trùng; 2) mật khẩu theo <see cref="PasswordPolicy"/>;
/// 3) không tự đổi vai trò hay tự xoá chính mình;
/// 4) hộ lúc nào cũng còn ít nhất một chủ sổ;
/// 5) khi hệ thống có nhiều sổ: tên đăng nhập không trùng trên toàn hệ thống, và danh bạ đăng nhập
///    được cập nhật cùng lúc thêm, xoá thành viên.
/// Mọi thay đổi được ghi vào nhật ký thao tác.
/// </summary>
public class MemberService
{
    private const string EntityType = "Thành viên";

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly IAuditLog _log;
    private readonly IClock _clock;
    private readonly UserSession _session;
    private readonly ILedgerDirectory? _directory;
    private readonly Guid _ledgerId;

    /// <summary>Hệ thống chỉ có một sổ (kiểm thử, bản cũ): không cần danh bạ đăng nhập.</summary>
    public MemberService(IUserRepository users, IPasswordHasher hasher, IAuditLog log, IClock clock, UserSession session)
        : this(users, hasher, log, clock, session, null, Guid.Empty)
    {
    }

    /// <param name="directory">Danh bạ đăng nhập của cả hệ thống.</param>
    /// <param name="ledgerId">Mã sổ của hộ này.</param>
    public MemberService(
        IUserRepository users,
        IPasswordHasher hasher,
        IAuditLog log,
        IClock clock,
        UserSession session,
        ILedgerDirectory? directory,
        Guid ledgerId)
    {
        _users = users;
        _hasher = hasher;
        _log = log;
        _clock = clock;
        _session = session;
        _directory = directory;
        _ledgerId = ledgerId;
    }

    public IReadOnlyList<User> GetAll()
    {
        _session.Require(Permission.ManageMembers);
        return _users.GetAll()
            .OrderBy(user => user.Role)
            .ThenBy(user => user.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public User Add(string username, string? displayName, UserRole role, string password)
    {
        _session.Require(Permission.ManageMembers);
        PasswordPolicy.Validate(password);

        string name = (username ?? string.Empty).Trim();
        if (_users.FindByUsername(name) is not null)
        {
            throw new DomainException($"Tên đăng nhập '{name}' đã có người dùng.");
        }

        var user = new User(Guid.NewGuid(), name, _hasher.Hash(password), role, displayName);
        if (_directory is not null && !_directory.TryRegister(user.Username, _ledgerId))
        {
            throw new DomainException($"Tên đăng nhập '{name}' đã có người dùng.");
        }

        try
        {
            _users.Add(user);
        }
        catch
        {
            _directory?.Unregister(user.Username);
            throw;
        }

        Log(AuditAction.Add, user, $"Thêm {user.Username} ({RoleName(role)})");
        return user;
    }

    public void ChangeRole(Guid userId, UserRole role)
    {
        _session.Require(Permission.ManageMembers);
        User user = RequireOther(userId, "đổi vai trò của chính mình");
        if (user.Role == role)
        {
            return;
        }

        if (user.Role == UserRole.Owner)
        {
            EnsureAnotherOwner(user, "đổi vai trò");
        }

        UserRole old = user.Role;
        user.ChangeRole(role);
        _users.Update(user);
        Log(AuditAction.Update, user, $"{user.Username}: {RoleName(old)} → {RoleName(role)}");
    }

    public void ResetPassword(Guid userId, string newPassword)
    {
        _session.Require(Permission.ManageMembers);
        PasswordPolicy.Validate(newPassword);
        User user = _users.Require(userId, "thành viên");

        user.ChangePasswordHash(_hasher.Hash(newPassword));
        _users.Update(user);
        Log(AuditAction.Update, user, $"Đặt lại mật khẩu cho {user.Username}");
    }

    public void Remove(Guid userId)
    {
        _session.Require(Permission.ManageMembers);
        User user = RequireOther(userId, "xoá chính mình");
        if (user.Role == UserRole.Owner)
        {
            EnsureAnotherOwner(user, "xoá");
        }

        _users.Remove(user.Id);
        _directory?.Unregister(user.Username);
        Log(AuditAction.Remove, user, $"Xoá {user.Username} ({RoleName(user.Role)})");
    }

    public static string RoleName(UserRole role)
    {
        return role switch
        {
            UserRole.Owner => "Chủ sổ",
            UserRole.Member => "Thành viên",
            _ => "Người xem",
        };
    }

    private User RequireOther(Guid userId, string action)
    {
        User user = _users.Require(userId, "thành viên");
        if (user.Id == _session.CurrentUser!.Id)
        {
            throw new DomainException($"Không thể {action}. Nhờ một chủ sổ khác làm việc này.");
        }

        return user;
    }

    private void EnsureAnotherOwner(User owner, string action)
    {
        bool another = _users.GetAll().Any(user => user.Role == UserRole.Owner && user.Id != owner.Id);
        if (!another)
        {
            throw new DomainException($"Không thể {action} '{owner.Username}': hộ phải còn ít nhất một chủ sổ.");
        }
    }

    private void Log(AuditAction action, User user, string description)
    {
        _log.Write(new AuditEntry(_clock.Now, _session.CurrentUser!.Username, action, EntityType, user.Id, description));
    }
}
