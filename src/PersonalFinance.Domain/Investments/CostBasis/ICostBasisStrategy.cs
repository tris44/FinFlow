namespace PersonalFinance.Domain.Investments.CostBasis;

/// <summary>
/// Mẫu Strategy: một cách tính giá vốn của phần tài sản đem bán.
/// <see cref="Holding"/> không tự tính mà nhờ đối tượng này, nên đổi cách tính không phải sửa Holding.
/// </summary>
public interface ICostBasisStrategy
{
    /// <summary>Tên hiển thị của phương pháp.</summary>
    string Name { get; }

    /// <summary>
    /// Tính giá vốn của <paramref name="quantity"/> đơn vị đem bán và các lô còn lại sau khi bán.
    /// Bên gọi bảo đảm số lượng bán không vượt tổng số lượng của các lô.
    /// </summary>
    CostBasisResult Sell(IReadOnlyList<Lot> lots, decimal quantity);
}
