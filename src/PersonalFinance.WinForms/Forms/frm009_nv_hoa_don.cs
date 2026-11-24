using PersonalFinance.Domain.Bills;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>
/// Form "Hóa đơn định kỳ": xem trạng thái từng kỳ, lập, thanh toán, hủy, xoá.
/// Form không tự quyết "được trả hay không": nó hỏi hóa đơn (CanPay) và để Service/State từ chối nếu sai.
/// </summary>
internal sealed class frm009_nv_hoa_don : ListFormBase
{
    private readonly BillService _billService;
    private readonly AccountService _accountService;
    private readonly CategoryService _categoryService;

    public frm009_nv_hoa_don(
        BillService billService, AccountService accountService, CategoryService categoryService, bool canModify)
        : base("Hóa đơn định kỳ", canModify)
    {
        _billService = billService;
        _accountService = accountService;
        _categoryService = categoryService;

        AddButton("Lập hóa đơn", AddBill);
        AddButton("Thanh toán", PayBill);
        AddButton("Hủy hóa đơn", CancelBill);
        AddButton("Xoá", DeleteBill);

        AddColumn("Tên hóa đơn");
        AddColumn("Số tiền", alignRight: true);
        AddColumn("Hạn");
        AddColumn("Chu kỳ");
        AddColumn("Tài khoản trả");
        AddColumn("Trạng thái");
        AddColumn("Ngày trả");

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (Bill bill in _billService.GetAll())
        {
            DataGridViewRow row = AddRow(
                bill.Id,
                bill.Name,
                DisplayText.Money(bill.Amount),
                DisplayText.Date(bill.DueDate),
                DisplayText.Of(bill.Frequency),
                bill.Account.Name,
                DisplayText.Of(bill.Status),
                bill.PaidDate is DateOnly paidDate ? DisplayText.Date(paidDate) : string.Empty);

            row.DefaultCellStyle.BackColor = bill.Status switch
            {
                BillStatus.Overdue => Color.MistyRose,
                BillStatus.Paid => Color.Honeydew,
                BillStatus.Cancelled => Color.Gainsboro,
                _ => Color.White,
            };
        }
    }

    private void AddBill()
    {
        using var dialog = new BillDialog(_billService, _accountService, _categoryService);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void PayBill()
    {
        if (!TryGetSelectedBill(out Bill bill))
        {
            return;
        }

        if (!bill.CanPay)
        {
            UiActions.Inform(this, $"Hóa đơn đang ở trạng thái '{DisplayText.Of(bill.Status)}', không thanh toán được.");
            return;
        }

        using var dialog = new PayBillDialog(_billService, _accountService, bill);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void CancelBill()
    {
        if (!TryGetSelectedBill(out Bill bill)
            || !UiActions.Confirm(this, $"Hủy hóa đơn '{bill.Name}'? Hóa đơn sẽ không sinh kỳ sau."))
        {
            return;
        }

        if (UiActions.Run(this, () => _billService.Cancel(bill.Id)))
        {
            Reload();
        }
    }

    private void DeleteBill()
    {
        if (!TryGetSelectedId(out Guid id) || !UiActions.Confirm(this, "Xoá hóa đơn đang chọn?"))
        {
            return;
        }

        if (UiActions.Run(this, () => _billService.Delete(id)))
        {
            Reload();
        }
    }

    private bool TryGetSelectedBill(out Bill bill)
    {
        bill = null!;
        if (!TryGetSelectedId(out Guid id))
        {
            return false;
        }

        Bill? found = _billService.GetAll().FirstOrDefault(candidate => candidate.Id == id);
        if (found is null)
        {
            UiActions.Inform(this, "Hóa đơn không còn tồn tại.");
            Reload();
            return false;
        }

        bill = found;
        return true;
    }
}
