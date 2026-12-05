using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>Danh bạ đăng nhập trong bộ nhớ (bản chạy thử, kiểm thử). An toàn khi nhiều lượt yêu cầu gọi cùng lúc.</summary>
public sealed class InMemoryLedgerDirectory : ILedgerDirectory
{
    private readonly Dictionary<string, Guid> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _gate = new();

    public Guid? FindLedger(string username)
    {
        lock (_gate)
        {
            return _entries.TryGetValue(Key(username), out Guid ledgerId) ? ledgerId : null;
        }
    }

    public bool TryRegister(string username, Guid ledgerId)
    {
        lock (_gate)
        {
            return _entries.TryAdd(Key(username), ledgerId);
        }
    }

    public void Unregister(string username)
    {
        lock (_gate)
        {
            _entries.Remove(Key(username));
        }
    }

    private static string Key(string username)
    {
        return (username ?? string.Empty).Trim();
    }
}
