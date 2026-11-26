using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm003_dm_danh_muc: danh mục (hạng mục) thu và chi.</summary>
public class Frm003DmDanhMucModel : PageBase
{
    public Frm003DmDanhMucModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public string Name { get; set; } = string.Empty;

    [BindProperty]
    public CategoryKind Kind { get; set; } = CategoryKind.Expense;

    [BindProperty]
    public string? NewName { get; set; }

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public void OnGet()
    {
        Categories = App.Categories.GetAll();
    }

    public IActionResult OnPostCreate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            FieldError(nameof(Name), "Hãy nhập tên danh mục.");
        }

        if (ModelState.IsValid && Run(() => App.Categories.Create(Name, Kind), $"Đã thêm danh mục '{Name}'."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostRename(Guid id)
    {
        if (Run(() => App.Categories.Rename(id, NewName ?? string.Empty), "Đã đổi tên danh mục."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        if (Run(() => App.Categories.Delete(id), "Đã xoá danh mục."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }
}
