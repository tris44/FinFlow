using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Services;

/// <summary>Điều chỉnh số dư cho khớp thực tế: ghi phần chênh lệch, không tính vào thu chi.</summary>
public class BalanceAdjustmentTests
{
    private readonly ServiceTestContext _context = new();
    private readonly Account _wallet;

    public BalanceAdjustmentTests()
    {
        _wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 500_000m);
    }

    [Fact]
    public void ActualHigher_RecordsAdjustUp_ForTheDifference()
    {
        Transaction t = _context.TransactionService.AdjustBalance(_wallet.Id, 650_000m, ServiceTestContext.SomeDay);

        Assert.Equal(650_000m, _wallet.Balance);
        Assert.Equal(TransactionKind.AdjustUp, t.Kind);
        Assert.Equal(150_000m, t.Amount);
        Assert.IsType<BalanceAdjustment>(t);
    }

    [Fact]
    public void ActualLower_RecordsAdjustDown()
    {
        Transaction t = _context.TransactionService.AdjustBalance(_wallet.Id, 420_000m, ServiceTestContext.SomeDay);

        Assert.Equal(420_000m, _wallet.Balance);
        Assert.Equal(TransactionKind.AdjustDown, t.Kind);
        Assert.Equal(80_000m, t.Amount);
    }

    [Fact]
    public void SameBalance_IsRejected_AndNothingStored()
    {
        Assert.Throws<DomainException>(() =>
            _context.TransactionService.AdjustBalance(_wallet.Id, 500_000m, ServiceTestContext.SomeDay));
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void CashCannotBeAdjustedBelowZero()
    {
        Assert.Throws<DomainException>(() =>
            _context.TransactionService.AdjustBalance(_wallet.Id, -1m, ServiceTestContext.SomeDay));
        Assert.Equal(500_000m, _wallet.Balance);
    }

    [Fact]
    public void Adjustment_IsNotCountedAsIncomeOrExpense_InMonthlyReport()
    {
        _context.TransactionService.AdjustBalance(_wallet.Id, 900_000m, ServiceTestContext.SomeDay);

        var summary = _context.ReportService.GetMonthlySummary(ServiceTestContext.SomeDay.Year, ServiceTestContext.SomeDay.Month);

        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpense);
    }

    [Fact]
    public void DeletingAdjustment_RestoresBalance()
    {
        Transaction t = _context.TransactionService.AdjustBalance(_wallet.Id, 300_000m, ServiceTestContext.SomeDay);

        _context.TransactionService.Delete(t.Id);

        Assert.Equal(500_000m, _wallet.Balance);
    }
}
