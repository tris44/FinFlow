using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Ngân sách": hạn mức, đã chi, còn lại và tình trạng của từng danh mục trong một tháng.</summary>
internal sealed class frm005_nv_ngan_sach : ListFormBase
{
    private readonly BudgetService _budgetService;
    private readonly CategoryService _categoryService;
    private readonly NumericUpDown _month = new() { Minimum = 1, Maximum = 12, Width = 50 };
    private readonly NumericUpDown _year = new() { Minimum = 2000, Maximum = 2100, Width = 70 };

    public frm005_nv_ngan_sach(BudgetService budgetService, CategoryService categoryService, bool canModify)
        : base("Ngân sách tháng", canModify)
    {
        _budgetService = budgetService;
        _categoryService = categoryService;

        _month.Value = DateTime.Today.Month;
        _year.Value = DateTime.Today.Year;

        AddToolbarControl(new Label { Text = "Tháng", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        AddToolbarControl(_month);
        AddToolbarControl(new Label { Text = "Năm", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        AddToolbarControl(_year);
        AddButton("Lập ngân sách", AddBudget);
        AddButton("Đổi hạn mức", ChangeLimit);
        AddButton("Xoá", DeleteBudget);

        AddColumn("Danh mục");
        AddColumn("Hạn mức", alignRight: true);
        AddColumn("Đã chi", alignRight: true);
        AddColumn("Còn lại", alignRight: true);
        AddColumn("Tình trạng");

        _month.ValueChanged += (_, _) => Reload();
        _year.ValueChanged += (_, _) => Reload();

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (BudgetSummary summary in _budgetService.GetSummaries((int)_year.Value, (int)_month.Value))
        {
            DataGridViewRow row = AddRow(
                summary.Budget.Id,
                summary.Budget.Category.Name,
                DisplayText.Money(summary.Budget.Limit),
                DisplayText.Money(summary.Spent),
                DisplayText.Money(summary.Remaining),
                DisplayText.Of(summary.Status));

            row.DefaultCellStyle.BackColor = summary.Status switch
            {
                BudgetStatus.Exceeded => Color.MistyRose,
                BudgetStatus.Warning => Color.LemonChiffon,
                _ => Color.White,
            };
        }
    }

    private void AddBudget()
    {
        using var dialog = new BudgetDialog(_budgetService, _categoryService, (int)_year.Value, (int)_month.Value);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void ChangeLimit()
    {
        if (!TryGetSelectedId(out Guid id))
        {
            return;
        }

        decimal currentLimit = _budgetService.GetSummaries((int)_year.Value, (int)_month.Value)
            .FirstOrDefault(summary => summary.Budget.Id == id)?.Budget.Limit ?? 0m;

        using var dialog = new AmountPromptDialog(
            "Đổi hạn mức ngân sách",
            "Hạn mức mới",
            currentLimit,
            newLimit => UiActions.Run(this, () => _budgetService.ChangeLimit(id, newLimit)));

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteBudget()
    {
        if (!TryGetSelectedId(out Guid id) || !UiActions.Confirm(this, "Xoá ngân sách đang chọn?"))
        {
            return;
        }

        if (UiActions.Run(this, () => _budgetService.Delete(id)))
        {
            Reload();
        }
    }
}
