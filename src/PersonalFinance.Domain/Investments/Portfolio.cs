namespace PersonalFinance.Domain.Investments;

/// <summary>
/// Danh mục đầu tư: tập hợp các vị thế để tính tổng.
/// Portfolio chỉ gom các Holding lại (quan hệ kết tập): Holding vẫn tồn tại độc lập trong kho.
/// </summary>
public class Portfolio
{
    private readonly List<Holding> _holdings;

    public Portfolio(IEnumerable<Holding> holdings)
    {
        ArgumentNullException.ThrowIfNull(holdings);
        _holdings = holdings.ToList();
    }

    public IReadOnlyList<Holding> Holdings => _holdings;

    public decimal TotalMarketValue => _holdings.Sum(holding => holding.MarketValue);

    public decimal TotalCostBasis => _holdings.Sum(holding => holding.CostBasis);

    public decimal TotalUnrealizedProfit => TotalMarketValue - TotalCostBasis;

    /// <summary>Tỉ trọng (0 đến 1) của từng loại tài sản theo giá trị thị trường.</summary>
    public IReadOnlyDictionary<AssetKind, decimal> GetAllocation()
    {
        var allocation = new Dictionary<AssetKind, decimal>();
        decimal total = TotalMarketValue;

        if (total == 0m)
        {
            return allocation;
        }

        foreach (Holding holding in _holdings)
        {
            AssetKind kind = holding.Asset.Kind;
            allocation[kind] = allocation.GetValueOrDefault(kind) + (holding.MarketValue / total);
        }

        return allocation;
    }
}
