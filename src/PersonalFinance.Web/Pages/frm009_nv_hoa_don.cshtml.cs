using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm009_nv_hoa_don: hóa đơn định kỳ (điện, nước, nhà, bảo hiểm...). Thanh toán tạo khoản chi và tự sinh kỳ sau.
/// Nút nào hiện ra do trạng thái của hóa đơn quyết định (mẫu State): đã trả thì không trả lại, đã hủy thì không hủy lại.
/// </summary>
public class Frm009NvHoaDonModel : PageBase
{
    private readonly IClock _clock;

    public Frm009NvHoaDonModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    [BindProperty]
    public NewBillInput Input { get; set; } = new();

    [BindProperty]
    public DateOnly? PayDate { get; set; }

    [BindProperty]
    public Guid? PayAccountId { get; set; }

    public DateOnly Today { get; private set; }

    public IReadOnlyList<Bill> Bills { get; private set; } = [];

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public IReadOnlyList<Category> ExpenseCategories { get; private set; } = [];

    public BalanceForecast Forecast { get; private set; } = null!;

    public void OnGet()
    {
        Load();
        Input.DueDate = Today.AddDays(7);
    }

    public IActionResult OnPostCreate()
    {
        Load();
        if (string.IsNullOrWhiteSpace(Input.Name))
        {
            FieldError("Input.Name", "Hãy nhập tên hóa đơn.");
        }

        if (Input.Amount is null or <= 0)
        {
            FieldError("Input.Amount", "Số tiền phải lớn hơn 0.");
        }

        if (Input.CategoryId is null)
        {
            FieldError("Input.CategoryId", "Hãy chọn hạng mục chi.");
        }

        if (Input.AccountId is null)
        {
            FieldError("Input.AccountId", "Hãy chọn tài khoản trả.");
        }

        if (ModelState.IsValid && Run(
                () => App.Bills.Create(Input.Name!, Input.Amount!.Value, Input.CategoryId!.Value, Input.AccountId!.Value, Input.DueDate, Input.Frequency),
                $"Đã thêm hóa đơn \"{Input.Name}\"."))
        {
            return RedirectToPage();
        }

        return Page();
    }

    public IActionResult OnPostPay(Guid id)
    {
        Load();
        DateOnly paidOn = PayDate ?? Today;
        string name = Bills.FirstOrDefault(b => b.Id == id)?.Name ?? "hóa đơn";
        return Run(() => App.Bills.Pay(id, paidOn, PayAccountId), $"Đã thanh toán \"{name}\" và tạo hóa đơn kỳ sau.")
            ? RedirectToPage()
            : Page();
    }

    public IActionResult OnPostCancel(Guid id)
    {
        Load();
        return Run(() => App.Bills.Cancel(id), "Đã hủy hóa đơn.") ? RedirectToPage() : Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        Load();
        return Run(() => App.Bills.Delete(id), "Đã xoá hóa đơn.") ? RedirectToPage() : Page();
    }

    /// <summary>Câu mô tả hạn, ví dụ "Quá hạn 3 ngày" hoặc "Còn 5 ngày".</summary>
    public string DueText(Bill bill)
    {
        int days = bill.DueDate.DayNumber - Today.DayNumber;
        if (bill.Status is BillStatus.Paid or BillStatus.Cancelled)
        {
            return $"Hạn {Format.Date(bill.DueDate)}";
        }

        return days switch
        {
            < 0 => $"Quá hạn {-days} ngày ({Format.Date(bill.DueDate)})",
            0 => $"Đến hạn hôm nay ({Format.Date(bill.DueDate)})",
            _ => $"Hạn {Format.Date(bill.DueDate)} (còn {days} ngày)",
        };
    }

    private void Load()
    {
        Today = _clock.Today;
        Bills = App.Bills.GetAll();
        Accounts = App.Accounts.GetAll();
        ExpenseCategories = App.Categories.GetAll().Where(c => c.Kind == CategoryKind.Expense).ToList();
        Forecast = App.Planning.ForecastBalance();
    }

    public sealed class NewBillInput
    {
        public string? Name { get; set; }

        public decimal? Amount { get; set; }

        public Guid? CategoryId { get; set; }

        public Guid? AccountId { get; set; }

        public DateOnly DueDate { get; set; }

        public BillFrequency Frequency { get; set; } = BillFrequency.Monthly;
    }
}
