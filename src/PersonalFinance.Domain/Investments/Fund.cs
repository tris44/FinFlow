namespace PersonalFinance.Domain.Investments;

/// <summary>Chứng chỉ quỹ. Được mua bán số lượng lẻ.</summary>
public class Fund : Asset
{
    public Fund(string symbol, string name, decimal currentPrice)
        : base(symbol, name, currentPrice)
    {
    }

    public override AssetKind Kind => AssetKind.Fund;

    public override string UnitName => "chứng chỉ quỹ";
}
