namespace PersonalFinance.Domain.Entities;

/// <summary>Loại giao dịch, lưu xuống CSDL bằng tên và dùng để tạo lại đúng lớp con khi đọc lên.</summary>
public enum TransactionKind
{
    Income,
    Expense,
    Transfer,

    /// <summary>Điều chỉnh tăng số dư cho khớp thực tế (không tính là khoản thu).</summary>
    AdjustUp,

    /// <summary>Điều chỉnh giảm số dư cho khớp thực tế (không tính là khoản chi).</summary>
    AdjustDown,
}
