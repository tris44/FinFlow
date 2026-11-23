using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho tài khoản trên bảng dbo.Accounts.</summary>
internal sealed class SqlAccountRepository : IRepository<Account>
{
    private const string SelectSql =
        "SELECT Id, Kind, Name, Balance, BankName, CreditLimit FROM dbo.Accounts";

    private readonly SqlServerSession _session;

    public SqlAccountRepository(SqlServerSession session)
    {
        _session = session;
    }

    public IReadOnlyList<Account> GetAll()
    {
        return _session.Query(SelectSql + " ORDER BY Name;", null, ReadAccount);
    }

    public Account? FindById(Guid id)
    {
        return _session.Query(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id), ReadAccount)
            .FirstOrDefault();
    }

    public void Add(Account item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) "
            + "VALUES (@Id, @Kind, @Name, @Balance, @BankName, @CreditLimit);",
            p => Bind(p, item));
    }

    public void Update(Account item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Accounts SET Kind = @Kind, Name = @Name, Balance = @Balance, "
            + "BankName = @BankName, CreditLimit = @CreditLimit WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy tài khoản có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Accounts WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private static Account ReadAccount(SqlDataReader reader)
    {
        return AccountFactory.Create(
            reader.ReadEnum<AccountKind>("Kind"),
            reader.ReadGuid("Id"),
            reader.ReadString("Name"),
            reader.ReadDecimal("Balance"),
            reader.ReadNullableString("BankName"),
            reader.ReadNullableDecimal("CreditLimit"));
    }

    private static void Bind(SqlParameterCollection parameters, Account account)
    {
        parameters.AddGuid("@Id", account.Id);
        parameters.AddText("@Kind", account.Kind.ToString(), 20);
        parameters.AddText("@Name", account.Name, 100);
        parameters.AddDecimal("@Balance", account.Balance);

        // Ranh giới lưu trữ: phải biết loại cụ thể để biết cột riêng nào có giá trị.
        parameters.AddText("@BankName", (account as BankAccount)?.BankName, 100);
        parameters.AddDecimal("@CreditLimit", (account as CreditAccount)?.CreditLimit);
    }
}
