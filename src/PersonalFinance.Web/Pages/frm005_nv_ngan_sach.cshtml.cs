using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm005_nv_ngan_sach: lập hạn mức chi cho từng hạng mục theo tháng, xem tiến độ, sửa, xoá.</summary>
public class Frm005NvNganSachModel : PageBase
{
    private readonly IClock _clock;

    public Frm005NvNganSachModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    [BindProperty(SupportsGet = true, Name = "thang")]
    public string? MonthParam { get; set; }

    [BindProperty]
    public Guid? CategoryId { get; set; }

    [BindProperty]
    public decimal? Limit { get; set; }

    [BindProperty]
    public decimal? NewLimit { get; set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public string MonthValue => MonthPicker.Value(Year, Month);

    public IReadOnlyList<(string Value, string Label)> MonthOptions { get; private set; } = [];

    public IReadOnlyList<BudgetSummary> Budgets { get; private set; } = [];

    /// <summary>Hạng mục chi chưa có ngân sách trong tháng đang xem (để chọn khi lập mới).</summary>
    public IReadOnlyList<Category> FreeCategories { get; private set; } = [];

    public void OnGet() => Load();

    public IActionResult OnPostCreate()
    {
        Load();
        if (CategoryId is null)
        {
            FieldError(nameof(CategoryId), "Hãy chọn hạng mục chi.");
        }

        if (Limit is null or <= 0)
        {
            FieldError(nameof(Limit), "Hạn mức phải lớn hơn 0.");
        }

        if (ModelState.IsValid
            && Run(() => App.Budgets.Create(CategoryId!.Value, Year, Month, Limit!.Value), $"Đã lập ngân sách tháng {Month}/{Year}."))
        {
            return RedirectToPage(new { thang = MonthValue });
        }

        return Page();
    }

    public IActionResult OnPostChange(Guid id)
    {
        Load();
        if (NewLimit is null or <= 0)
        {
            ModelState.AddModelError(string.Empty, "Hạn mức mới phải lớn hơn 0.");
            return Page();
        }

        return Run(() => App.Budgets.ChangeLimit(id, NewLimit.Value), "Đã đổi hạn mức.")
            ? RedirectToPage(new { thang = MonthValue })
            : Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        Load();
        return Run(() => App.Budgets.Delete(id), "Đã xoá ngân sách.")
            ? RedirectToPage(new { thang = MonthValue })
            : Page();
    }

    private void Load()
    {
        DateOnly today = _clock.Today;
        (Year, Month) = MonthPicker.Parse(MonthParam, today, maxMonthsAhead: 2);
        MonthOptions = MonthPicker.Options(today, monthsBack: 5, monthsAhead: 2);
        Budgets = App.Budgets.GetSummaries(Year, Month);
        var used = Budgets.Select(b => b.Budget.Category.Id).ToHashSet();
        FreeCategories = App.Categories.GetAll()
            .Where(c => c.Kind == CategoryKind.Expense && !used.Contains(c.Id))
            .ToList();
    }
}
