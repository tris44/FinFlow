using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Investments;

/// <summary>Cổ phiếu. Chỉ giao dịch số lượng nguyên.</summary>
public class Stock : Asset
{
    public Stock(string symbol, string name, decimal currentPrice)
        : base(symbol, name, currentPrice)
    {
    }

    public override AssetKind Kind => AssetKind.Stock;

    public override string UnitName => "cổ phiếu";

    /// <summary>Ghi đè: ngoài quy định chung, số lượng cổ phiếu phải là số nguyên.</summary>
    public override void EnsureValidQuantity(decimal quantity)
    {
        base.EnsureValidQuantity(quantity);

        if (quantity != decimal.Truncate(quantity))
        {
            throw new DomainException("Số lượng cổ phiếu phải là số nguyên.");
        }
    }
}
