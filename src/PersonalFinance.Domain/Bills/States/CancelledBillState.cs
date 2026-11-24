namespace PersonalFinance.Domain.Bills.States;

/// <summary>Đã hủy: trạng thái cuối, không thanh toán hay hủy lại được.</summary>
public sealed class CancelledBillState : BillState
{
    public static readonly CancelledBillState Instance = new();

    private CancelledBillState()
    {
    }

    public override BillStatus Status => BillStatus.Cancelled;

    protected override string RefusalReason => "hóa đơn đã bị hủy.";
}
