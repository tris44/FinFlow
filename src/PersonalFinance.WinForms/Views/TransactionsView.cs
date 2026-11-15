using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Views;

/// <summary>Tab "Giao dịch": lịch sử thu, chi, chuyển khoản; ghi mới và xoá.</summary>
internal sealed class TransactionsView : EntityListView
{
    private readonly TransactionService _transactionService;
    private readonly AccountService _accountService;
    private readonly CategoryService _categoryService;

    public TransactionsView(
        TransactionService transactionService, AccountService accountService, CategoryService categoryService)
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
            (string account, string target) = Describe(transaction);

            AddRow(
                transaction.Id,
                DisplayText.Date(transaction.Date),
                DisplayText.Of(transaction.Kind),
                DisplayText.Money(transaction.Amount),
                account,
                target,
                transaction.Note);
        }
    }

    private static (string Account, string Target) Describe(Transaction transaction)
    {
        return transaction switch
        {
            IncomeTransaction income => (income.Account.Name, income.Category.Name),
            ExpenseTransaction expense => (expense.Account.Name, expense.Category.Name),
            TransferTransaction transfer => (transfer.FromAccount.Name, transfer.ToAccount.Name),
            _ => (string.Empty, string.Empty),
        };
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
