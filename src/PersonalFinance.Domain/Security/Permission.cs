namespace PersonalFinance.Domain.Security;

/// <summary>Các quyền trong hệ thống. Vai trò nào có quyền nào: xem <see cref="User.Has"/>.</summary>
public enum Permission
{
    /// <summary>Xem số liệu: tài khoản, giao dịch, báo cáo.</summary>
    ViewData,

    /// <summary>Thêm, sửa, xoá dữ liệu tài chính.</summary>
    ModifyData,

    /// <summary>Xem nhật ký thao tác.</summary>
    ViewAuditLog,

    /// <summary>Thêm, đổi vai trò, đặt lại mật khẩu, xoá thành viên của hộ.</summary>
    ManageMembers,
}
