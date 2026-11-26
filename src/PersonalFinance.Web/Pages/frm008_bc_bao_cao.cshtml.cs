using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm008_bc_bao_cao: báo cáo thu chi theo tháng, so sánh 6 tháng, tài sản ròng,
/// dự báo số dư 30 ngày, đánh giá quỹ khẩn cấp; xuất Excel.
/// </summary>
public class Frm008BcBaoCaoModel : PageBase
{
    public const int ChartMonths = 6;

    private readonly IClock _clock;

    public Frm008BcBaoCaoModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    [BindProperty(SupportsGet = true, Name = "thang")]
    public string? MonthParam { get; set; }

    public DateOnly Today { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public string MonthValue => MonthPicker.Value(Year, Month);

    public IReadOnlyList<(string Value, string Label)> MonthOptions { get; private set; } = [];

    public MonthlySummary Summary { get; private set; } = null!;

    /// <summary>6 tháng tính đến tháng đang xem, cũ nhất trước (cho biểu đồ cột).</summary>
    public IReadOnlyList<(int Year, int Month, MonthlySummary Summary)> History { get; private set; } = [];

    public IReadOnlyList<BudgetSummary> Budgets { get; private set; } = [];

    public NetWorthSummary NetWorth { get; private set; } = null!;

    public BalanceForecast Forecast { get; private set; } = null!;

    public EmergencyFundReport EmergencyFund { get; private set; } = null!;

    public void OnGet() => Load();

    /// <summary>Tải báo cáo tháng đang xem về máy dạng Excel: tổng hợp, chi theo hạng mục, giao dịch, 6 tháng.</summary>
    public IActionResult OnGetExcel()
    {
        Load();
        var from = new DateOnly(Year, Month, 1);
        IReadOnlyList<Transaction> transactions = App.Transactions.Search(
            new TransactionFilter(from, from.AddMonths(1).AddDays(-1), null, null, null, null));

        var summaryRows = new List<object?[]>
        {
            new object?[] { "Tổng thu", Summary.TotalIncome, null },
            new object?[] { "Tổng chi", Summary.TotalExpense, null },
            new object?[] { "Còn lại (thu − chi)", Summary.Net, null },
            new object?[] { string.Empty, null, null },
            new object?[] { "CHI THEO HẠNG MỤC", null, null },
        };
        foreach (CategoryTotal total in Summary.ExpensesByCategory)
        {
            decimal? limit = Budgets.FirstOrDefault(b => b.Budget.Category.Name == total.CategoryName)?.Budget.Limit;
            summaryRows.Add([total.CategoryName, total.Amount, limit]);
        }

        byte[] file = new XlsxWriter()
            .AddSheet($"Tháng {Month}-{Year}", ["Mục", $"Số tiền ({Format.CurrencyCode})", "Hạn mức ngân sách"], summaryRows, [30, 20, 20])
            .AddTransactions("Giao dịch trong tháng", transactions)
            .AddSheet(
                "6 tháng gần nhất",
                ["Tháng", "Thu", "Chi", "Còn lại"],
                History.Select(h => new object?[] { $"{h.Month:D2}/{h.Year}", h.Summary.TotalIncome, h.Summary.TotalExpense, h.Summary.Net }),
                [12, 18, 18, 18])
            .ToBytes();
        return File(file, ExcelExport.ContentType, $"bao-cao-{MonthValue}.xlsx");
    }

    private void Load()
    {
        Today = _clock.Today;
        (Year, Month) = MonthPicker.Parse(MonthParam, Today);
        MonthOptions = MonthPicker.Options(Today, monthsBack: 11);
        Summary = App.Reports.GetMonthlySummary(Year, Month);
        var first = new DateOnly(Year, Month, 1);
        History = Enumerable.Range(0, ChartMonths)
            .Select(i => first.AddMonths(i - ChartMonths + 1))
            .Select(d => (d.Year, d.Month, App.Reports.GetMonthlySummary(d.Year, d.Month)))
            .ToList();
        Budgets = App.Budgets.GetSummaries(Year, Month);
        NetWorth = App.Reports.GetNetWorth();
        Forecast = App.Planning.ForecastBalance();
        EmergencyFund = App.Planning.EvaluateEmergencyFund();
    }
}
