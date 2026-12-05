using System.Text.RegularExpressions;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Security;

/// <summary>
/// Người dùng của hệ thống. Chỉ lưu MÃ BĂM của mật khẩu, không bao giờ lưu mật khẩu gốc.
/// </summary>
public partial class User : IEntity
{
    public User(Guid id, string username, string passwordHash, UserRole role, string? displayName = null)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã người dùng không hợp lệ.");
        }

        string normalized = (username ?? string.Empty).Trim();
        if (!UsernamePattern().IsMatch(normalized))
        {
            throw new DomainException("Tên đăng nhập dài 3–50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới.");
        }

        EnsureHash(passwordHash);
        EnsureRole(role);

        Id = id;
        Username = normalized;
        PasswordHash = passwordHash;
        Role = role;
        DisplayName = NormalizeDisplayName(displayName, normalized);
    }

    public Guid Id { get; }

    public string Username { get; }

    /// <summary>Mã băm mật khẩu (kèm muối), do <see cref="IPasswordHasher"/> tạo ra.</summary>
    public string PasswordHash { get; private set; }

    public UserRole Role { get; private set; }

    /// <summary>Tên hiển thị trong lời chào và danh sách thành viên; để trống thì dùng tên đăng nhập.</summary>
    public string DisplayName { get; private set; }

    /// <summary>
    /// Ma trận phân quyền: vai trò nào có quyền nào.
    /// Chủ sổ có mọi quyền; thành viên được xem và ghi chép; người xem chỉ được xem.
    /// </summary>
    public bool Has(Permission permission)
    {
        return RoleHas(Role, permission);
    }

    /// <summary>Cùng ma trận trên, tra theo vai trò (dùng để vẽ bảng quyền trên giao diện).</summary>
    public static bool RoleHas(UserRole role, Permission permission)
    {
        return role switch
        {
            UserRole.Owner => true,
            UserRole.Member => permission is Permission.ViewData or Permission.ModifyData,
            UserRole.Viewer => permission == Permission.ViewData,
            _ => false,
        };
    }

    public void ChangeRole(UserRole role)
    {
        EnsureRole(role);
        Role = role;
    }

    /// <summary>Nhận mã băm đã tạo sẵn; lớp này không bao giờ thấy mật khẩu gốc.</summary>
    public void ChangePasswordHash(string passwordHash)
    {
        EnsureHash(passwordHash);
        PasswordHash = passwordHash;
    }

    public void ChangeDisplayName(string? displayName)
    {
        DisplayName = NormalizeDisplayName(displayName, Username);
    }

    private static void EnsureHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Thiếu mã băm mật khẩu.");
        }
    }

    private static void EnsureRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new DomainException("Vai trò không hợp lệ.");
        }
    }

    private static string NormalizeDisplayName(string? displayName, string username)
    {
        string name = (displayName ?? string.Empty).Trim();
        if (name.Length > 60)
        {
            throw new DomainException("Tên hiển thị tối đa 60 ký tự.");
        }

        return name.Length == 0 ? username : name;
    }

    [GeneratedRegex(@"^[A-Za-z0-9_.]{3,50}$")]
    private static partial Regex UsernamePattern();
}
