using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments.CostBasis;

namespace PersonalFinance.Domain.Investments;

/// <summary>
/// Vị thế đang nắm giữ của một tài sản: gồm các lô đã mua và chưa bán hết.
/// Holding sở hữu các lô của nó (quan hệ hợp thành): lô không tồn tại bên ngoài Holding.
/// </summary>
public class Holding : IEntity
{
    private List<Lot> _lots;

    public Holding(Guid id, Asset asset, IEnumerable<Lot>? lots = null)
    {
        ArgumentNullException.ThrowIfNull(asset);

        if (id == Guid.Empty)
        {
            throw new DomainException("Mã vị thế không hợp lệ.");
        }

        Id = id;
        Asset = asset;
        _lots = lots?.ToList() ?? [];
    }

    public Guid Id { get; }

    public Asset Asset { get; }

    public IReadOnlyList<Lot> Lots => _lots;

    /// <summary>Tổng số lượng đang nắm giữ.</summary>
    public decimal Quantity => _lots.Sum(lot => lot.Quantity);

    /// <summary>Tổng giá vốn của phần đang nắm giữ.</summary>
    public decimal CostBasis => _lots.Sum(lot => lot.TotalCost);

    /// <summary>Giá vốn bình quân mỗi đơn vị (0 nếu không còn nắm giữ).</summary>
    public decimal AverageCost => Quantity == 0m ? 0m : CostBasis / Quantity;

    /// <summary>Giá trị theo giá thị trường hiện tại.</summary>
    public decimal MarketValue => Quantity * Asset.CurrentPrice;

    /// <summary>Lãi/lỗ chưa thực hiện: giá trị thị trường trừ giá vốn.</summary>
    public decimal UnrealizedProfit => MarketValue - CostBasis;

    /// <summary>Mua thêm: tạo một lô mới.</summary>
    public void Buy(DateOnly date, decimal quantity, decimal unitPrice)
    {
        Asset.EnsureValidQuantity(quantity);
        EnsureNotInFuture(date);

        _lots.Add(new Lot(date, quantity, unitPrice));
    }

    /// <summary>
    /// Bán bớt. Quy tắc nghiệp vụ: không bán quá số lượng đang nắm giữ.
    /// Giá vốn của phần bán do <paramref name="strategy"/> quyết định.
    /// </summary>
    /// <returns>Lãi/lỗ đã thực hiện của lần bán: tiền bán trừ giá vốn phần đã bán.</returns>
    public decimal Sell(DateOnly date, decimal quantity, decimal unitPrice, ICostBasisStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        Asset.EnsureValidQuantity(quantity);
        EnsureNotInFuture(date);

        if (unitPrice <= 0m)
        {
            throw new DomainException("Giá bán phải lớn hơn 0.");
        }

        if (quantity > Quantity)
        {
            throw new DomainException(
                $"Không thể bán {quantity:N2} {Asset.UnitName} {Asset.Symbol}: chỉ đang nắm giữ {Quantity:N2}.");
        }

        CostBasisResult result = strategy.Sell(_lots, quantity);
        _lots = result.RemainingLots.ToList();

        return (quantity * unitPrice) - result.CostOfSold;
    }

    private static void EnsureNotInFuture(DateOnly date)
    {
        if (date > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new DomainException("Ngày giao dịch không được ở tương lai.");
        }
    }
}
