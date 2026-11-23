using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho ngân sách trên bảng dbo.Budgets.</summary>
internal sealed class SqlBudgetRepository : IRepository<Budget>
{
    private const string SelectSql =
        "SELECT Id, CategoryId, [Year], [Month], [Limit], WarningThreshold FROM dbo.Budgets";

    private readonly SqlServerSession _session;
    private readonly IRepository<Category> _categories;

    public SqlBudgetRepository(SqlServerSession session, IRepository<Category> categories)
    {
        _session = session;
        _categories = categories;
    }

    public IReadOnlyList<Budget> GetAll()
    {
        return Load(SelectSql + " ORDER BY [Year], [Month];", null);
    }

    public Budget? FindById(Guid id)
    {
        return Load(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id)).FirstOrDefault();
    }

    public void Add(Budget item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) "
            + "VALUES (@Id, @CategoryId, @Year, @Month, @Limit, @WarningThreshold);",
            p => Bind(p, item));
    }

    public void Update(Budget item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Budgets SET CategoryId = @CategoryId, [Year] = @Year, [Month] = @Month, "
            + "[Limit] = @Limit, WarningThreshold = @WarningThreshold WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy ngân sách có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Budgets WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private IReadOnlyList<Budget> Load(string sql, Action<SqlParameterCollection>? bind)
    {
        List<BudgetRow> rows = _session.Query(sql, bind, ReadRow);
        if (rows.Count == 0)
        {
            return [];
        }

        Dictionary<Guid, Category> categories = _categories.GetAll().ToDictionary(category => category.Id);

        return rows.Select(row =>
        {
            if (!categories.TryGetValue(row.CategoryId, out Category? category))
            {
                throw new RepositoryException(
                    $"Ngân sách {row.Id} tham chiếu tới danh mục {row.CategoryId} không tồn tại.");
            }

            return new Budget(row.Id, category, row.Year, row.Month, row.Limit, row.WarningThreshold);
        }).ToList();
    }

    private static BudgetRow ReadRow(SqlDataReader reader)
    {
        return new BudgetRow(
            reader.ReadGuid("Id"),
            reader.ReadGuid("CategoryId"),
            reader.ReadInt("Year"),
            reader.ReadInt("Month"),
            reader.ReadDecimal("Limit"),
            reader.ReadDecimal("WarningThreshold"));
    }

    private static void Bind(SqlParameterCollection parameters, Budget budget)
    {
        parameters.AddGuid("@Id", budget.Id);
        parameters.AddGuid("@CategoryId", budget.Category.Id);
        parameters.AddInt("@Year", budget.Year);
        parameters.AddInt("@Month", budget.Month);
        parameters.AddDecimal("@Limit", budget.Limit);
        parameters.AddDecimal("@WarningThreshold", budget.WarningThreshold);
    }

    private sealed record BudgetRow(
        Guid Id, Guid CategoryId, int Year, int Month, decimal Limit, decimal WarningThreshold);
}
