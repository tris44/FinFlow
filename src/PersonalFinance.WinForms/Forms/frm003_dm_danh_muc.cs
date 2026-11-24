using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Danh mục": các nhóm thu/chi dùng để phân loại giao dịch.</summary>
internal sealed class frm003_dm_danh_muc : ListFormBase
{
    private readonly CategoryService _categoryService;

    public frm003_dm_danh_muc(CategoryService categoryService, bool canModify)
        : base("Danh mục thu/chi", canModify)
    {
        _categoryService = categoryService;

        AddButton("Thêm danh mục", AddCategory);
        AddButton("Đổi tên", RenameCategory);
        AddButton("Xoá", DeleteCategory);

        AddColumn("Tên danh mục");
        AddColumn("Nhóm");

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (Category category in _categoryService.GetAll().OrderBy(category => category.Kind))
        {
            AddRow(category.Id, category.Name, DisplayText.Of(category.Kind));
        }
    }

    private void AddCategory()
    {
        using var dialog = new CategoryDialog(_categoryService);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void RenameCategory()
    {
        if (!TryGetSelectedId(out Guid id))
        {
            return;
        }

        string currentName = _categoryService.GetAll().FirstOrDefault(category => category.Id == id)?.Name ?? string.Empty;

        using var dialog = new TextPromptDialog(
            "Đổi tên danh mục",
            "Tên mới",
            currentName,
            newName => UiActions.Run(this, () => _categoryService.Rename(id, newName)));

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteCategory()
    {
        if (!TryGetSelectedId(out Guid id) || !UiActions.Confirm(this, "Xoá danh mục đang chọn?"))
        {
            return;
        }

        if (UiActions.Run(this, () => _categoryService.Delete(id)))
        {
            Reload();
        }
    }
}
