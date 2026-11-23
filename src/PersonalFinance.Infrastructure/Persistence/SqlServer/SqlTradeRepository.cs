using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Kho lệnh mua/bán trên bảng dbo.Trades (bảng liên kết Tài khoản – Tài sản).</summary>
internal sealed class SqlTradeRepository : IRepository<Trade>
{
    private const string SelectSql =
        "SELECT Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit FROM dbo.Trades";

    private readonly SqlServerSession _session;
    private readonly IRepository<Holding> _holdings;
    private readonly IRepository<Account> _accounts;

    public SqlTradeRepository(SqlServerSession session, IRepository<Holding> holdings, IRepository<Account> accounts)
    {
        _session = session;
        _holdings = holdings;
        _accounts = accounts;
    }

    public IReadOnlyList<Trade> GetAll()
    {
        return Load(SelectSql + " ORDER BY [Date], Id;", null);
    }

    public Trade? FindById(Guid id)
    {
        return Load(SelectSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id)).FirstOrDefault();
    }

    public void Add(Trade item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.NonQuery(
            "INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) "
            + "VALUES (@Id, @Date, @Side, @HoldingId, @AccountId, @Quantity, @UnitPrice, @RealizedProfit);",
            p => Bind(p, item));
    }

    public void Update(Trade item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int affected = _session.NonQuery(
            "UPDATE dbo.Trades SET [Date] = @Date, Side = @Side, HoldingId = @HoldingId, AccountId = @AccountId, "
            + "Quantity = @Quantity, UnitPrice = @UnitPrice, RealizedProfit = @RealizedProfit WHERE Id = @Id;",
            p => Bind(p, item));

        if (affected == 0)
        {
            throw new InvalidOperationException($"Không tìm thấy lệnh có mã {item.Id} để cập nhật.");
        }
    }

    public void Remove(Guid id)
    {
        _session.NonQuery("DELETE FROM dbo.Trades WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private IReadOnlyList<Trade> Load(string sql, Action<SqlParameterCollection>? bind)
    {
        List<TradeRow> rows = _session.Query(sql, bind, ReadRow);
        if (rows.Count == 0)
        {
            return [];
        }

        Dictionary<Guid, Holding> holdings = _holdings.GetAll().ToDictionary(holding => holding.Id);
        Dictionary<Guid, Account> accounts = _accounts.GetAll().ToDictionary(account => account.Id);

        return rows.Select(row =>
        {
            if (!holdings.TryGetValue(row.HoldingId, out Holding? holding)
                || !accounts.TryGetValue(row.AccountId, out Account? account))
            {
                throw new RepositoryException($"Lệnh {row.Id} tham chiếu tới tài sản hoặc tài khoản không tồn tại.");
            }

            return new Trade(
                row.Id, row.Date, row.Side, holding, account, row.Quantity, row.UnitPrice, row.RealizedProfit);
        }).ToList();
    }

    private static TradeRow ReadRow(SqlDataReader reader)
    {
        return new TradeRow(
            reader.ReadGuid("Id"),
            reader.ReadDate("Date"),
            reader.ReadEnum<TradeSide>("Side"),
            reader.ReadGuid("HoldingId"),
            reader.ReadGuid("AccountId"),
            reader.ReadDecimal("Quantity"),
            reader.ReadDecimal("UnitPrice"),
            reader.ReadDecimal("RealizedProfit"));
    }

    private static void Bind(SqlParameterCollection parameters, Trade trade)
    {
        parameters.AddGuid("@Id", trade.Id);
        parameters.AddDate("@Date", trade.Date);
        parameters.AddText("@Side", trade.Side.ToString(), 4);
        parameters.AddGuid("@HoldingId", trade.Holding.Id);
        parameters.AddGuid("@AccountId", trade.Account.Id);
        parameters.AddDecimal("@Quantity", trade.Quantity);
        parameters.AddDecimal("@UnitPrice", trade.UnitPrice);
        parameters.AddDecimal("@RealizedProfit", trade.RealizedProfit);
    }

    private sealed record TradeRow(
        Guid Id,
        DateOnly Date,
        TradeSide Side,
        Guid HoldingId,
        Guid AccountId,
        decimal Quantity,
        decimal UnitPrice,
        decimal RealizedProfit);
}
