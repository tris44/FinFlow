namespace PersonalFinance.Domain.Bills;

/// <summary>Bốn trạng thái của một hóa đơn (mỗi kỳ là một hóa đơn).</summary>
public enum BillStatus
{
    /// <summary>Chờ thanh toán: chưa trả và chưa tới quá hạn.</summary>
    Pending,

    /// <summary>Quá hạn: đã qua ngày đến hạn mà chưa trả. Vẫn trả được (trả muộn).</summary>
    Overdue,

    /// <summary>Đã thanh toán: trạng thái cuối, không đổi được nữa.</summary>
    Paid,

    /// <summary>Đã hủy: ngừng hóa đơn này, không tạo kỳ sau. Trạng thái cuối.</summary>
    Cancelled,
}
