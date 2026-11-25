namespace PersonalFinance.Domain.Auditing;

/// <summary>Nơi lưu nhật ký thao tác. Cài đặt thật nằm ở tầng Infrastructure (bảng dbo.AuditLogs).</summary>
public interface IAuditLog
{
    void Write(AuditEntry entry);

    /// <summary>Các dòng mới nhất trước.</summary>
    IReadOnlyList<AuditEntry> GetRecent(int maxCount);
}
