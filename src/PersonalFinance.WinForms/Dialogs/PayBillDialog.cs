using PersonalFinance.Domain.Bills;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại thanh toán một hóa đơn: chọn ngày trả và tài khoản trả.</summary>
internal sealed class PayBillDialog : InputDialog
{
    private readonly BillService _billService;
    private readonly Guid _billId;
    private readonly DateTimePicker _paidOn = new()
    {
        Format = DateTimePickerFormat.Short,
        MaxDate = DateTime.Today.AddDays(1).AddTicks(-1),
    };

    private readonly ComboBox _account = CreateCombo();

    public PayBillDialog(BillService billService, AccountService accountService, Bill bill)
        : base($"Thanh toán: {bill.Name}")
    {
        _billService = billService;
        _billId = bill.Id;

        AddRow("Số tiền", new Label { Text = DisplayText.Money(bill.Amount), AutoSize = true });
        AddRow("Hạn", new Label { Text = DisplayText.Date(bill.DueDate), AutoSize = true });
        AddRow("Ngày trả", _paidOn);
        AddRow("Trả từ tài khoản", _account);

        // Tài khoản mặc định của hóa đơn đứng đầu danh sách để được chọn sẵn.
        Fill(_account, accountService.GetAll()
            .OrderBy(account => account.Id == bill.Account.Id ? 0 : 1)
            .Select(account => new ComboItem<Guid>(account.Name, account.Id)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_account, out Guid accountId))
        {
            return Warn("Hãy chọn tài khoản trả.");
        }

        DateOnly paidOn = DateOnly.FromDateTime(_paidOn.Value);
        return UiActions.Run(this, () => _billService.Pay(_billId, paidOn, accountId));
    }
}
