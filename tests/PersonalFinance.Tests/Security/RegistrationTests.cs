using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Services.Security;
using PersonalFinance.Tests.Fakes;

namespace PersonalFinance.Tests.Security;

/// <summary>Đăng ký tài khoản: mỗi người một sổ riêng, tên đăng nhập duy nhất trên toàn hệ thống.</summary>
public class RegistrationTests
{
    private readonly FakePasswordHasher _hasher = new();
    private readonly InMemoryDataStore _defaultLedger = new();
    private readonly InMemoryLedgerCatalog _ledgers;
    private readonly RegistrationService _registration;

    public RegistrationTests()
    {
        _defaultLedger.Users.Add(new User(Guid.NewGuid(), "owner", _hasher.Hash("Owner@123"), UserRole.Owner, "Minh Trí"));
        _ledgers = new InMemoryLedgerCatalog(_defaultLedger);
        _registration = new RegistrationService(_ledgers.Directory, _ledgers.Provisioner, _hasher);
    }

    [Fact]
    public void Register_CreatesOwnLedger_WithOwnerAndDefaultCategoriesOnly()
    {
        Registration result = _registration.Register("Lan Anh", "lananh", "matkhau123", "matkhau123", acceptedTerms: true);

        Assert.NotEqual(LedgerIds.Default, result.LedgerId);
        Assert.Equal(result.LedgerId, _ledgers.Directory.FindLedger("LANANH"));
        IDataStore store = _ledgers.Open(result.LedgerId)!;
        User owner = Assert.Single(store.Users.GetAll());
        Assert.Equal(UserRole.Owner, owner.Role);
        Assert.Equal("Lan Anh", owner.DisplayName);
        Assert.Equal(CategoryService.Defaults.Count, store.Categories.GetAll().Count);
        Assert.Empty(store.Accounts.GetAll());
        Assert.Empty(store.Transactions.GetAll());
    }

    [Fact]
    public void Ledgers_AreIsolated_DataOfOneLedgerNeverVisibleInAnother()
    {
        Registration a = _registration.Register("A", "nguoi.a", "matkhau123", "matkhau123", true);
        Registration b = _registration.Register("B", "nguoi_b", "matkhau123", "matkhau123", true);
        IDataStore storeA = _ledgers.Open(a.LedgerId)!;
        IDataStore storeB = _ledgers.Open(b.LedgerId)!;

        storeA.Accounts.Add(new CashAccount(Guid.NewGuid(), "Ví của A", 100_000m));

        Assert.Single(storeA.Accounts.GetAll());
        Assert.Empty(storeB.Accounts.GetAll());
        Assert.Empty(_defaultLedger.Accounts.GetAll());
        Assert.Null(storeB.Users.FindByUsername("nguoi.a"));
    }

    [Theory]
    [InlineData("owner")] // đã có ở sổ gốc
    [InlineData("OWNER")] // không phân biệt hoa thường
    public void Register_UsernameTakenAnywhere_Rejected(string username)
    {
        var ex = Assert.Throws<DomainException>(
            () => _registration.Register("X", username, "matkhau123", "matkhau123", true));
        Assert.Contains("đã có người dùng", ex.Message);
        Assert.Equal(1, _ledgers.Count);
    }

    [Fact]
    public void Register_SameNameTwice_SecondRejected()
    {
        _registration.Register("A", "trung.ten", "matkhau123", "matkhau123", true);
        Assert.Throws<DomainException>(() => _registration.Register("B", "Trung.Ten", "matkhau456", "matkhau456", true));
        Assert.Equal(2, _ledgers.Count);
    }

    [Theory]
    [InlineData("Lan", "lananh", "matkhau123", "matkhau123", false, "Điều khoản")]
    [InlineData(" ", "lananh", "matkhau123", "matkhau123", true, "tên của bạn")]
    [InlineData("Lan", "lananh", "ngan1", "ngan1", true, "8–100")]
    [InlineData("Lan", "lananh", "chikhongso", "chikhongso", true, "chữ cái và chữ số")]
    [InlineData("Lan", "lananh", "matkhau123", "matkhau124", true, "không khớp")]
    [InlineData("Lan", "lan anh", "matkhau123", "matkhau123", true, "Tên đăng nhập")]
    public void Register_InvalidInput_RejectedAndNothingCreated(
        string name, string username, string password, string confirm, bool terms, string expected)
    {
        var ex = Assert.Throws<DomainException>(() => _registration.Register(name, username, password, confirm, terms));
        Assert.Contains(expected, ex.Message);
        Assert.Equal(1, _ledgers.Count);
        Assert.Null(_ledgers.Directory.FindLedger(username));
    }

    [Fact]
    public void Register_ProvisioningFails_UsernameReleased()
    {
        var failing = new RegistrationService(_ledgers.Directory, new FailingProvisioner(), _hasher);

        Assert.Throws<RepositoryException>(() => failing.Register("Lan", "lananh", "matkhau123", "matkhau123", true));

        Assert.Null(_ledgers.Directory.FindLedger("lananh"));
        // Tên đã được trả lại: đăng ký lại bằng bộ tạo sổ bình thường thì được.
        _registration.Register("Lan", "lananh", "matkhau123", "matkhau123", true);
    }

    [Fact]
    public void Catalog_CapacityReached_RegistrationFailsCleanly()
    {
        var small = new InMemoryLedgerCatalog(new InMemoryDataStore(), capacity: 2);
        var service = new RegistrationService(small.Directory, small.Provisioner, _hasher);
        service.Register("A", "nguoi1", "matkhau123", "matkhau123", true);

        Assert.Throws<RepositoryException>(() => service.Register("B", "nguoi2", "matkhau123", "matkhau123", true));
        Assert.Null(small.Directory.FindLedger("nguoi2"));
        Assert.Equal(2, small.Count);
    }

    [Fact]
    public void Login_FindsTheRightLedger()
    {
        Registration reg = _registration.Register("Lan Anh", "lananh", "matkhau123", "matkhau123", true);
        var session = new UserSession();
        var login = new LedgerLoginService(_ledgers.Directory, id => _ledgers.Open(id)?.Users, _hasher, session);

        LedgerLogin mine = login.Login("LanAnh", "matkhau123");
        Assert.Equal(reg.LedgerId, mine.LedgerId);
        Assert.Equal(reg.Owner.Id, session.CurrentUser!.Id);

        LedgerLogin old = login.Login("owner", "Owner@123");
        Assert.Equal(LedgerIds.Default, old.LedgerId);
    }

    [Theory]
    [InlineData("lananh", "saimatkhau1")]
    [InlineData("khongcoai", "matkhau123")]
    public void Login_WrongPasswordOrUnknownUser_SameMessage(string username, string password)
    {
        _registration.Register("Lan Anh", "lananh", "matkhau123", "matkhau123", true);
        var session = new UserSession();
        var login = new LedgerLoginService(_ledgers.Directory, id => _ledgers.Open(id)?.Users, _hasher, session);

        var ex = Assert.Throws<DomainException>(() => login.Login(username, password));
        Assert.Equal(AuthService.InvalidCredentialsMessage, ex.Message);
        Assert.False(session.IsSignedIn);
    }

    [Fact]
    public void Members_AreRegisteredInDirectory_AndNamesAreUniqueAcrossLedgers()
    {
        Registration reg = _registration.Register("Lan Anh", "lananh", "matkhau123", "matkhau123", true);
        IDataStore store = _ledgers.Open(reg.LedgerId)!;
        var session = new UserSession();
        session.SignIn(reg.Owner);
        var members = new MemberService(
            store.Users, _hasher, store.AuditLog, new FakeClock(new DateOnly(2026, 11, 28)), session, _ledgers.Directory, reg.LedgerId);

        User husband = members.Add("chong", "Anh Minh", UserRole.Member, "matkhau123");
        Assert.Equal(reg.LedgerId, _ledgers.Directory.FindLedger("chong"));

        // "owner" thuộc sổ khác: không được dùng lại trong sổ này.
        var ex = Assert.Throws<DomainException>(() => members.Add("Owner", null, UserRole.Viewer, "matkhau123"));
        Assert.Contains("đã có người dùng", ex.Message);
        Assert.Equal(2, store.Users.GetAll().Count);

        members.Remove(husband.Id);
        Assert.Null(_ledgers.Directory.FindLedger("chong"));
    }

    private sealed class FailingProvisioner : ILedgerProvisioner
    {
        public void Create(Guid ledgerId, User owner, IReadOnlyList<Category> categories)
        {
            throw new RepositoryException("Không tạo được CSDL.");
        }

        public void Delete(Guid ledgerId)
        {
        }
    }
}
