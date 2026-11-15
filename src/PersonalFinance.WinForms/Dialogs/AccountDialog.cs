using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại tạo tài khoản mới. Chỉ thu thập dữ liệu rồi gọi <see cref="AccountService"/>.</summary>
internal sealed class AccountDialog : InputDialog
{
    private readonly AccountService _accountService;
    private readonly ComboBox _kind = CreateCombo();
    private readonly TextBox _name = new();
    private readonly NumericUpDown _openingBalance = CreateAmountBox(minimum: -999_999_999_999m);
    private readonly TextBox _bankName = new();
    private readonly NumericUpDown _creditLimit = CreateAmountBox();

    public AccountDialog(AccountService accountService)
        : base("Thêm tài khoản")
    {
        _accountService = accountService;

        AddRow("Loại tài khoản", _kind);
        AddRow("Tên", _name);
        AddRow("Số dư ban đầu", _openingBalance);
        AddRow("Tên ngân hàng", _bankName);
        AddRow("Hạn mức tín dụng", _creditLimit);

        _kind.SelectedIndexChanged += (_, _) => UpdateEnabledFields();
        Fill(_kind, Enum.GetValues<AccountKind>().Select(kind => new ComboItem<AccountKind>(DisplayText.Of(kind), kind)));
        UpdateEnabledFields();
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_kind, out AccountKind kind))
        {
            return Warn("Hãy chọn loại tài khoản.");
        }

        return UiActions.Run(this, () => _accountService.Create(
            kind,
            _name.Text,
            _openingBalance.Value,
            kind == AccountKind.Bank ? _bankName.Text : null,
            kind == AccountKind.Credit ? _creditLimit.Value : null));
    }

    private void UpdateEnabledFields()
    {
        TryGetSelected(_kind, out AccountKind kind);
        _bankName.Enabled = kind == AccountKind.Bank;
        _creditLimit.Enabled = kind == AccountKind.Credit;
    }
}
