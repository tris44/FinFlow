using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho mục tiêu tiết kiệm trên bảng dbo.SavingsGoals. Mọi câu lệnh đều truyền dữ liệu qua tham số.</summary>
internal sealed class SqlGoalRepository : IRepository<SavingsGoal>
{
    private const string SelectSql =
        "SELECT Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn FROM dbo.SavingsGoals";

    private readonly SqlServerSession _session;

    public SqlGoalRepository(SqlServerSession session)
    {
        _session = session;
    }

    public IReadOnlyList<SavingsGoal> GetAll()
    {
        return _session.Query(SelectSql + " ORDER BY CreatedOn, Name;", null, ReadGoal);
    }

    public SavingsGoal? FindById(Guid id)
    {
        return _session.Query(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id), ReadGoal).FirstOrDefault();
    }

    public void Add(SavingsGoal item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.SavingsGoals (Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn) "
            + "VALUES (@Id, @Name, @TargetAmount, @TargetDate, @SavedAmount, @CreatedOn);",
            p => Bind(p, item));
    }

    public void Update(SavingsGoal item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.SavingsGoals SET Name = @Name, TargetAmount = @TargetAmount, TargetDate = @TargetDate, "
            + "SavedAmount = @SavedAmount, CreatedOn = @CreatedOn WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy mục tiêu có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.SavingsGoals WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private static SavingsGoal ReadGoal(SqlDataReader reader)
    {
        return new SavingsGoal(
            reader.ReadGuid("Id"),
            reader.ReadString("Name"),
            reader.ReadDecimal("TargetAmount"),
            reader.ReadNullableDate("TargetDate"),
            reader.ReadDecimal("SavedAmount"),
            reader.ReadDate("CreatedOn"));
    }

    private static void Bind(SqlParameterCollection parameters, SavingsGoal goal)
    {
        parameters.AddGuid("@Id", goal.Id);
        parameters.AddText("@Name", goal.Name, 100);
        parameters.AddDecimal("@TargetAmount", goal.TargetAmount);
        parameters.AddNullableDate("@TargetDate", goal.TargetDate);
        parameters.AddDecimal("@SavedAmount", goal.SavedAmount);
        parameters.AddDate("@CreatedOn", goal.CreatedOn);
    }
}
