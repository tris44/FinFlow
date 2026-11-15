using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>
/// Hộp thoại ghi một giao dịch thu, chi hoặc chuyển khoản.
/// Không kiểm tra số dư hay quy tắc nào ở đây: việc đó thuộc về tầng Domain.
/// </summary>
internal sealed class TransactionDialog : InputDialog
{
    private readonly TransactionService _transactionService;
    private readonly IReadOnlyList<Category> _categories;

    private readonly ComboBox _kind = CreateCombo();
    private readonly DateTimePicker _date = new() { Format = DateTimePickerFormat.Short, MaxDate = DateTime.Today.AddDays(1).AddTicks(-1) };
    private readonly NumericUpDown _amount = CreateAmountBox();
    private readonly ComboBox _account = CreateCombo();
    private readonly ComboBox _category = CreateCombo();
    private readonly ComboBox _toAccount = CreateCombo();
    private readonly TextBox _note = new();

    public TransactionDialog(
        TransactionService transactionService, AccountService accountService, CategoryService categoryService)
        : base("Ghi giao dịch")
    {
        _transactionService = transactionService;
        _categories = categoryService.GetAll();

        AddRow("Loại giao dịch", _kind);
        AddRow("Ngày", _date);
        AddRow("Số tiền", _amount);
        AddRow("Tài khoản", _account);
        AddRow("Danh mục", _category);
        AddRow("Chuyển tới", _toAccount);
        AddRow("Ghi chú", _note);

        List<ComboItem<Guid>> accountItems = accountService.GetAll()
            .Select(account => new ComboItem<Guid>($"{account.Name} ({DisplayText.Money(account.Balance)})", account.Id))
            .ToList();
        Fill(_account, accountItems);
        Fill(_toAccount, accountItems);

        _kind.SelectedIndexChanged += (_, _) => UpdateFieldsForKind();
        Fill(_kind, new[]
        {
            new ComboItem<TransactionKind>(DisplayText.Of(TransactionKind.Expense), TransactionKind.Expense),
            new ComboItem<TransactionKind>(DisplayText.Of(TransactionKind.Income), TransactionKind.Income),
            new ComboItem<TransactionKind>(DisplayText.Of(TransactionKind.Transfer), TransactionKind.Transfer),
        });
        UpdateFieldsForKind();
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_kind, out TransactionKind kind))
        {
            return Warn("Hãy chọn loại giao dịch.");
        }

        if (!TryGetSelected(_account, out Guid accountId))
        {
            return Warn("Hãy chọn tài khoản. Nếu chưa có, tạo tài khoản ở tab Tài khoản trước.");
        }

        DateOnly date = DateOnly.FromDateTime(_date.Value);
        decimal amount = _amount.Value;
        string note = _note.Text;

        if (kind == TransactionKind.Transfer)
        {
            if (!TryGetSelected(_toAccount, out Guid toAccountId))
            {
                return Warn("Hãy chọn tài khoản nhận.");
            }

            return UiActions.Run(
                this, () => _transactionService.AddTransfer(date, amount, accountId, toAccountId, note));
        }

        if (!TryGetSelected(_category, out Guid categoryId))
        {
            return Warn("Hãy chọn danh mục.");
        }

        if (kind == TransactionKind.Income)
        {
            return UiActions.Run(this, () => _transactionService.AddIncome(date, amount, accountId, categoryId, note));
        }

        return UiActions.Run(this, () => _transactionService.AddExpense(date, amount, accountId, categoryId, note));
    }

    private void UpdateFieldsForKind()
    {
        TryGetSelected(_kind, out TransactionKind kind);
        bool isTransfer = kind == TransactionKind.Transfer;

        _toAccount.Enabled = isTransfer;
        _category.Enabled = !isTransfer;

        CategoryKind wanted = kind == TransactionKind.Income ? CategoryKind.Income : CategoryKind.Expense;
        Fill(_category, _categories
            .Where(category => category.Kind == wanted)
            .Select(category => new ComboItem<Guid>(category.Name, category.Id)));
    }
}
