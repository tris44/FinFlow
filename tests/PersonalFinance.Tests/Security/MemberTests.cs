using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services.Security;
using PersonalFinance.Tests.Fakes;

namespace PersonalFinance.Tests.Security;

/// <summary>Hộ gia đình 3 vai trò: chủ sổ quản lý thành viên, thành viên ghi chép, người xem chỉ xem.</summary>
public class MemberTests
{
    private readonly FakePasswordHasher _hasher = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryAuditLog _log = new();
    private readonly UserSession _session = new();
    private readonly MemberService _members;
    private readonly AuthService _auth;
    private readonly User _owner;

    public MemberTests()
    {
        _owner = new User(Guid.NewGuid(), "owner", _hasher.Hash("Owner@123"), UserRole.Owner, "Minh Trí");
        _users.Add(_owner);
        _session.SignIn(_owner);
        _members = new MemberService(_users, _hasher, _log, new FakeClock(new DateOnly(2026, 11, 28)), _session);
        _auth = new AuthService(_users, _hasher, new UserSession());
    }

    [Fact]
    public void PermissionMatrix_ThreeRoles()
    {
        User member = new(Guid.NewGuid(), "thuha", "x", UserRole.Member);
        User viewer = new(Guid.NewGuid(), "bome", "x", UserRole.Viewer);

        foreach (Permission p in Enum.GetValues<Permission>())
        {
            Assert.True(_owner.Has(p));
        }

        Assert.True(member.Has(Permission.ViewData) && member.Has(Permission.ModifyData));
        Assert.False(member.Has(Permission.ViewAuditLog) || member.Has(Permission.ManageMembers));
        Assert.True(viewer.Has(Permission.ViewData));
        Assert.False(viewer.Has(Permission.ModifyData) || viewer.Has(Permission.ManageMembers));
    }

    [Fact]
    public void Owner_AddsMember_WhoCanThenLogIn_AndIsLogged()
    {
        User added = _members.Add("thuha", "Thu Hà", UserRole.Member, "ThuHa2026");

        Assert.Equal("Thu Hà", added.DisplayName);
        Assert.Equal(UserRole.Member, _auth.Login("thuha", "ThuHa2026").Role);
        AuditEntry entry = Assert.Single(_log.GetRecent(10));
        Assert.Equal(AuditAction.Add, entry.Action);
        Assert.Equal("owner", entry.Username);
    }

    [Fact]
    public void Add_DuplicateUsername_IsRejected()
    {
        _members.Add("thuha", null, UserRole.Member, "ThuHa2026");

        Assert.Throws<DomainException>(() => _members.Add("ThuHa", null, UserRole.Viewer, "Khac2026x"));
        Assert.Equal(2, _users.GetAll().Count);
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("khongcoso")]
    [InlineData("12345678")]
    public void Add_WeakPassword_IsRejected(string password)
    {
        Assert.Throws<DomainException>(() => _members.Add("thuha", null, UserRole.Member, password));
        Assert.Single(_users.GetAll());
    }

    [Fact]
    public void Member_And_Viewer_CannotManageMembers()
    {
        User member = _members.Add("thuha", null, UserRole.Member, "ThuHa2026");
        _session.SignIn(member);

        Assert.Throws<PermissionDeniedException>(() => _members.GetAll());
        Assert.Throws<PermissionDeniedException>(() => _members.Add("x123", null, UserRole.Owner, "Abcdef12"));
        Assert.Throws<PermissionDeniedException>(() => _members.ChangeRole(_owner.Id, UserRole.Viewer));
    }

    [Fact]
    public void Owner_CannotChangeOwnRole_OrRemoveSelf()
    {
        Assert.Throws<DomainException>(() => _members.ChangeRole(_owner.Id, UserRole.Viewer));
        Assert.Throws<DomainException>(() => _members.Remove(_owner.Id));
        Assert.Equal(UserRole.Owner, _users.FindById(_owner.Id)!.Role);
    }

    [Fact]
    public void Household_AlwaysKeepsAnOwner_OwnersCanHandOverToEachOther()
    {
        // Chủ sổ không tự hạ quyền được, nên người đang quản lý luôn còn là chủ sổ.
        User wife = _members.Add("vochong", "Vợ", UserRole.Owner, "VoCuaToi1");

        _session.SignIn(wife);
        _members.ChangeRole(_owner.Id, UserRole.Member);

        Assert.Equal(UserRole.Member, _users.FindById(_owner.Id)!.Role);
        Assert.Single(_users.GetAll(), u => u.Role == UserRole.Owner);
        Assert.Throws<DomainException>(() => _members.ChangeRole(wife.Id, UserRole.Member));
    }

    [Fact]
    public void ResetPassword_OldPasswordStopsWorking()
    {
        User member = _members.Add("thuha", null, UserRole.Member, "ThuHa2026");

        _members.ResetPassword(member.Id, "MatKhauMoi9");

        Assert.Throws<DomainException>(() => _auth.Login("thuha", "ThuHa2026"));
        Assert.Equal(member.Id, _auth.Login("thuha", "MatKhauMoi9").Id);
    }

    [Fact]
    public void Remove_Member_CannotLogInAnymore()
    {
        User member = _members.Add("thuha", null, UserRole.Member, "ThuHa2026");

        _members.Remove(member.Id);

        Assert.Null(_users.FindByUsername("thuha"));
        Assert.Throws<DomainException>(() => _auth.Login("thuha", "ThuHa2026"));
    }

    [Fact]
    public void ChangePassword_RequiresCurrentPassword_AndANewOne()
    {
        var session = new UserSession();
        var auth = new AuthService(_users, _hasher, session);
        auth.Login("owner", "Owner@123");

        Assert.Throws<DomainException>(() => auth.ChangePassword("sai-mat-khau", "MoiHon2026"));
        Assert.Throws<DomainException>(() => auth.ChangePassword("Owner@123", "Owner@123"));
        auth.ChangePassword("Owner@123", "MoiHon2026");

        Assert.Throws<DomainException>(() => _auth.Login("owner", "Owner@123"));
        Assert.Equal(_owner.Id, _auth.Login("owner", "MoiHon2026").Id);
    }
}
