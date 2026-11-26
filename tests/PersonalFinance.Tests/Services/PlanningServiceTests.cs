using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

/// <summary>Dự báo số dư 30 ngày và đánh giá quỹ khẩn cấp (hai chức năng thêm từ góp ý người dùng MISA).</summary>
public class PlanningServiceTests
{
    private static readonly DateOnly Today = ServiceTestContext.Today; // 20/11/2026

    private readonly ServiceTestContext _context = new();
    private readonly PlanningService _planning;
    private readonly Account _bank;
    private readonly Account _cash;
    private readonly Category _housing;

    public PlanningServiceTests()
    {
        _planning = new PlanningService(_context.Accounts, _context.Transactions, _context.Bills, _context.Clock);
        _bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 5_000_000m, bankName: "VCB");
        _cash = _context.AccountService.Create(AccountKind.Cash, "Ví", 1_000_000m);
        _housing = _context.CategoryService.Create("Nhà ở", CategoryKind.Expense);
    }

    private void Bill(string name, decimal amount, DateOnly due, Account? account = null)
    {
        _context.BillService.Create(name, amount, _housing.Id, (account ?? _bank).Id, due, BillFrequency.Monthly);
    }

    [Fact]
    public void Forecast_SubtractsUnpaidBillsInOrder_OverdueCountsAsToday_LaterBillsIgnored()
    {
        Bill("Tiền nhà", 3_000_000m, Today.AddDays(10));
        Bill("Tiền điện", 500_000m, Today.AddDays(-5)); // quá hạn: trả ngay hôm nay
        Bill("Bảo hiểm", 900_000m, Today.AddDays(45));  // ngoài 30 ngày: không tính

        BalanceForecast forecast = _planning.ForecastBalance();

        Assert.Equal(6_000_000m, forecast.StartTotal);
        Assert.Equal("Tiền điện, Tiền nhà", string.Join(", ", forecast.Steps.Select(s => s.BillName)));
        Assert.Equal(Today, forecast.Steps[0].Date);
        Assert.Equal(5_500_000m, forecast.Steps[0].TotalAfter);
        Assert.Equal(2_500_000m, forecast.EndTotal);
        Assert.Equal(3_500_000m, forecast.TotalBills);
        Assert.False(forecast.HasShortfall);
    }

    [Fact]
    public void Forecast_AccountCannotCoverBill_IsFlaggedEvenIfTotalIsPositive()
    {
        Bill("Học phí", 1_500_000m, Today.AddDays(3), _cash); // ví chỉ có 1.000.000

        BalanceForecast forecast = _planning.ForecastBalance();

        ForecastStep step = Assert.Single(forecast.Steps);
        Assert.True(step.Shortfall);
        Assert.Equal(-500_000m, step.AccountAvailableAfter);
        Assert.True(forecast.EndTotal > 0m);
    }

    [Fact]
    public void Forecast_PaidAndCancelledBillsAreIgnored()
    {
        Bill("Đã trả", 200_000m, Today);
        Bill paid = _context.Bills.GetAll().Single();
        _context.BillService.Pay(paid.Id, Today); // sinh thêm kỳ sau (Today + 1 tháng, vẫn trong 30 ngày)
        Bill("Đã hủy", 300_000m, Today.AddDays(2));
        _context.BillService.Cancel(_context.Bills.GetAll().Single(b => b.Name == "Đã hủy").Id);

        BalanceForecast forecast = _planning.ForecastBalance();

        ForecastStep step = Assert.Single(forecast.Steps);
        Assert.Equal("Đã trả", step.BillName);
        Assert.Equal(Today.AddMonths(1), step.Date);
    }

    [Fact]
    public void EmergencyFund_UsesLastThreeFullMonths_AndRatesByMonthsCovered()
    {
        // Chi tiêu 3 tháng trước: 8, 9, 10 → trung bình 2.000.000/tháng. Chi tháng này (11) không tính.
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _context.TransactionService.AddIncome(new DateOnly(2026, 7, 1), 10_000_000m, _bank.Id,
            _context.CategoryService.Create("Lương", CategoryKind.Income).Id, null);
        foreach (int month in new[] { 8, 9, 10 })
        {
            _context.TransactionService.AddExpense(new DateOnly(2026, month, 10), 2_000_000m, _bank.Id, food.Id, null);
        }

        _context.TransactionService.AddExpense(Today, 1_000_000m, _bank.Id, food.Id, null);

        EmergencyFundReport report = _planning.EvaluateEmergencyFund();

        // Tiền sẵn có = 15.000.000 − 6.000.000 − 1.000.000 + 1.000.000 (ví) = 9.000.000 → 4,5 tháng.
        Assert.Equal(9_000_000m, report.LiquidMoney);
        Assert.Equal(2_000_000m, report.AverageMonthlyExpense);
        Assert.Equal(3, report.MonthsUsed);
        Assert.Equal(4.5m, report.MonthsCovered);
        Assert.Equal(EmergencyFundLevel.Fair, report.Level);
        Assert.Equal(3_000_000m, report.MissingToTarget);
    }

    [Fact]
    public void EmergencyFund_CreditCardDebtIsNotLiquidMoney()
    {
        _context.AccountService.Create(AccountKind.Credit, "Visa", -4_000_000m, creditLimit: 10_000_000m);
        Category food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _context.TransactionService.AddExpense(new DateOnly(2026, 10, 1), 3_000_000m, _bank.Id, food.Id, null);

        EmergencyFundReport report = _planning.EvaluateEmergencyFund();

        Assert.Equal(3_000_000m, report.LiquidMoney); // 2.000.000 còn lại ở ngân hàng + 1.000.000 tiền mặt
        Assert.Equal(1, report.MonthsUsed);
        Assert.Equal(EmergencyFundLevel.Low, report.Level);
    }

    [Fact]
    public void EmergencyFund_NoExpenseHistory_IsNotEnoughData()
    {
        EmergencyFundReport report = _planning.EvaluateEmergencyFund();

        Assert.Equal(EmergencyFundLevel.NotEnoughData, report.Level);
        Assert.Null(report.MonthsCovered);
    }
}
