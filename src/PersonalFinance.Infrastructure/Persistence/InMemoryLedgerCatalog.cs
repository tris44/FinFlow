using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Các sổ của bản chạy thử: mỗi sổ là một <see cref="InMemoryDataStore"/>, tắt chương trình là mất.
/// Giới hạn số sổ để bản chạy thử đặt trên mạng không bị đăng ký tràn bộ nhớ.
/// </summary>
public sealed class InMemoryLedgerCatalog : ILedgerCatalog, ILedgerProvisioner
{
    public const int DefaultCapacity = 500;

    private readonly Dictionary<Guid, InMemoryDataStore> _stores = [];
    private readonly Lock _gate = new();
    private readonly int _capacity;

    /// <param name="defaultLedger">Sổ có sẵn (dữ liệu mẫu); mọi người dùng của nó được ghi vào danh bạ.</param>
    public InMemoryLedgerCatalog(InMemoryDataStore defaultLedger, int capacity = DefaultCapacity)
    {
        ArgumentNullException.ThrowIfNull(defaultLedger);
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _capacity = capacity;
        _stores[LedgerIds.Default] = defaultLedger;

        var directory = new InMemoryLedgerDirectory();
        foreach (User user in defaultLedger.Users.GetAll())
        {
            directory.TryRegister(user.Username, LedgerIds.Default);
        }

        Directory = directory;
    }

    public ILedgerDirectory Directory { get; }

    public ILedgerProvisioner Provisioner => this;

    /// <summary>Số sổ đang có, kể cả sổ mẫu.</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _stores.Count;
            }
        }
    }

    public IDataStore? Open(Guid ledgerId)
    {
        lock (_gate)
        {
            return _stores.GetValueOrDefault(ledgerId);
        }
    }

    public void Create(Guid ledgerId, User owner, IReadOnlyList<Category> categories)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(categories);

        var store = new InMemoryDataStore();
        store.Users.Add(owner);
        foreach (Category category in categories)
        {
            store.Categories.Add(category);
        }

        lock (_gate)
        {
            if (_stores.ContainsKey(ledgerId))
            {
                throw new RepositoryException($"Đã có sổ mang mã {ledgerId}.");
            }

            if (_stores.Count >= _capacity)
            {
                throw new RepositoryException(
                    $"Bản chạy thử chỉ giữ tối đa {_capacity} sổ và hiện đã đủ. Hãy thử lại sau khi máy chủ khởi động lại.");
            }

            _stores[ledgerId] = store;
        }
    }

    public void Delete(Guid ledgerId)
    {
        if (ledgerId == LedgerIds.Default)
        {
            return;
        }

        lock (_gate)
        {
            _stores.Remove(ledgerId);
        }
    }
}
