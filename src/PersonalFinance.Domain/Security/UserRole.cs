namespace PersonalFinance.Domain.Security;

/// <summary>
/// Vai trò trong một hộ gia đình dùng chung một sổ tài chính.
/// Lưu xuống CSDL bằng tên (Owner, Member, Viewer), nên thứ tự trong enum không quan trọng.
/// </summary>
public enum UserRole
{
    /// <summary>Chủ sổ: toàn quyền, quản lý thành viên, xem nhật ký thao tác.</summary>
    Owner,

    /// <summary>Thành viên: cùng ghi chép và sửa dữ liệu, không quản lý thành viên.</summary>
    Member,

    /// <summary>Người xem: người thân hoặc người tư vấn, chỉ xem số liệu.</summary>
    Viewer,
}
