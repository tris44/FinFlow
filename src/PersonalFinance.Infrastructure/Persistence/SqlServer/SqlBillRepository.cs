using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho hóa đơn định kỳ trên bảng dbo.Bills. Trạng thái lưu dạng chữ ("Pending", "Paid"...).</summary>
internal sealed class SqlBillRepository : IRepository<Bill>
{
    private const string SelectSql =
        "SELECT Id, Name, Amount, CategoryId, AccountId, DueDate, Frequency, Status, PaidDate, PaymentTransactionId "
        + "FROM dbo.Bills";

    private readonly SqlServerSession _session;
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Category> _categories;

    public SqlBillRepository(SqlServerSession session, IRepository<Account> accounts, IRepository<Category> categories)
    {
        _session = session;
        _accounts = accounts;
        _categories = categories;
    }

    public IReadOnlyList<Bill> GetAll()
    {
        return Load(SelectSql + " ORDER BY DueDate, Id;", null);
    }

    public Bill? FindById(Guid id)
    {
        return Load(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id)).FirstOrDefault();
    }

    public void Add(Bill item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Bills (Id, Name, Amount, CategoryId, AccountId, DueDate, Frequency, Status, PaidDate, "
            + "PaymentTransactionId) VALUES (@Id, @Name, @Amount, @CategoryId, @AccountId, @DueDate, @Frequency, "
            + "@Status, @PaidDate, @PaymentTransactionId);",
            p => Bind(p, item));
    }

    public void Update(Bill item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Bills SET Name = @Name, Amount = @Amount, CategoryId = @CategoryId, AccountId = @AccountId, "
            + "DueDate = @DueDate, Frequency = @Frequency, Status = @Status, PaidDate = @PaidDate, "
            + "PaymentTransactionId = @PaymentTransactionId WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy hóa đơn có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Bills WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private IReadOnlyList<Bill> Load(string sql, Action<SqlParameterCollection>? bind)
    {
        List<BillRow> rows = _session.Query(sql, bind, ReadRow);
        if (rows.Count == 0)
        {
            return [];
        }

        // Nạp tài khoản và danh mục một lần rồi tra bằng Dictionary, tránh truy vấn lặp (N+1).
        Dictionary<Guid, Account> accounts = _accounts.GetAll().ToDictionary(account => account.Id);
        Dictionary<Guid, Category> categories = _categories.GetAll().ToDictionary(category => category.Id);

        return rows.Select(row =>
        {
            if (!accounts.TryGetValue(row.AccountId, out Account? account)
                || !categories.TryGetValue(row.CategoryId, out Category? category))
            {
                throw new RepositoryException($"Hóa đơn {row.Id} tham chiếu tới tài khoản hoặc danh mục không tồn tại.");
            }

            return new Bill(
                row.Id, row.Name, row.Amount, category, account, row.DueDate, row.Frequency,
                row.Status, row.PaidDate, row.PaymentTransactionId);
        }).ToList();
    }

    private static BillRow ReadRow(SqlDataReader reader)
    {
        int paidDateOrdinal = reader.GetOrdinal("PaidDate");
        DateOnly? paidDate = reader.IsDBNull(paidDateOrdinal)
            ? null
            : DateOnly.FromDateTime(reader.GetDateTime(paidDateOrdinal));

        return new BillRow(
            reader.ReadGuid("Id"),
            reader.ReadString("Name"),
            reader.ReadDecimal("Amount"),
            reader.ReadGuid("CategoryId"),
            reader.ReadGuid("AccountId"),
            reader.ReadDate("DueDate"),
            reader.ReadEnum<BillFrequency>("Frequency"),
            reader.ReadEnum<BillStatus>("Status"),
            paidDate,
            reader.ReadNullableGuid("PaymentTransactionId"));
    }

    private static void Bind(SqlParameterCollection parameters, Bill bill)
    {
        parameters.AddGuid("@Id", bill.Id);
        parameters.AddText("@Name", bill.Name, Bill.MaxNameLength);
        parameters.AddDecimal("@Amount", bill.Amount);
        parameters.AddGuid("@CategoryId", bill.Category.Id);
        parameters.AddGuid("@AccountId", bill.Account.Id);
        parameters.AddDate("@DueDate", bill.DueDate);
        parameters.AddText("@Frequency", bill.Frequency.ToString(), 10);
        parameters.AddText("@Status", bill.Status.ToString(), 10);
        parameters.AddNullableDate("@PaidDate", bill.PaidDate);
        parameters.AddGuid("@PaymentTransactionId", bill.PaymentTransactionId);
    }

    private sealed record BillRow(
        Guid Id,
        string Name,
        decimal Amount,
        Guid CategoryId,
        Guid AccountId,
        DateOnly DueDate,
        BillFrequency Frequency,
        BillStatus Status,
        DateOnly? PaidDate,
        Guid? PaymentTransactionId);
}
