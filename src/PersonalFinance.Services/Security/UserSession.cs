using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Services.Security;

/// <summary>
/// Phiên làm việc: ai đang đăng nhập. Mọi Service dùng chung một phiên này để kiểm tra quyền
/// trước khi thay đổi dữ liệu, nên kể cả khi ai đó gọi thẳng Service (bỏ qua giao diện) vẫn bị chặn.
/// </summary>
public sealed class UserSession
{
    public User? CurrentUser { get; private set; }

    public bool IsSignedIn => CurrentUser is not null;

    public void SignIn(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        CurrentUser = user;
    }

    public void SignOut()
    {
        CurrentUser = null;
    }

    /// <summary>Người dùng hiện tại có quyền này không (chưa đăng nhập thì không có quyền gì).</summary>
    public bool Can(Permission permission)
    {
        return CurrentUser?.Has(permission) ?? false;
    }

    /// <summary>Chốt chặn quyền: không có quyền thì ném <see cref="PermissionDeniedException"/>.</summary>
    public void Require(Permission permission)
    {
        if (CurrentUser is null)
        {
            throw new PermissionDeniedException("Bạn cần đăng nhập trước.");
        }

        if (!CurrentUser.Has(permission))
        {
            string reason = permission switch
            {
                Permission.ViewAuditLog => "không được xem nhật ký thao tác",
                Permission.ManageMembers => "không được quản lý thành viên (chỉ chủ sổ)",
                _ => "chỉ có quyền xem, không được thay đổi dữ liệu",
            };
            throw new PermissionDeniedException($"Tài khoản '{CurrentUser.Username}' {reason}.");
        }
    }
}
