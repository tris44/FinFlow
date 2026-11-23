using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho danh mục thu/chi trên bảng dbo.Categories.</summary>
internal sealed class SqlCategoryRepository : IRepository<Category>
{
    private const string SelectSql = "SELECT Id, Name, Kind FROM dbo.Categories";

    private readonly SqlServerSession _session;

    public SqlCategoryRepository(SqlServerSession session)
    {
        _session = session;
    }

    public IReadOnlyList<Category> GetAll()
    {
        return _session.Query(SelectSql + " ORDER BY Kind, Name;", null, ReadCategory);
    }

    public Category? FindById(Guid id)
    {
        return _session.Query(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id), ReadCategory)
            .FirstOrDefault();
    }

    public void Add(Category item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Categories (Id, Name, Kind) VALUES (@Id, @Name, @Kind);",
            p => Bind(p, item));
    }

    public void Update(Category item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Categories SET Name = @Name, Kind = @Kind WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy danh mục có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Categories WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private static Category ReadCategory(SqlDataReader reader)
    {
        return new Category(reader.ReadGuid("Id"), reader.ReadString("Name"), reader.ReadEnum<CategoryKind>("Kind"));
    }

    private static void Bind(SqlParameterCollection parameters, Category category)
    {
        parameters.AddGuid("@Id", category.Id);
        parameters.AddText("@Name", category.Name, 100);
        parameters.AddText("@Kind", category.Kind.ToString(), 10);
    }
}
