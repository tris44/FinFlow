namespace PersonalFinance.Domain.Security;

/// <summary>Vai trò của người dùng. Mỗi vai trò có một tập quyền (xem <see cref="User.Has"/>).</summary>
public enum UserRole
{
    /// <summary>Chủ sở hữu: xem và thay đổi mọi dữ liệu.</summary>
    Owner,

    /// <summary>Khách / kiểm toán: chỉ được xem, không được thay đổi gì.</summary>
    Viewer,
}
