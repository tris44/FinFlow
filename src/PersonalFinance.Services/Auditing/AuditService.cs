using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services.Auditing;

/// <summary>Use case "Xem nhật ký thao tác". Chỉ Chủ sở hữu được xem.</summary>
public class AuditService
{
    public const int DefaultMaxCount = 500;

    private readonly IAuditLog _log;
    private readonly UserSession _session;

    public AuditService(IAuditLog log, UserSession session)
    {
        _log = log;
        _session = session;
    }

    public IReadOnlyList<AuditEntry> GetRecent(int maxCount = DefaultMaxCount)
    {
        _session.Require(Permission.ViewAuditLog);
        return _log.GetRecent(maxCount);
    }
}
