namespace PersonalFinance.Domain.Investments.CostBasis;

/// <summary>
/// Nhập trước xuất trước (FIFO): bán thì coi như bán các lô mua sớm nhất trước.
/// </summary>
public sealed class FifoCostStrategy : ICostBasisStrategy
{
    public string Name => "Nhập trước xuất trước (FIFO)";

    public CostBasisResult Sell(IReadOnlyList<Lot> lots, decimal quantity)
    {
        decimal stillToSell = quantity;
        decimal costOfSold = 0m;
        var remaining = new List<Lot>();

        foreach (Lot lot in lots.OrderBy(lot => lot.Date))
        {
            if (stillToSell == 0m)
            {
                remaining.Add(lot);
                continue;
            }

            decimal taken = Math.Min(lot.Quantity, stillToSell);
            costOfSold += taken * lot.UnitCost;
            stillToSell -= taken;

            if (taken < lot.Quantity)
            {
                remaining.Add(new Lot(lot.Date, lot.Quantity - taken, lot.UnitCost));
            }
        }

        return new CostBasisResult(costOfSold, remaining);
    }
}
