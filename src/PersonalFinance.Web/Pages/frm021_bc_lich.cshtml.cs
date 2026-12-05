using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm021_bc_lich: lịch chi tiêu theo tháng. Mỗi ô là một ngày: tổng chi, tổng thu, màu đậm nhạt theo mức chi.
/// Bấm một ngày để xem các giao dịch của ngày đó.
/// </summary>
public class Frm021BcLichModel : PageBase
{
    private readonly IClock _clock;

    public Frm021BcLichModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    [BindProperty(SupportsGet = true, Name = "thang")]
    public string? MonthParam { get; set; }

    [BindProperty(SupportsGet = true, Name = "ngay")]
    public string? DayParam { get; set; }

    public DateOnly Today { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public IReadOnlyList<(string Value, string Label)> MonthOptions { get; private set; } = [];

    public IReadOnlyList<DailyTotal> Days { get; private set; } = [];

    /// <summary>Ngày đang xem chi tiết (null: chưa chọn ngày nào trong tháng này).</summary>
    public DateOnly? Selected { get; private set; }

    public IReadOnlyList<Transaction> SelectedTransactions { get; private set; } = [];

    public decimal MaxExpense { get; private set; }

    /// <summary>Số ngày đã qua trong tháng (tháng hiện tại tính tới hôm nay).</summary>
    public int ElapsedDays { get; private set; }

    public string MonthValue => MonthPicker.Value(Year, Month);

    public void OnGet()
    {
        Today = _clock.Today;
        (Year, Month) = MonthPicker.Parse(MonthParam, Today);
        MonthOptions = MonthPicker.Options(Today, monthsBack: 11);
        Days = App.Reports.GetDailyTotals(Year, Month);
        MaxExpense = Days.Count == 0 ? 0m : Days.Max(d => d.Expense);

        bool currentMonth = Year == Today.Year && Month == Today.Month;
        ElapsedDays = currentMonth ? Today.Day : Days.Count;

        if (DateOnly.TryParseExact(DayParam, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day)
            && day.Year == Year && day.Month == Month)
        {
            Selected = day;
        }
        else if (currentMonth)
        {
            Selected = Today;
        }

        if (Selected is DateOnly chosen)
        {
            SelectedTransactions = App.Transactions.GetAll().Where(t => t.Date == chosen).ToList();
        }
    }

    /// <summary>Mức đậm của ô (0–4) theo tỉ lệ chi của ngày so với ngày chi nhiều nhất tháng.</summary>
    public int Level(decimal expense)
    {
        if (expense <= 0m || MaxExpense <= 0m)
        {
            return 0;
        }

        return Math.Clamp((int)Math.Ceiling(expense / MaxExpense * 4m), 1, 4);
    }
}
