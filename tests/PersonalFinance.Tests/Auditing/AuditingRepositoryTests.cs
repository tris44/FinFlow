using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Auditing;
using PersonalFinance.Services.Security;
using PersonalFinance.Tests.Fakes;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Auditing;

/// <summary>Mẫu Decorator: kho được bọc vẫn chạy y như cũ, chỉ có thêm dòng nhật ký.</summary>
public class AuditingRepositoryTests
{
    private readonly InMemoryRepository<Account> _inner = new();
    private readonly InMemoryAuditLog _log = new();
    private readonly UserSession _session = new();
    private readonly FakeClock _clock = new(ServiceTestContext.Today);
    private readonly AuditingRepository<Account> _audited;

    public AuditingRepositoryTests()
    {
        _session.SignIn(ServiceTestContext.Owner);
        _audited = new AuditingRepository<Account>(_inner, _log, _session, _clock, "Tài khoản", AuditDescriptions.Account);
    }

    private static Account NewWallet(decimal balance = 100_000m)
    {
        return new CashAccount(Guid.NewGuid(), "Ví tiền mặt", balance);
    }

    [Fact]
    public void Add_SavesToInnerRepository_AndWritesOneEntry()
    {
        Account wallet = NewWallet();

        _audited.Add(wallet);

        Assert.Same(wallet, _inner.FindById(wallet.Id));
        AuditEntry entry = Assert.Single(_log.Entries);
        Assert.Equal(AuditAction.Add, entry.Action);
        Assert.Equal("owner", entry.Username);
        Assert.Equal("Tài khoản", entry.EntityType);
        Assert.Equal(wallet.Id, entry.EntityId);
        Assert.Equal(_clock.Now, entry.Timestamp);
        Assert.Contains("Ví tiền mặt", entry.Description);
    }

    [Fact]
    public void Reading_WritesNothing()
    {
        Account wallet = NewWallet();
        _inner.Add(wallet);

        _audited.GetAll();
        _audited.FindById(wallet.Id);

        Assert.Empty(_log.Entries);
    }

    [Fact]
    public void Update_WritesNewState()
    {
        Account wallet = NewWallet();
        _audited.Add(wallet);
        wallet.Withdraw(40_000m);

        _audited.Update(wallet);

        AuditEntry entry = _log.Entries[^1];
        Assert.Equal(AuditAction.Update, entry.Action);
        Assert.Contains("60.000", entry.Description);
    }

    [Fact]
    public void Remove_DescribesItemBeforeItIsGone()
    {
        Account wallet = NewWallet();
        _audited.Add(wallet);

        _audited.Remove(wallet.Id);

        Assert.Null(_inner.FindById(wallet.Id));
        AuditEntry entry = _log.Entries[^1];
        Assert.Equal(AuditAction.Remove, entry.Action);
        Assert.Contains("Ví tiền mặt", entry.Description);
    }

    [Fact]
    public void InnerRepositoryFails_NoEntryIsWritten()
    {
        Account wallet = NewWallet();
        _audited.Add(wallet);

        // Thêm trùng mã: kho bên trong ném lỗi, nhật ký không được có dòng "ảo".
        Assert.ThrowsAny<Exception>(() => _audited.Add(wallet));

        Assert.Single(_log.Entries);
    }

    [Fact]
    public void NobodySignedIn_UsernameIsSystem()
    {
        _session.SignOut();

        _audited.Add(NewWallet());

        Assert.Equal("hệ thống", _log.Entries[0].Username);
    }

    [Fact]
    public void ServiceUsingDecoratedRepositories_WorksUnchanged_AndEveryWriteIsLogged()
    {
        // Service không biết kho bị bọc: ghi một khoản chi vẫn chạy y như cũ.
        var categoriesInner = new InMemoryRepository<Category>();
        var transactionsInner = new InMemoryRepository<Transaction>();
        IRepository<Account> accounts = _audited;
        IRepository<Category> categories = new AuditingRepository<Category>(
            categoriesInner, _log, _session, _clock, "Danh mục", AuditDescriptions.Category);
        IRepository<Transaction> transactions = new AuditingRepository<Transaction>(
            transactionsInner, _log, _session, _clock, "Giao dịch", AuditDescriptions.Transaction);
        var bills = new InMemoryRepository<Domain.Bills.Bill>();
        var monitor = new BudgetMonitor(new InMemoryRepository<Budget>(), transactions);
        var service = new TransactionService(
            accounts, categories, transactions, bills, monitor, _clock, new InMemoryUnitOfWork(), _session);

        Account wallet = NewWallet();
        accounts.Add(wallet);
        var food = new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense);
        categories.Add(food);

        service.AddExpense(ServiceTestContext.Today, 30_000m, wallet.Id, food.Id);

        Assert.Equal(70_000m, wallet.Balance);
        Assert.Contains(_log.Entries, e => e.EntityType == "Giao dịch" && e.Action == AuditAction.Add);
        Assert.Contains(_log.Entries, e => e.EntityType == "Tài khoản" && e.Action == AuditAction.Update);
    }

    [Fact]
    public void AuditService_ViewerIsDenied_OwnerSeesNewestFirst()
    {
        _audited.Add(NewWallet());
        Account second = NewWallet();
        _audited.Add(second);
        var service = new AuditService(_log, _session);

        IReadOnlyList<AuditEntry> recent = service.GetRecent();
        Assert.Equal(second.Id, recent[0].EntityId);

        _session.SignIn(ServiceTestContext.Viewer);
        PermissionDeniedException error = Assert.Throws<PermissionDeniedException>(() => service.GetRecent());
        Assert.Contains("nhật ký", error.Message);
    }
}
