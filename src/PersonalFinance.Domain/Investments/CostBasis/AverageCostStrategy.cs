namespace PersonalFinance.Domain.Investments.CostBasis;

/// <summary>
/// Bình quân gia quyền: mọi đơn vị có cùng một giá vốn bằng tổng tiền đã mua chia tổng số lượng.
/// </summary>
public sealed class AverageCostStrategy : ICostBasisStrategy
{
    public string Name => "Bình quân gia quyền";

    public CostBasisResult Sell(IReadOnlyList<Lot> lots, decimal quantity)
    {
        decimal totalQuantity = lots.Sum(lot => lot.Quantity);
        decimal totalCost = lots.Sum(lot => lot.TotalCost);
        decimal averageCost = totalCost / totalQuantity;

        decimal remainingQuantity = totalQuantity - quantity;
        if (remainingQuantity == 0m)
        {
            return new CostBasisResult(totalCost, []);
        }

        // Phần còn lại gộp thành một lô duy nhất mang giá bình quân.
        DateOnly earliestDate = lots.Min(lot => lot.Date);
        var remaining = new Lot(earliestDate, remainingQuantity, averageCost);

        return new CostBasisResult(averageCost * quantity, [remaining]);
    }
}
