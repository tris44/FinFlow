using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments;

namespace PersonalFinance.Domain.Factories;

/// <summary>Nơi duy nhất quyết định "loại nào thì tạo lớp nào" cho tài sản đầu tư.</summary>
public static class AssetFactory
{
    public static Asset Create(AssetKind kind, string symbol, string name, decimal currentPrice)
    {
        switch (kind)
        {
            case AssetKind.Stock:
                return new Stock(symbol, name, currentPrice);

            case AssetKind.Fund:
                return new Fund(symbol, name, currentPrice);

            case AssetKind.Gold:
                return new Gold(symbol, name, currentPrice);

            default:
                throw new DomainException($"Loại tài sản '{kind}' không được hỗ trợ.");
        }
    }
}
