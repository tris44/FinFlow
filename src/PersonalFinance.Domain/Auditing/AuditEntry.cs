namespace PersonalFinance.Domain.Auditing;

/// <summary>
/// Một dòng nhật ký: ai, lúc nào, làm gì, với đối tượng nào.
/// Chỉ thêm, không bao giờ sửa hay xoá (nhật ký phải đáng tin).
/// </summary>
public sealed record AuditEntry(
    DateTime Timestamp,
    string Username,
    AuditAction Action,
    string EntityType,
    Guid EntityId,
    string Description)
{
    public const int MaxDescriptionLength = 300;
}
