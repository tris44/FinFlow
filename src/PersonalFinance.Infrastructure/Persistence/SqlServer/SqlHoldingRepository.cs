using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Kho vị thế đầu tư trên hai bảng dbo.Holdings (tài sản) và dbo.Lots (các lô mua).
/// Lưu một vị thế = ghi dòng tài sản và thay toàn bộ các lô của nó, trong cùng một giao dịch CSDL.
/// </summary>
internal sealed class SqlHoldingRepository : IRepository<Holding>
{
    private const string SelectHoldingsSql =
        "SELECT Id, AssetKind, Symbol, Name, CurrentPrice FROM dbo.Holdings";

    private const string SelectLotsSql =
        "SELECT HoldingId, [Date], Quantity, UnitCost FROM dbo.Lots";

    private readonly SqlServerSession _session;

    public SqlHoldingRepository(SqlServerSession session)
    {
        _session = session;
    }

    public IReadOnlyList<Holding> GetAll()
    {
        List<HoldingRow> holdings = _session.Query(SelectHoldingsSql + " ORDER BY Symbol;", null, ReadHolding);
        List<LotRow> lots = _session.Query(SelectLotsSql + " ORDER BY [Date], Id;", null, ReadLot);

        ILookup<Guid, LotRow> lotsByHolding = lots.ToLookup(lot => lot.HoldingId);
        return holdings.Select(row => ToHolding(row, lotsByHolding[row.Id])).ToList();
    }

    public Holding? FindById(Guid id)
    {
        HoldingRow? row = _session
            .Query(SelectHoldingsSql + " WHERE Id = @Id;", p => p.AddGuid("@Id", id), ReadHolding)
            .FirstOrDefault();

        if (row is null)
        {
            return null;
        }

        List<LotRow> lots = _session.Query(
            SelectLotsSql + " WHERE HoldingId = @Id ORDER BY [Date], Id;", p => p.AddGuid("@Id", id), ReadLot);

        return ToHolding(row, lots);
    }

    public void Add(Holding item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.InTransaction(() =>
        {
            _session.NonQuery(
                "INSERT INTO dbo.Holdings (Id, AssetKind, Symbol, Name, CurrentPrice) "
                + "VALUES (@Id, @AssetKind, @Symbol, @Name, @CurrentPrice);",
                p => BindHolding(p, item));
            InsertLots(item);
        });
    }

    public void Update(Holding item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _session.InTransaction(() =>
        {
            int affected = _session.NonQuery(
                "UPDATE dbo.Holdings SET AssetKind = @AssetKind, Symbol = @Symbol, Name = @Name, "
                + "CurrentPrice = @CurrentPrice WHERE Id = @Id;",
                p => BindHolding(p, item));

            if (affected == 0)
            {
                throw new InvalidOperationException($"Không tìm thấy tài sản có mã {item.Id} để cập nhật.");
            }

            // Các lô thay đổi sau mỗi lần mua/bán: xoá hết lô cũ rồi ghi lại danh sách lô hiện tại.
            _session.NonQuery("DELETE FROM dbo.Lots WHERE HoldingId = @Id;", p => p.AddGuid("@Id", item.Id));
            InsertLots(item);
        });
    }

    public void Remove(Guid id)
    {
        // Các lô bị xoá theo nhờ ON DELETE CASCADE.
        _session.NonQuery("DELETE FROM dbo.Holdings WHERE Id = @Id;", p => p.AddGuid("@Id", id));
    }

    private void InsertLots(Holding holding)
    {
        foreach (Lot lot in holding.Lots)
        {
            _session.NonQuery(
                "INSERT INTO dbo.Lots (HoldingId, [Date], Quantity, UnitCost) "
                + "VALUES (@HoldingId, @Date, @Quantity, @UnitCost);",
                p =>
                {
                    p.AddGuid("@HoldingId", holding.Id);
                    p.AddDate("@Date", lot.Date);
                    p.AddDecimal("@Quantity", lot.Quantity);
                    p.AddDecimal("@UnitCost", lot.UnitCost);
                });
        }
    }

    private static Holding ToHolding(HoldingRow row, IEnumerable<LotRow> lots)
    {
        Asset asset = AssetFactory.Create(row.Kind, row.Symbol, row.Name, row.CurrentPrice);
        return new Holding(row.Id, asset, lots.Select(lot => new Lot(lot.Date, lot.Quantity, lot.UnitCost)));
    }

    private static HoldingRow ReadHolding(SqlDataReader reader)
    {
        return new HoldingRow(
            reader.ReadGuid("Id"),
            reader.ReadEnum<AssetKind>("AssetKind"),
            reader.ReadString("Symbol"),
            reader.ReadString("Name"),
            reader.ReadDecimal("CurrentPrice"));
    }

    private static LotRow ReadLot(SqlDataReader reader)
    {
        return new LotRow(
            reader.ReadGuid("HoldingId"),
            reader.ReadDate("Date"),
            reader.ReadDecimal("Quantity"),
            reader.ReadDecimal("UnitCost"));
    }

    private static void BindHolding(SqlParameterCollection parameters, Holding holding)
    {
        parameters.AddGuid("@Id", holding.Id);
        parameters.AddText("@AssetKind", holding.Asset.Kind.ToString(), 10);
        parameters.AddText("@Symbol", holding.Asset.Symbol, 20);
        parameters.AddText("@Name", holding.Asset.Name, 100);
        parameters.AddDecimal("@CurrentPrice", holding.Asset.CurrentPrice);
    }

    private sealed record HoldingRow(Guid Id, AssetKind Kind, string Symbol, string Name, decimal CurrentPrice);

    private sealed record LotRow(Guid HoldingId, DateOnly Date, decimal Quantity, decimal UnitCost);
}
