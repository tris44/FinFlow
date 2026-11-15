namespace PersonalFinance.Domain.Investments;

/// <summary>Vàng, tính theo chỉ. Được mua bán số lượng lẻ.</summary>
public class Gold : Asset
{
    public Gold(string symbol, string name, decimal currentPrice)
        : base(symbol, name, currentPrice)
    {
    }

    public override AssetKind Kind => AssetKind.Gold;

    public override string UnitName => "chỉ";
}
