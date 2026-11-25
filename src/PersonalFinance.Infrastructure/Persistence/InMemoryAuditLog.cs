using PersonalFinance.Domain.Auditing;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>Nhật ký trong bộ nhớ, dùng cho unit test.</summary>
public sealed class InMemoryAuditLog : IAuditLog
{
    private readonly List<AuditEntry> _entries = [];

    public IReadOnlyList<AuditEntry> Entries => _entries;

    public void Write(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _entries.Add(entry);
    }

    public IReadOnlyList<AuditEntry> GetRecent(int maxCount)
    {
        return Enumerable.Reverse(_entries).Take(Math.Max(maxCount, 0)).ToList();
    }
}
