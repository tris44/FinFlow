using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho quy tắc tự phân loại trên bảng dbo.CategoryRules. Xoá hạng mục thì quy tắc của nó tự xoá theo (ON DELETE CASCADE).</summary>
internal sealed class SqlCategoryRuleRepository : IRepository<CategoryRule>
{
    private const string SelectSql = "SELECT Id, Keyword, CategoryId FROM dbo.CategoryRules";

    private readonly SqlServerSession _session;
    private readonly IRepository<Category> _categories;

    public SqlCategoryRuleRepository(SqlServerSession session, IRepository<Category> categories)
    {
        _session = session;
        _categories = categories;
    }

    public IReadOnlyList<CategoryRule> GetAll()
    {
        return Load(SelectSql + " ORDER BY Keyword;", null);
    }

    public CategoryRule? FindById(Guid id)
    {
        return Load(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id)).FirstOrDefault();
    }

    public void Add(CategoryRule item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.CategoryRules (Id, Keyword, CategoryId) VALUES (@Id, @Keyword, @CategoryId);",
            p => Bind(p, item));
    }

    public void Update(CategoryRule item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.CategoryRules SET Keyword = @Keyword, CategoryId = @CategoryId WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy quy tắc có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.CategoryRules WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private IReadOnlyList<CategoryRule> Load(string sql, Action<SqlParameterCollection>? bind)
    {
        List<(Guid Id, string Keyword, Guid CategoryId)> rows = _session.Query(
            sql, bind, r => (r.ReadGuid("Id"), r.ReadString("Keyword"), r.ReadGuid("CategoryId")));
        if (rows.Count == 0)
        {
            return [];
        }

        Dictionary<Guid, Category> categories = _categories.GetAll().ToDictionary(category => category.Id);
        return rows.Select(row => categories.TryGetValue(row.CategoryId, out Category? category)
                ? new CategoryRule(row.Id, row.Keyword, category)
                : throw new RepositoryException($"Quy tắc {row.Id} tham chiếu tới danh mục {row.CategoryId} không tồn tại."))
            .ToList();
    }

    private static void Bind(SqlParameterCollection parameters, CategoryRule rule)
    {
        parameters.AddGuid("@Id", rule.Id);
        parameters.AddText("@Keyword", rule.Keyword, CategoryRule.MaxKeywordLength);
        parameters.AddGuid("@CategoryId", rule.Category.Id);
    }
}
