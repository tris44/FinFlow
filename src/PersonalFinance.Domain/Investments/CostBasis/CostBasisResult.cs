namespace PersonalFinance.Domain.Investments.CostBasis;

/// <summary>Kết quả tính giá vốn của một lần bán.</summary>
/// <param name="CostOfSold">Giá vốn của phần đã bán.</param>
/// <param name="RemainingLots">Các lô còn lại sau khi bán.</param>
public sealed record CostBasisResult(decimal CostOfSold, IReadOnlyList<Lot> RemainingLots);
