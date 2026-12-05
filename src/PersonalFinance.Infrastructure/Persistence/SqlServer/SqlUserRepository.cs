using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho người dùng trên bảng dbo.Users.</summary>
internal sealed class SqlUserRepository : IUserRepository
{
    private const string SelectSql = "SELECT Id, Username, PasswordHash, Role, DisplayName FROM dbo.Users";

    private readonly SqlServerSession _session;

    public SqlUserRepository(SqlServerSession session)
    {
        _session = session;
    }

    public IReadOnlyList<User> GetAll()
    {
        return _session.Query(SelectSql + " ORDER BY Username;", null, ReadUser);
    }

    public User? FindById(Guid id)
    {
        return _session.Query(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id), ReadUser).FirstOrDefault();
    }

    public User? FindByUsername(string username)
    {
        // Cột Username dùng collation mặc định không phân biệt hoa thường của SQL Server.
        return _session.Query(
            SelectSql + " WHERE Username = @Username;", p => p.AddText("@Username", username, 50), ReadUser)
            .FirstOrDefault();
    }

    public void Add(User item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Users (Id, Username, PasswordHash, Role, DisplayName) VALUES (@Id, @Username, @PasswordHash, @Role, @DisplayName);",
            p => Bind(p, item));
    }

    public void Update(User item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Users SET Username = @Username, PasswordHash = @PasswordHash, Role = @Role, DisplayName = @DisplayName WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy người dùng có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Users WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private static User ReadUser(SqlDataReader reader)
    {
        return new User(
            reader.ReadGuid("Id"),
            reader.ReadString("Username"),
            reader.ReadString("PasswordHash"),
            reader.ReadEnum<UserRole>("Role"),
            reader.ReadString("DisplayName"));
    }

    private static void Bind(SqlParameterCollection parameters, User user)
    {
        parameters.AddGuid("@Id", user.Id);
        parameters.AddText("@Username", user.Username, 50);
        parameters.AddText("@PasswordHash", user.PasswordHash, 200);
        parameters.AddText("@Role", user.Role.ToString(), 10);
        // Tên hiển thị trùng tên đăng nhập thì lưu chuỗi rỗng, để sau này đổi tên đăng nhập không bị lệch.
        parameters.AddText("@DisplayName", user.DisplayName == user.Username ? string.Empty : user.DisplayName, 60);
    }
}
