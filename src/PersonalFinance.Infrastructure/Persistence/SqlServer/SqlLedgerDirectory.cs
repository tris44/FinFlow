using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Danh bạ đăng nhập trên bảng dbo.LedgerLogins của CSDL gốc. Khoá chính là tên đăng nhập (collation mặc định
/// không phân biệt hoa thường), nên hai người đăng ký cùng một tên cùng lúc thì chỉ một người ghi được.
/// </summary>
internal sealed class SqlLedgerDirectory : ILedgerDirectory
{
    private readonly SqlServerSession _session;

    public SqlLedgerDirectory(SqlServerSession session)
    {
        _session = session;
    }

    public Guid? FindLedger(string username)
    {
        return _session.Query(
            "SELECT LedgerId FROM dbo.LedgerLogins WHERE Username = @Username;",
            p => p.AddText("@Username", Key(username), 50),
            r => (Guid?)r.ReadGuid("LedgerId")).FirstOrDefault();
    }

    public bool TryRegister(string username, Guid ledgerId)
    {
        try
        {
            int added = _session.NonQuery(
                "INSERT INTO dbo.LedgerLogins (Username, LedgerId) "
                + "SELECT @Username, @LedgerId WHERE NOT EXISTS (SELECT 1 FROM dbo.LedgerLogins WHERE Username = @Username);",
                p =>
                {
                    p.AddText("@Username", Key(username), 50);
                    p.AddGuid("@LedgerId", ledgerId);
                });
            return added == 1;
        }
        catch (RepositoryException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Người khác vừa ghi cùng tên ngay trước câu INSERT này.
            return false;
        }
    }

    public void Unregister(string username)
    {
        _session.NonQuery(
            "DELETE FROM dbo.LedgerLogins WHERE Username = @Username;",
            p => p.AddText("@Username", Key(username), 50));
    }

    private static string Key(string username)
    {
        return (username ?? string.Empty).Trim();
    }
}
