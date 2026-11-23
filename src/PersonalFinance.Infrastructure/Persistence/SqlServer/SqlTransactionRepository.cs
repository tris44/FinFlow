using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Kho giao dịch trên bảng dbo.Transactions. Bảng chỉ lưu mã tài khoản/danh mục;
/// khi đọc ra, kho tra mã trong kho tài khoản và kho danh mục để dựng lại đúng đối tượng.
/// </summary>
internal sealed class SqlTransactionRepository : IRepository<Transaction>
{
    private const string SelectSql =
        "SELECT Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note FROM dbo.Transactions";

    private readonly SqlServerSession _session;
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Category> _categories;

    public SqlTransactionRepository(
        SqlServerSession session, IRepository<Account> accounts, IRepository<Category> categories)
    {
        _session = session;
        _accounts = accounts;
        _categories = categories;
    }

    public IReadOnlyList<Transaction> GetAll()
    {
        return Load(SelectSql + " ORDER BY [Date], Id;", null);
    }

    public Transaction? FindById(Guid id)
    {
        return Load(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id)).FirstOrDefault();
    }

    public void Add(Transaction item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) "
            + "VALUES (@Id, @Kind, @Date, @Amount, @AccountId, @CategoryId, @ToAccountId, @Note);",
            p => Bind(p, item));
    }

    public void Update(Transaction item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Transactions SET Kind = @Kind, [Date] = @Date, Amount = @Amount, AccountId = @AccountId, "
            + "CategoryId = @CategoryId, ToAccountId = @ToAccountId, Note = @Note WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy giao dịch có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Transactions WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    /// <summary>
    /// Đọc các dòng giao dịch trước, rồi lấy toàn bộ tài khoản và danh mục MỘT lần (2 truy vấn),
    /// thay vì truy vấn lại cho từng giao dịch (tránh lỗi hiệu năng "N+1 truy vấn").
    /// </summary>
    private IReadOnlyList<Transaction> Load(string sql, Action<SqlParameterCollection>? bind)
    {
        List<TransactionRow> rows = _session.Query(sql, bind, ReadRow);
        if (rows.Count == 0)
        {
            return [];
        }

        Dictionary<Guid, Account> accounts = _accounts.GetAll().ToDictionary(account => account.Id);
        Dictionary<Guid, Category> categories = _categories.GetAll().ToDictionary(category => category.Id);

        return rows.Select(row => ToTransaction(row, accounts, categories)).ToList();
    }

    private static Transaction ToTransaction(
        TransactionRow row, Dictionary<Guid, Account> accounts, Dictionary<Guid, Category> categories)
    {
        Account account = Lookup(accounts, row.AccountId, row.Id, "tài khoản");
        Account? toAccount = row.ToAccountId is Guid toId ? Lookup(accounts, toId, row.Id, "tài khoản đích") : null;
        Category? category = row.CategoryId is Guid categoryId
            ? Lookup(categories, categoryId, row.Id, "danh mục")
            : null;

        return TransactionFactory.Create(
            row.Kind, row.Id, row.Date, row.Amount, account, category, toAccount, row.Note);
    }

    private static T Lookup<T>(Dictionary<Guid, T> items, Guid id, Guid transactionId, string label)
    {
        return items.TryGetValue(id, out T? item)
            ? item
            : throw new RepositoryException($"Giao dịch {transactionId} tham chiếu tới {label} {id} không tồn tại.");
    }

    private static TransactionRow ReadRow(SqlDataReader reader)
    {
        return new TransactionRow(
            reader.ReadGuid("Id"),
            reader.ReadEnum<TransactionKind>("Kind"),
            reader.ReadDate("Date"),
            reader.ReadDecimal("Amount"),
            reader.ReadGuid("AccountId"),
            reader.ReadNullableGuid("CategoryId"),
            reader.ReadNullableGuid("ToAccountId"),
            reader.ReadString("Note"));
    }

    private static void Bind(SqlParameterCollection parameters, Transaction transaction)
    {
        parameters.AddGuid("@Id", transaction.Id);
        parameters.AddText("@Kind", transaction.Kind.ToString(), 10);
        parameters.AddDate("@Date", transaction.Date);
        parameters.AddDecimal("@Amount", transaction.Amount);
        parameters.AddGuid("@AccountId", transaction.MainAccount.Id);
        parameters.AddGuid("@CategoryId", transaction.Category?.Id);
        parameters.AddGuid("@ToAccountId", transaction.DestinationAccount?.Id);
        parameters.AddText("@Note", transaction.Note, 500);
    }

    /// <summary>Một dòng của bảng, đọc ra trước khi dựng thành đối tượng nghiệp vụ.</summary>
    private sealed record TransactionRow(
        Guid Id,
        TransactionKind Kind,
        DateOnly Date,
        decimal Amount,
        Guid AccountId,
        Guid? CategoryId,
        Guid? ToAccountId,
        string Note);
}
