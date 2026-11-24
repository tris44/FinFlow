using System.Text.RegularExpressions;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Security;

/// <summary>
/// Người dùng của hệ thống. Chỉ lưu MÃ BĂM của mật khẩu, không bao giờ lưu mật khẩu gốc.
/// </summary>
public partial class User : IEntity
{
    public User(Guid id, string username, string passwordHash, UserRole role)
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

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Thiếu mã băm mật khẩu.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new DomainException("Vai trò không hợp lệ.");
        }

        Id = id;
        Username = normalized;
        PasswordHash = passwordHash;
        Role = role;
    }

    public Guid Id { get; }

    public string Username { get; }

    /// <summary>Mã băm mật khẩu (kèm muối), do <see cref="IPasswordHasher"/> tạo ra.</summary>
    public string PasswordHash { get; }

    public UserRole Role { get; }

    /// <summary>
    /// Ma trận phân quyền: vai trò nào có quyền nào.
    /// Chủ sở hữu có mọi quyền; khách chỉ được xem.
    /// </summary>
    public bool Has(Permission permission)
    {
        return Role switch
        {
            UserRole.Owner => true,
            UserRole.Viewer => permission == Permission.ViewData,
            _ => false,
        };
    }

    [GeneratedRegex(@"^[A-Za-z0-9_.]{3,50}$")]
    private static partial Regex UsernamePattern();
}
