namespace PersonalFinance.Domain.Bills.States;

/// <summary>Quá hạn: vẫn được trả (trả muộn) hoặc hủy; không tự quay về Chờ thanh toán.</summary>
public sealed class OverdueBillState : BillState
{
    public static readonly OverdueBillState Instance = new();

    private OverdueBillState()
    {
    }

    public override BillStatus Status => BillStatus.Overdue;

    public override bool CanPay => true;

    public override bool CanCancel => true;

    protected override string RefusalReason => "hóa đơn đang quá hạn.";

    public override BillState Pay()
    {
        return PaidBillState.Instance;
    }

    public override BillState Cancel()
    {
        return CancelledBillState.Instance;
    }
}
