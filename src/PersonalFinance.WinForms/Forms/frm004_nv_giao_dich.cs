using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Giao dịch": lịch sử thu, chi, chuyển khoản; ghi mới và xoá.</summary>
internal sealed class frm004_nv_giao_dich : ListFormBase
{
    private readonly TransactionService _transactionService;
    private readonly AccountService _accountService;
    private readonly CategoryService _categoryService;

    public frm004_nv_giao_dich(
        TransactionService transactionService, AccountService accountService, CategoryService categoryService,
        bool canModify)
        : base("Ghi thu chi, chuyển khoản", canModify)
    {
        _transactionService = transactionService;
        _accountService = accountService;
        _categoryService = categoryService;

        AddButton("Ghi giao dịch", AddTransaction);
        AddButton("Xoá", DeleteTransaction);

        AddColumn("Ngày");
        AddColumn("Loại");
        AddColumn("Số tiền", alignRight: true);
        AddColumn("Tài khoản");
        AddColumn("Danh mục / Chuyển tới");
        AddColumn("Ghi chú");

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (Transaction transaction in _transactionService.GetAll())
        {
            AddRow(
                transaction.Id,
                DisplayText.Date(transaction.Date),
                DisplayText.Of(transaction.Kind),
                DisplayText.Money(transaction.Amount),
                transaction.MainAccount.Name,
                transaction.CounterpartyName,
                transaction.Note);
        }
    }


    private void AddTransaction()
    {
        using var dialog = new TransactionDialog(_transactionService, _accountService, _categoryService);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteTransaction()
    {
        if (!TryGetSelectedId(out Guid id)
            || !UiActions.Confirm(this, "Xoá giao dịch đang chọn? Số dư tài khoản sẽ được hoàn lại."))
        {
            return;
        }

        if (UiActions.Run(this, () => _transactionService.Delete(id)))
        {
            Reload();
        }
    }
}
