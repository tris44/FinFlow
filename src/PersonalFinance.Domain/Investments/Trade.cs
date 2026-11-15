using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Investments;

/// <summary>
/// Một lệnh mua hoặc bán đã thực hiện. Chỉ để ghi lại lịch sử, không sửa được sau khi tạo.
/// </summary>
public class Trade : IEntity
{
    public Trade(
        Guid id,
        DateOnly date,
        TradeSide side,
        Holding holding,
        Account account,
        decimal quantity,
        decimal unitPrice,
        decimal realizedProfit = 0m)
    {
        ArgumentNullException.ThrowIfNull(holding);
        ArgumentNullException.ThrowIfNull(account);

        if (id == Guid.Empty)
        {
            throw new DomainException("Mã lệnh không hợp lệ.");
        }

        if (quantity <= 0m || unitPrice <= 0m)
        {
            throw new DomainException("Số lượng và giá của lệnh phải lớn hơn 0.");
        }

        if (side == TradeSide.Buy && realizedProfit != 0m)
        {
            throw new DomainException("Lệnh mua không có lãi/lỗ đã thực hiện.");
        }

        Id = id;
        Date = date;
        Side = side;
        Holding = holding;
        Account = account;
        Quantity = quantity;
        UnitPrice = unitPrice;
        RealizedProfit = realizedProfit;
    }

    public Guid Id { get; }

    public DateOnly Date { get; }

    public TradeSide Side { get; }

    /// <summary>Vị thế được mua thêm hoặc bán bớt.</summary>
    public Holding Holding { get; }

    /// <summary>Tài khoản tiền bị trừ (mua) hoặc được cộng (bán).</summary>
    public Account Account { get; }

    public decimal Quantity { get; }

    public decimal UnitPrice { get; }

    /// <summary>Lãi/lỗ đã thực hiện của lệnh bán; lệnh mua luôn bằng 0.</summary>
    public decimal RealizedProfit { get; }

    /// <summary>Tổng tiền của lệnh.</summary>
    public decimal Total => Quantity * UnitPrice;
}
