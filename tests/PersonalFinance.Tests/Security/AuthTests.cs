using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Infrastructure.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Tests.Security;

public class AuthTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly UserSession _session = new();
    private readonly AuthService _auth;

    public AuthTests()
    {
        _users.Add(new User(Guid.NewGuid(), "owner", _hasher.Hash("Owner@123"), UserRole.Owner));
        _auth = new AuthService(_users, _hasher, _session);
    }

    [Fact]
    public void Hash_NeverContainsThePassword_AndDiffersEachTime()
    {
        string first = _hasher.Hash("Owner@123");
        string second = _hasher.Hash("Owner@123");

        Assert.DoesNotContain("Owner@123", first);
        Assert.NotEqual(first, second);
        Assert.StartsWith("PBKDF2-SHA256$100000$", first);
        Assert.True(_hasher.Verify("Owner@123", first));
        Assert.True(_hasher.Verify("Owner@123", second));
    }

    [Theory]
    [InlineData("owner@123")]
    [InlineData("Owner@1234")]
    [InlineData("")]
    public void Verify_WrongPassword_ReturnsFalse(string attempt)
    {
        Assert.False(_hasher.Verify(attempt, _hasher.Hash("Owner@123")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-ma-bam")]
    [InlineData("PBKDF2-SHA256$abc$AA==$AA==")]
    [InlineData("PBKDF2-SHA256$1000$%%%$AA==")]
    public void Verify_MalformedStoredHash_ReturnsFalseInsteadOfCrashing(string storedHash)
    {
        Assert.False(_hasher.Verify("Owner@123", storedHash));
    }

    [Fact]
    public void Login_WithCorrectPassword_SignsIn()
    {
        User user = _auth.Login("  OWNER ", "Owner@123");

        Assert.Equal("owner", user.Username);
        Assert.Same(user, _session.CurrentUser);
    }

    [Fact]
    public void Login_WrongPasswordAndUnknownUser_GiveTheSameMessage()
    {
        DomainException wrongPassword = Assert.Throws<DomainException>(() => _auth.Login("owner", "sai"));
        DomainException unknownUser = Assert.Throws<DomainException>(() => _auth.Login("ai_do", "Owner@123"));

        Assert.Equal(wrongPassword.Message, unknownUser.Message);
        Assert.False(_session.IsSignedIn);
    }

    [Fact]
    public void Logout_ClearsTheSession()
    {
        _auth.Login("owner", "Owner@123");

        _auth.Logout();

        Assert.False(_session.IsSignedIn);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("có dấu")]
    [InlineData("a b")]
    public void User_InvalidUsername_IsRejected(string username)
    {
        Assert.Throws<DomainException>(() => new User(Guid.NewGuid(), username, "PBKDF2-SHA256$1$AA==$AA==", UserRole.Owner));
    }
}
