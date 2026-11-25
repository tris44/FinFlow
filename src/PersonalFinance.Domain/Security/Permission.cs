namespace PersonalFinance.Domain.Security;

/// <summary>Các quyền trong hệ thống.</summary>
public enum Permission
{
    /// <summary>Xem dữ liệu, báo cáo.</summary>
    ViewData,

    /// <summary>Thêm, sửa, xoá dữ liệu (tài khoản, giao dịch, ngân sách, đầu tư...).</summary>
    ModifyData,

    /// <summary>Xem nhật ký thao tác (ai đã sửa gì, lúc nào). Chỉ Chủ sở hữu.</summary>
    ViewAuditLog,
}
