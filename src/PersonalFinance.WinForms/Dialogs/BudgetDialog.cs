using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại lập ngân sách tháng cho một danh mục chi.</summary>
internal sealed class BudgetDialog : InputDialog
{
    private readonly BudgetService _budgetService;
    private readonly ComboBox _category = CreateCombo();
    private readonly NumericUpDown _month = new() { Minimum = 1, Maximum = 12 };
    private readonly NumericUpDown _year = new() { Minimum = 2000, Maximum = 2100 };
    private readonly NumericUpDown _limit = CreateAmountBox();

    public BudgetDialog(BudgetService budgetService, CategoryService categoryService, int year, int month)
        : base("Lập ngân sách")
    {
        _budgetService = budgetService;
        _month.Value = month;
        _year.Value = year;

        AddRow("Danh mục chi", _category);
        AddRow("Tháng", _month);
        AddRow("Năm", _year);
        AddRow("Hạn mức", _limit);

        Fill(_category, categoryService.GetAll()
            .Where(category => category.Kind == CategoryKind.Expense)
            .Select(category => new ComboItem<Guid>(category.Name, category.Id)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_category, out Guid categoryId))
        {
            return Warn("Hãy chọn danh mục chi.");
        }

        return UiActions.Run(
            this, () => _budgetService.Create(categoryId, (int)_year.Value, (int)_month.Value, _limit.Value));
    }
}
