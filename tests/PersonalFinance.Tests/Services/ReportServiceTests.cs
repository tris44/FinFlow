using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

public class ReportServiceTests
{
    private readonly ServiceTestContext _context = new();

    [Fact]
    public void GetMonthlySummary_TotalsIncomeAndExpenseOfThatMonthOnly()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 5_000_000m);
        Account bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 0m, bankName: "BIDV");
        Category salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        Category transport = _context.CategoryService.Create("Đi lại", CategoryKind.Expense);

        _context.TransactionService.AddIncome(new DateOnly(2026, 10, 5), 9_000_000m, bank.Id, salary.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 6), 200_000m, wallet.Id, food.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 7), 300_000m, wallet.Id, food.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 8), 900_000m, wallet.Id, transport.Id);
        _context.TransactionService.AddTransfer(new DateOnly(2026, 10, 9), 1_000_000m, bank.Id, wallet.Id);
        _context.TransactionService.AddExpense(new DateOnly(2026, 9, 30), 777_000m, wallet.Id, food.Id);

        MonthlySummary summary = _context.ReportService.GetMonthlySummary(2026, 10);

        Assert.Equal(9_000_000m, summary.TotalIncome);
        Assert.Equal(1_400_000m, summary.TotalExpense);
        Assert.Equal(7_600_000m, summary.Net);
        Assert.Equal(2, summary.ExpensesByCategory.Count);
        Assert.Equal(new CategoryTotal("Đi lại", 900_000m), summary.ExpensesByCategory[0]);
        Assert.Equal(new CategoryTotal("Ăn uống", 500_000m), summary.ExpensesByCategory[1]);
    }

    [Fact]
    public void GetMonthlySummary_EmptyMonth_ReturnsZeros()
    {
        MonthlySummary summary = _context.ReportService.GetMonthlySummary(2026, 1);

        Assert.Equal(0m, summary.TotalIncome);
        Assert.Equal(0m, summary.TotalExpense);
        Assert.Empty(summary.ExpensesByCategory);
    }

    [Fact]
    public void GetNetWorth_AddsCashAndInvestmentsAtMarketValue()
    {
        Account bank = _context.AccountService.Create(AccountKind.Bank, "Đầu tư", 10_000_000m, bankName: "BIDV");
        _context.AccountService.Create(AccountKind.Credit, "Visa", -500_000m, creditLimit: 5_000_000m);
        Holding fpt = _context.PortfolioService.AddAsset(AssetKind.Stock, "FPT", "FPT Corp", 10_000m);
        _context.PortfolioService.Buy(fpt.Id, bank.Id, new DateOnly(2026, 1, 10), 200m, 10_000m);
        _context.PortfolioService.Sell(fpt.Id, bank.Id, new DateOnly(2026, 2, 10), 100m, 15_000m);
        _context.PortfolioService.UpdatePrice(fpt.Id, 20_000m);

        NetWorthSummary summary = _context.ReportService.GetNetWorth();

        // Tiền: 10.000.000 - 2.000.000 + 1.500.000 - 500.000 (nợ thẻ) = 9.000.000.
        Assert.Equal(9_000_000m, summary.CashTotal);
        Assert.Equal(2_000_000m, summary.InvestmentValue);
        Assert.Equal(1_000_000m, summary.UnrealizedProfit);
        Assert.Equal(500_000m, summary.RealizedProfit);
        Assert.Equal(11_000_000m, summary.NetWorth);
    }
}
