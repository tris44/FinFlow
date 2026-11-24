namespace PersonalFinance.Domain.Bills.States;

/// <summary>Chờ thanh toán: được trả, được hủy, và tự chuyển sang Quá hạn khi qua ngày đến hạn.</summary>
public sealed class PendingBillState : BillState
{
    public static readonly PendingBillState Instance = new();

    private PendingBillState()
    {
    }

    public override BillStatus Status => BillStatus.Pending;

    public override bool CanPay => true;

    public override bool CanCancel => true;

    protected override string RefusalReason => "hóa đơn đang chờ thanh toán.";

    public override BillState Pay()
    {
        return PaidBillState.Instance;
    }

    public override BillState Cancel()
    {
        return CancelledBillState.Instance;
    }

    /// <summary>Quy tắc: đúng ngày đến hạn vẫn là Chờ thanh toán; từ ngày hôm sau mới là Quá hạn.</summary>
    public override BillState CheckOverdue(DateOnly dueDate, DateOnly today)
    {
        return today > dueDate ? OverdueBillState.Instance : this;
    }
}
