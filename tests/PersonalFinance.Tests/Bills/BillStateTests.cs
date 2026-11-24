using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Bills;

/// <summary>Máy trạng thái của hóa đơn (mẫu State): mỗi ô của bảng chuyển trạng thái là một test.</summary>
public class BillStateTests
{
    private static readonly DateOnly Due = new(2026, 11, 15);
    private static readonly Category Housing = new(Guid.NewGuid(), "Nhà ở", CategoryKind.Expense);
    private static readonly Account Bank = new BankAccount(Guid.NewGuid(), "Lương", 10_000_000m, "VCB");

    private static Bill NewBill(BillFrequency frequency = BillFrequency.Monthly, DateOnly? due = null)
    {
        return new Bill(Guid.NewGuid(), "Tiền điện", 500_000m, Housing, Bank, due ?? Due, frequency);
    }

    [Fact]
    public void NewBill_StartsPending()
    {
        Bill bill = NewBill();

        Assert.Equal(BillStatus.Pending, bill.Status);
        Assert.True(bill.CanPay);
        Assert.True(bill.CanCancel);
        Assert.Null(bill.PaidDate);
    }

    [Fact]
    public void Pending_OnDueDate_StaysPending()
    {
        Bill bill = NewBill();

        Assert.False(bill.RefreshOverdue(Due));
        Assert.Equal(BillStatus.Pending, bill.Status);
    }

    [Fact]
    public void Pending_DayAfterDueDate_BecomesOverdue()
    {
        Bill bill = NewBill();

        Assert.True(bill.RefreshOverdue(Due.AddDays(1)));
        Assert.Equal(BillStatus.Overdue, bill.Status);
    }

    [Fact]
    public void Overdue_CanStillBePaid()
    {
        Bill bill = NewBill();
        bill.RefreshOverdue(Due.AddDays(5));
        Guid paymentId = Guid.NewGuid();

        bill.MarkPaid(Due.AddDays(5), paymentId);

        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Equal(paymentId, bill.PaymentTransactionId);
    }

    [Fact]
    public void Pending_Cancel_BecomesCancelled()
    {
        Bill bill = NewBill();

        bill.Cancel();

        Assert.Equal(BillStatus.Cancelled, bill.Status);
        Assert.False(bill.CanPay);
    }

    [Fact]
    public void Paid_PayAgain_IsRejected()
    {
        Bill bill = NewBill();
        bill.MarkPaid(Due, Guid.NewGuid());

        DomainException error = Assert.Throws<DomainException>(() => bill.MarkPaid(Due, Guid.NewGuid()));
        Assert.Contains("đã được thanh toán", error.Message);
    }

    [Fact]
    public void Paid_Cancel_IsRejected()
    {
        Bill bill = NewBill();
        bill.MarkPaid(Due, Guid.NewGuid());

        Assert.Throws<DomainException>(bill.Cancel);
        Assert.Equal(BillStatus.Paid, bill.Status);
    }

    [Fact]
    public void Cancelled_Pay_IsRejected_AndNothingChanges()
    {
        Bill bill = NewBill();
        bill.Cancel();

        Assert.Throws<DomainException>(bill.EnsureCanPay);
        Assert.Throws<DomainException>(() => bill.MarkPaid(Due, Guid.NewGuid()));
        Assert.Equal(BillStatus.Cancelled, bill.Status);
        Assert.Null(bill.PaidDate);
    }

    [Fact]
    public void FinalStates_NeverBecomeOverdue()
    {
        Bill paid = NewBill();
        paid.MarkPaid(Due, Guid.NewGuid());
        Bill cancelled = NewBill();
        cancelled.Cancel();

        Assert.False(paid.RefreshOverdue(Due.AddYears(1)));
        Assert.False(cancelled.RefreshOverdue(Due.AddYears(1)));
    }

    [Theory]
    [InlineData(BillFrequency.Monthly, "2026-12-15")]
    [InlineData(BillFrequency.Quarterly, "2027-02-15")]
    [InlineData(BillFrequency.Yearly, "2027-11-15")]
    public void CreateNext_MovesDueDateByFrequency_AndStartsPending(BillFrequency frequency, string expected)
    {
        Bill bill = NewBill(frequency);

        Bill next = bill.CreateNext(Guid.NewGuid());

        Assert.Equal(DateOnly.Parse(expected), next.DueDate);
        Assert.Equal(BillStatus.Pending, next.Status);
        Assert.Equal(bill.Amount, next.Amount);
    }

    [Fact]
    public void CreateNext_EndOfMonth_ClampsToShorterMonth()
    {
        Bill bill = NewBill(due: new DateOnly(2027, 1, 31));

        Assert.Equal(new DateOnly(2027, 2, 28), bill.NextDueDate);
    }

    [Theory]
    [InlineData("", 100)]
    [InlineData("Điện", 0)]
    [InlineData("Điện", -5)]
    public void InvalidBill_IsRejected(string name, int amount)
    {
        Assert.Throws<DomainException>(() =>
            new Bill(Guid.NewGuid(), name, amount, Housing, Bank, Due, BillFrequency.Monthly));
    }

    [Fact]
    public void IncomeCategory_IsRejected()
    {
        var salary = new Category(Guid.NewGuid(), "Lương", CategoryKind.Income);

        Assert.Throws<DomainException>(() =>
            new Bill(Guid.NewGuid(), "Sai", 100m, salary, Bank, Due, BillFrequency.Monthly));
    }

    [Fact]
    public void Rehydrate_PaidWithoutPaidDate_IsRejected()
    {
        Assert.Throws<DomainException>(() => new Bill(
            Guid.NewGuid(), "Điện", 100m, Housing, Bank, Due, BillFrequency.Monthly,
            BillStatus.Paid, paidDate: null, paymentTransactionId: Guid.NewGuid()));
    }
}
