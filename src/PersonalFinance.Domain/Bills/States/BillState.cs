using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Bills.States;

/// <summary>
/// Mẫu State (GoF): mỗi trạng thái của hóa đơn là một lớp riêng, tự quyết định
/// "ở trạng thái này thì được làm gì và chuyển sang đâu".
/// Lớp cha đặt mặc định là CẤM; lớp con chỉ ghi đè những việc nó cho phép.
/// Nhờ vậy <see cref="Bill"/> không cần chuỗi if/switch theo trạng thái.
/// </summary>
public abstract class BillState
{
    public abstract BillStatus Status { get; }

    /// <summary>Ở trạng thái này có được thanh toán không (dùng để bật/tắt nút trên giao diện).</summary>
    public virtual bool CanPay => false;

    /// <summary>Ở trạng thái này có được hủy không.</summary>
    public virtual bool CanCancel => false;

    /// <summary>Câu báo lỗi khi làm việc không được phép ở trạng thái này.</summary>
    protected abstract string RefusalReason { get; }

    /// <summary>Thanh toán: trả về trạng thái kế tiếp, hoặc ném lỗi nếu không được phép.</summary>
    public virtual BillState Pay()
    {
        throw new DomainException($"Không thể thanh toán: {RefusalReason}");
    }

    /// <summary>Hủy: trả về trạng thái kế tiếp, hoặc ném lỗi nếu không được phép.</summary>
    public virtual BillState Cancel()
    {
        throw new DomainException($"Không thể hủy: {RefusalReason}");
    }

    /// <summary>Thời gian trôi qua: có chuyển sang quá hạn không. Mặc định giữ nguyên.</summary>
    public virtual BillState CheckOverdue(DateOnly dueDate, DateOnly today)
    {
        return this;
    }

    /// <summary>Dựng lại đối tượng trạng thái từ giá trị đọc trong CSDL.</summary>
    public static BillState From(BillStatus status)
    {
        return status switch
        {
            BillStatus.Pending => PendingBillState.Instance,
            BillStatus.Overdue => OverdueBillState.Instance,
            BillStatus.Paid => PaidBillState.Instance,
            BillStatus.Cancelled => CancelledBillState.Instance,
            _ => throw new DomainException($"Trạng thái hóa đơn không hợp lệ: {status}."),
        };
    }
}
