using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Tài khoản": xem số dư, thêm, đổi tên, xoá.</summary>
internal sealed class frm002_dm_tai_khoan : ListFormBase
{
    private readonly AccountService _accountService;

    public frm002_dm_tai_khoan(AccountService accountService, bool canModify)
        : base("Danh mục tài khoản", canModify)
    {
        _accountService = accountService;

        AddButton("Thêm tài khoản", AddAccount);
        AddButton("Đổi tên", RenameAccount);
        AddButton("Xoá", DeleteAccount);

        AddColumn("Tên");
        AddColumn("Loại");
        AddColumn("Số dư", alignRight: true);
        AddColumn("Còn được chi", alignRight: true);
        AddColumn("Chi tiết");

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (Account account in _accountService.GetAll())
        {
            AddRow(
                account.Id,
                account.Name,
                DisplayText.Of(account.Kind),
                DisplayText.Money(account.Balance),
                DisplayText.Money(account.AvailableToSpend),
                account.DetailText);
        }
    }


    private void AddAccount()
    {
        using var dialog = new AccountDialog(_accountService);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void RenameAccount()
    {
        if (!TryGetSelectedId(out Guid id))
        {
            return;
        }

        string currentName = _accountService.GetAll().FirstOrDefault(account => account.Id == id)?.Name ?? string.Empty;

        using var dialog = new TextPromptDialog(
            "Đổi tên tài khoản",
            "Tên mới",
            currentName,
            newName => UiActions.Run(this, () => _accountService.Rename(id, newName)));

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteAccount()
    {
        if (!TryGetSelectedId(out Guid id) || !UiActions.Confirm(this, "Xoá tài khoản đang chọn?"))
        {
            return;
        }

        if (UiActions.Run(this, () => _accountService.Delete(id)))
        {
            Reload();
        }
    }
}
