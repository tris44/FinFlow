using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Services;

/// <summary>Tổng thu, tổng chi của một tháng và chi tiết chi theo danh mục.</summary>
public sealed record MonthlySummary(
    decimal TotalIncome, decimal TotalExpense, IReadOnlyList<CategoryTotal> ExpensesByCategory)
{
    public decimal Net => TotalIncome - TotalExpense;
}

public sealed record CategoryTotal(string CategoryName, decimal Amount);

/// <summary>Thu, chi và số giao dịch của một ngày (lịch chi tiêu).</summary>
public sealed record DailyTotal(DateOnly Date, decimal Income, decimal Expense, int Count);

/// <summary>Tài sản ròng: tiền trong các tài khoản cộng giá trị thị trường của danh mục đầu tư.</summary>
public sealed record NetWorthSummary(
    decimal CashTotal, decimal InvestmentValue, decimal UnrealizedProfit, decimal RealizedProfit)
{
    public decimal NetWorth => CashTotal + InvestmentValue;
}

/// <summary>Use case "Báo cáo thu chi tháng và tài sản ròng". Chỉ đọc, không thay đổi dữ liệu.</summary>
public class ReportService
{
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Holding> _holdings;
    private readonly IRepository<Trade> _trades;

    public ReportService(
        IRepository<Account> accounts,
        IRepository<Transaction> transactions,
        IRepository<Holding> holdings,
        IRepository<Trade> trades)
    {
        _accounts = accounts;
        _transactions = transactions;
        _holdings = holdings;
        _trades = trades;
    }

    public MonthlySummary GetMonthlySummary(int year, int month)
    {
        decimal totalIncome = 0m;
        decimal totalExpense = 0m;
        var byCategory = new Dictionary<string, decimal>();

        foreach (Transaction transaction in _transactions.GetAll())
        {
            if (transaction.Date.Year != year || transaction.Date.Month != month)
            {
                continue;
            }

            // Đa hình: mỗi loại giao dịch tự cho biết phần thu, phần chi của nó.
            // Chuyển khoản nội bộ có cả hai bằng 0 nên tự động không được tính.
            totalIncome += transaction.IncomeAmount;
            totalExpense += transaction.ExpenseAmount;

            if (transaction.ExpenseAmount > 0m && transaction.Category is Category category)
            {
                byCategory[category.Name] = byCategory.GetValueOrDefault(category.Name) + transaction.ExpenseAmount;
            }
        }

        List<CategoryTotal> expenses = byCategory
            .Select(pair => new CategoryTotal(pair.Key, pair.Value))
            .OrderByDescending(total => total.Amount)
            .ToList();

        return new MonthlySummary(totalIncome, totalExpense, expenses);
    }

    /// <summary>
    /// Tổng thu, tổng chi từng ngày trong tháng, đủ mọi ngày (ngày không có giao dịch thì bằng 0).
    /// Cùng cách tính với <see cref="GetMonthlySummary"/>: chuyển khoản và điều chỉnh số dư không tính là thu hay chi,
    /// nên cộng cả tháng lại khớp đúng tổng thu, tổng chi của báo cáo tháng.
    /// </summary>
    public IReadOnlyList<DailyTotal> GetDailyTotals(int year, int month)
    {
        int days = DateTime.DaysInMonth(year, month);
        var income = new decimal[days + 1];
        var expense = new decimal[days + 1];
        var count = new int[days + 1];

        foreach (Transaction transaction in _transactions.GetAll())
        {
            if (transaction.Date.Year != year || transaction.Date.Month != month)
            {
                continue;
            }

            int day = transaction.Date.Day;
            income[day] += transaction.IncomeAmount;
            expense[day] += transaction.ExpenseAmount;
            count[day]++;
        }

        return Enumerable.Range(1, days)
            .Select(day => new DailyTotal(new DateOnly(year, month, day), income[day], expense[day], count[day]))
            .ToList();
    }

    public NetWorthSummary GetNetWorth()
    {
        decimal cashTotal = _accounts.GetAll().Sum(account => account.Balance);
        var portfolio = new Portfolio(_holdings.GetAll());
        decimal realizedProfit = _trades.GetAll().Sum(trade => trade.RealizedProfit);

        return new NetWorthSummary(
            cashTotal, portfolio.TotalMarketValue, portfolio.TotalUnrealizedProfit, realizedProfit);
    }
}
