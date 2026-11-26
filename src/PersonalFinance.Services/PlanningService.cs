using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Time;

namespace PersonalFinance.Services;

/// <summary>Một bước trong dự báo: ngày nào, trả hóa đơn nào, số dư còn lại bao nhiêu.</summary>
/// <param name="AccountAvailableAfter">Số tiền tài khoản trả hóa đơn còn chi được sau bước này (thẻ tín dụng tính cả hạn mức).</param>
/// <param name="Shortfall">true nếu tài khoản đó không đủ tiền để trả hóa đơn này.</param>
public sealed record ForecastStep(
    DateOnly Date, string BillName, string AccountName, decimal Amount, decimal TotalAfter, decimal AccountAvailableAfter, bool Shortfall);

/// <summary>Dự báo số dư: số dư hiện tại trừ dần các hóa đơn chưa trả đến hạn trong khoảng ngày đã chọn.</summary>
public sealed record BalanceForecast(DateOnly From, DateOnly To, decimal StartTotal, IReadOnlyList<ForecastStep> Steps)
{
    public decimal EndTotal => Steps.Count == 0 ? StartTotal : Steps[^1].TotalAfter;

    public decimal TotalBills => Steps.Sum(step => step.Amount);

    public bool HasShortfall => Steps.Any(step => step.Shortfall);
}

/// <summary>Mức của quỹ khẩn cấp, tính theo số tháng chi tiêu mà tiền sẵn có đủ trang trải.</summary>
public enum EmergencyFundLevel
{
    /// <summary>Chưa có khoản chi nào trong 3 tháng trước nên chưa tính được.</summary>
    NotEnoughData,

    /// <summary>Dưới 3 tháng chi tiêu.</summary>
    Low,

    /// <summary>Trung bình: từ 3 đến dưới 6 tháng.</summary>
    Fair,

    /// <summary>Từ 6 tháng trở lên.</summary>
    Good,
}

/// <summary>Đánh giá quỹ khẩn cấp: tiền sẵn có chia cho chi tiêu trung bình mỗi tháng.</summary>
/// <param name="LiquidMoney">Tiền sẵn có: tổng số dư dương của tiền mặt, ngân hàng, ví điện tử (không tính thẻ tín dụng, không tính đầu tư).</param>
/// <param name="MonthsUsed">Số tháng có chi tiêu dùng để tính trung bình (tối đa 3 tháng trọn vẹn gần nhất).</param>
public sealed record EmergencyFundReport(
    decimal LiquidMoney, decimal AverageMonthlyExpense, int MonthsUsed, EmergencyFundLevel Level)
{
    public const decimal LowBelowMonths = 3m;
    public const decimal GoodFromMonths = 6m;

    /// <summary>Số tháng chi tiêu tiền sẵn có trang trải được; null khi chưa đủ dữ liệu.</summary>
    public decimal? MonthsCovered => AverageMonthlyExpense == 0m ? null : LiquidMoney / AverageMonthlyExpense;

    /// <summary>Mục tiêu khuyến nghị: đủ 6 tháng chi tiêu.</summary>
    public decimal Target => AverageMonthlyExpense * GoodFromMonths;

    public decimal MissingToTarget => Math.Max(0m, Target - LiquidMoney);
}

/// <summary>
/// Use case "Dự báo số dư" và "Đánh giá quỹ khẩn cấp". Chỉ đọc dữ liệu, không thay đổi gì,
/// nên người xem (khách) cũng dùng được.
/// </summary>
public class PlanningService
{
    public const int DefaultForecastDays = 30;
    private const int ExpenseMonths = 3;

    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Bill> _bills;
    private readonly IClock _clock;

    public PlanningService(
        IRepository<Account> accounts, IRepository<Transaction> transactions, IRepository<Bill> bills, IClock clock)
    {
        _accounts = accounts;
        _transactions = transactions;
        _bills = bills;
        _clock = clock;
    }

    /// <summary>
    /// Dự báo số dư trong <paramref name="days"/> ngày tới. Hóa đơn quá hạn coi như phải trả ngay hôm nay.
    /// Mỗi bước còn kiểm tra riêng tài khoản trả hóa đơn: không đủ tiền thì đánh dấu để cảnh báo sớm.
    /// </summary>
    public BalanceForecast ForecastBalance(int days = DefaultForecastDays)
    {
        if (days is < 1 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Số ngày dự báo phải từ 1 đến 365.");
        }

        DateOnly today = _clock.Today;
        DateOnly until = today.AddDays(days);
        IReadOnlyList<Account> accounts = _accounts.GetAll();
        decimal total = accounts.Sum(account => account.Balance);
        Dictionary<Guid, decimal> available = accounts.ToDictionary(account => account.Id, account => account.AvailableToSpend);

        var unpaid = _bills.GetAll()
            .Where(bill => bill.Status is BillStatus.Pending or BillStatus.Overdue && bill.DueDate <= until)
            .Select(bill => (Bill: bill, PayOn: bill.DueDate < today ? today : bill.DueDate))
            .OrderBy(item => item.PayOn)
            .ThenBy(item => item.Bill.Name, StringComparer.CurrentCulture);

        var steps = new List<ForecastStep>();
        foreach ((Bill bill, DateOnly payOn) in unpaid)
        {
            total -= bill.Amount;
            decimal left = available.GetValueOrDefault(bill.Account.Id, bill.Account.AvailableToSpend) - bill.Amount;
            available[bill.Account.Id] = left;
            steps.Add(new ForecastStep(payOn, bill.Name, bill.Account.Name, bill.Amount, total, left, left < 0m));
        }

        return new BalanceForecast(today, until, accounts.Sum(account => account.Balance), steps);
    }

    /// <summary>
    /// Quỹ khẩn cấp = tiền sẵn có / chi tiêu trung bình một tháng của 3 tháng trọn vẹn gần nhất
    /// (tháng nào không có khoản chi thì bỏ, để người mới dùng không bị chia cho tháng trống).
    /// Dưới 3 tháng: thấp; 3 đến dưới 6: khá; từ 6 tháng: tốt.
    /// </summary>
    public EmergencyFundReport EvaluateEmergencyFund()
    {
        decimal liquid = _accounts.GetAll()
            .Where(account => account.Kind != AccountKind.Credit && account.Balance > 0m)
            .Sum(account => account.Balance);

        DateOnly firstOfThisMonth = new(_clock.Today.Year, _clock.Today.Month, 1);
        DateOnly from = firstOfThisMonth.AddMonths(-ExpenseMonths);
        var monthly = _transactions.GetAll()
            .Where(t => t.ExpenseAmount > 0m && t.Date >= from && t.Date < firstOfThisMonth)
            .GroupBy(t => (t.Date.Year, t.Date.Month))
            .Select(group => group.Sum(t => t.ExpenseAmount))
            .ToList();

        if (monthly.Count == 0)
        {
            return new EmergencyFundReport(liquid, 0m, 0, EmergencyFundLevel.NotEnoughData);
        }

        decimal average = monthly.Average();
        decimal months = liquid / average;
        EmergencyFundLevel level = months < EmergencyFundReport.LowBelowMonths ? EmergencyFundLevel.Low
            : months < EmergencyFundReport.GoodFromMonths ? EmergencyFundLevel.Fair
            : EmergencyFundLevel.Good;
        return new EmergencyFundReport(liquid, average, monthly.Count, level);
    }
}
