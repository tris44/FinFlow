using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Investments;

/// <summary>
/// Một loại tài sản đầu tư có giá thị trường (cổ phiếu, chứng chỉ quỹ, vàng).
/// Lớp trừu tượng: mỗi loại tự khai đơn vị tính và quy định về số lượng hợp lệ.
/// </summary>
public abstract class Asset
{
    protected Asset(string symbol, string name, decimal currentPrice)
    {
        if (string.IsNullOrWhiteSpace(symbol))
        {
            throw new DomainException("Mã tài sản không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tên tài sản không được để trống.");
        }

        Symbol = symbol.Trim().ToUpperInvariant();
        Name = name.Trim();
        CurrentPrice = EnsureValidPrice(currentPrice);
    }

    /// <summary>Mã ngắn để nhận diện, ví dụ "FPT", "SJC".</summary>
    public string Symbol { get; }

    public string Name { get; }

    /// <summary>Giá thị trường hiện tại của một đơn vị, do người dùng cập nhật.</summary>
    public decimal CurrentPrice { get; private set; }

    public abstract AssetKind Kind { get; }

    /// <summary>Đơn vị tính số lượng, ví dụ "cổ phiếu", "chỉ".</summary>
    public abstract string UnitName { get; }

    public void UpdatePrice(decimal newPrice)
    {
        CurrentPrice = EnsureValidPrice(newPrice);
    }

    /// <summary>
    /// Kiểm tra số lượng mua/bán. Mặc định chỉ cần lớn hơn 0;
    /// lớp con có thể ghi đè để siết thêm (cổ phiếu phải là số nguyên).
    /// </summary>
    public virtual void EnsureValidQuantity(decimal quantity)
    {
        if (quantity <= 0m)
        {
            throw new DomainException("Số lượng phải lớn hơn 0.");
        }
    }

    private static decimal EnsureValidPrice(decimal price)
    {
        if (price <= 0m)
        {
            throw new DomainException("Giá phải lớn hơn 0.");
        }

        return price;
    }
}
