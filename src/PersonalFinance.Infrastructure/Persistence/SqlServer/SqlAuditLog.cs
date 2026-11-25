using System.Data;
using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Auditing;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Nhật ký thao tác trên bảng dbo.AuditLogs.</summary>
internal sealed class SqlAuditLog : IAuditLog
{
    private readonly SqlServerSession _session;

    public SqlAuditLog(SqlServerSession session)
    {
        _session = session;
    }

    public void Write(AuditEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _session.NonQuery(
            "INSERT INTO dbo.AuditLogs ([Timestamp], Username, Action, EntityType, EntityId, Description) "
            + "VALUES (@Timestamp, @Username, @Action, @EntityType, @EntityId, @Description);",
            p =>
            {
                p.Add("@Timestamp", SqlDbType.DateTime2).Value = entry.Timestamp;
                p.AddText("@Username", entry.Username, 50);
                p.AddText("@Action", entry.Action.ToString(), 10);
                p.AddText("@EntityType", entry.EntityType, 30);
                p.AddGuid("@EntityId", entry.EntityId);
                p.AddText("@Description", entry.Description, AuditEntry.MaxDescriptionLength);
            });
    }

    public IReadOnlyList<AuditEntry> GetRecent(int maxCount)
    {
        return _session.Query(
            "SELECT TOP (@Max) [Timestamp], Username, Action, EntityType, EntityId, Description "
            + "FROM dbo.AuditLogs ORDER BY [Timestamp] DESC, Id DESC;",
            p => p.Add("@Max", SqlDbType.Int).Value = Math.Max(maxCount, 0),
            reader => new AuditEntry(
                reader.GetDateTime(reader.GetOrdinal("Timestamp")),
                reader.ReadString("Username"),
                reader.ReadEnum<AuditAction>("Action"),
                reader.ReadString("EntityType"),
                reader.ReadGuid("EntityId"),
                reader.ReadString("Description")));
    }
}
