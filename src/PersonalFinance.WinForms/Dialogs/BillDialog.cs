using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại lập hóa đơn định kỳ mới (kỳ đầu tiên).</summary>
internal sealed class BillDialog : InputDialog
{
    private readonly BillService _billService;
    private readonly TextBox _name = new() { MaxLength = Bill.MaxNameLength };
    private readonly NumericUpDown _amount = CreateAmountBox();
    private readonly ComboBox _category = CreateCombo();
    private readonly ComboBox _account = CreateCombo();
    private readonly DateTimePicker _dueDate = new() { Format = DateTimePickerFormat.Short };
    private readonly ComboBox _frequency = CreateCombo();

    public BillDialog(BillService billService, AccountService accountService, CategoryService categoryService)
        : base("Lập hóa đơn định kỳ")
    {
        _billService = billService;

        AddRow("Tên hóa đơn", _name);
        AddRow("Số tiền mỗi kỳ", _amount);
        AddRow("Danh mục chi", _category);
        AddRow("Tài khoản trả", _account);
        AddRow("Hạn kỳ đầu", _dueDate);
        AddRow("Chu kỳ", _frequency);

        Fill(_category, categoryService.GetAll()
            .Where(category => category.Kind == CategoryKind.Expense)
            .Select(category => new ComboItem<Guid>(category.Name, category.Id)));
        Fill(_account, accountService.GetAll().Select(account => new ComboItem<Guid>(account.Name, account.Id)));
        Fill(_frequency, Enum.GetValues<BillFrequency>()
            .Select(frequency => new ComboItem<BillFrequency>(DisplayText.Of(frequency), frequency)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_category, out Guid categoryId))
        {
            return Warn("Hãy chọn danh mục chi.");
        }

        if (!TryGetSelected(_account, out Guid accountId))
        {
            return Warn("Hãy chọn tài khoản trả.");
        }

        TryGetSelected(_frequency, out BillFrequency frequency);
        DateOnly dueDate = DateOnly.FromDateTime(_dueDate.Value);

        return UiActions.Run(
            this, () => _billService.Create(_name.Text, _amount.Value, categoryId, accountId, dueDate, frequency));
    }
}
