using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

/// <summary>Lịch chi tiêu: tổng từng ngày khớp với tổng tháng, chuyển khoản không tính.</summary>
public class DailyTotalsTests
{
    private readonly ServiceTestContext _context = new();

    [Fact]
    public void GetDailyTotals_EveryDayOfMonth_SumsMatchMonthlySummary()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 5_000_000m);
        Account bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 0m, bankName: "BIDV");
        Category salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);

        _context.TransactionService.AddIncome(new DateOnly(2026, 10, 5), 9_000_000m, bank.Id, salary.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 5), 200_000m, wallet.Id, food.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 5), 300_000m, wallet.Id, food.Id);
        _context.TransactionService.AddTransfer(new DateOnly(2026, 10, 9), 1_000_000m, bank.Id, wallet.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 9, 30), 777_000m, wallet.Id, food.Id);

        IReadOnlyList<DailyTotal> days = _context.ReportService.GetDailyTotals(2026, 10);
        MonthlySummary month = _context.ReportService.GetMonthlySummary(2026, 10);

        Assert.Equal(31, days.Count);
        Assert.Equal(new DailyTotal(new DateOnly(2026, 10, 5), 9_000_000m, 500_000m, 3), days[4]);
        Assert.Equal(new DailyTotal(new DateOnly(2026, 10, 9), 0m, 0m, 1), days[8]); // chuyển khoản: có giao dịch, không thu chi
        Assert.Equal(month.TotalIncome, days.Sum(d => d.Income));
        Assert.Equal(month.TotalExpense, days.Sum(d => d.Expense));
    }

    [Fact]
    public void GetDailyTotals_February_HasRightNumberOfDays()
    {
        Assert.Equal(28, _context.ReportService.GetDailyTotals(2026, 2).Count);
        Assert.Equal(29, _context.ReportService.GetDailyTotals(2028, 2).Count);
    }
}
