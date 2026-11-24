namespace PersonalFinance.Domain.Bills.States;

/// <summary>Đã thanh toán: trạng thái cuối. Không ghi đè Pay/Cancel nên mọi thao tác đều bị lớp cha từ chối.</summary>
public sealed class PaidBillState : BillState
{
    public static readonly PaidBillState Instance = new();

    private PaidBillState()
    {
    }

    public override BillStatus Status => BillStatus.Paid;

    protected override string RefusalReason => "hóa đơn đã được thanh toán rồi.";
}
