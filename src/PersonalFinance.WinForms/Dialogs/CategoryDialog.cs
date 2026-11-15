using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại tạo danh mục thu/chi mới.</summary>
internal sealed class CategoryDialog : InputDialog
{
    private readonly CategoryService _categoryService;
    private readonly ComboBox _kind = CreateCombo();
    private readonly TextBox _name = new();

    public CategoryDialog(CategoryService categoryService)
        : base("Thêm danh mục")
    {
        _categoryService = categoryService;

        AddRow("Nhóm", _kind);
        AddRow("Tên danh mục", _name);

        Fill(_kind, Enum.GetValues<CategoryKind>().Select(kind => new ComboItem<CategoryKind>(DisplayText.Of(kind), kind)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_kind, out CategoryKind kind))
        {
            return Warn("Hãy chọn nhóm thu hoặc chi.");
        }

        return UiActions.Run(this, () => _categoryService.Create(_name.Text, kind));
    }
}
