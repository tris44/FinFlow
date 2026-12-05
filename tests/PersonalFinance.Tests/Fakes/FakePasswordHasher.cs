using PersonalFinance.Domain.Security;

namespace PersonalFinance.Tests.Fakes;

/// <summary>Bộ băm giả, chạy tức thì: test quản lý thành viên không cần băm 100.000 vòng thật.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => "FAKE$" + password;

    public bool Verify(string password, string passwordHash) => passwordHash == "FAKE$" + password;
}
