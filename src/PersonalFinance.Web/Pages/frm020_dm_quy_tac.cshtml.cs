using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm020_dm_quy_tac: quy tắc tự phân loại (từ khóa → hạng mục), kèm ô thử quy tắc.</summary>
public class Frm020DmQuyTacModel : PageBase
{
    public Frm020DmQuyTacModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public string Keyword { get; set; } = string.Empty;

    [BindProperty]
    public Guid? CategoryId { get; set; }

    /// <summary>Nội dung mẫu để thử quy tắc (ô "Thử quy tắc").</summary>
    [BindProperty(SupportsGet = true, Name = "thu")]
    public string? Sample { get; set; }

    public IReadOnlyList<CategoryRule> Rules { get; private set; } = [];

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public Category? SampleExpense { get; private set; }

    public Category? SampleIncome { get; private set; }

    public void OnGet()
    {
        Rules = App.Rules.GetAll();
        Categories = App.Categories.GetAll();
        if (!string.IsNullOrWhiteSpace(Sample))
        {
            SampleExpense = App.Rules.Suggest(Sample, CategoryKind.Expense);
            SampleIncome = App.Rules.Suggest(Sample, CategoryKind.Income);
        }
    }

    public IActionResult OnPostCreate()
    {
        if (CategoryId is null)
        {
            FieldError(nameof(CategoryId), "Hãy chọn hạng mục.");
        }

        if (ModelState.IsValid
            && Run(() => App.Rules.Create(Keyword, CategoryId!.Value), $"Đã thêm quy tắc \"{Keyword.Trim()}\"."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostUpdate(Guid id, string editKeyword, Guid editCategoryId)
    {
        if (Run(() => App.Rules.Update(id, editKeyword, editCategoryId), "Đã sửa quy tắc."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        if (Run(() => App.Rules.Delete(id), "Đã xoá quy tắc."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }
}
