using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Investments;

/// <summary>Một lô mua: mua ngày nào, còn bao nhiêu đơn vị, giá vốn mỗi đơn vị. Bất biến sau khi tạo.</summary>
public sealed class Lot
{
    public Lot(DateOnly date, decimal quantity, decimal unitCost)
    {
        if (quantity <= 0m)
        {
            throw new DomainException("Số lượng của lô mua phải lớn hơn 0.");
        }

        if (unitCost <= 0m)
        {
            throw new DomainException("Giá vốn của lô mua phải lớn hơn 0.");
        }

        Date = date;
        Quantity = quantity;
        UnitCost = unitCost;
    }

    public DateOnly Date { get; }

    public decimal Quantity { get; }

    public decimal UnitCost { get; }

    /// <summary>Tổng giá vốn của lô.</summary>
    public decimal TotalCost => Quantity * UnitCost;
}
