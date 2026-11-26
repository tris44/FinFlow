using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm004_nv_giao_dich: ghi thu, chi, chuyển khoản; tìm kiếm và lọc giao dịch theo nhiều tiêu chí.</summary>
public class Frm004NvGiaoDichModel : PageBase
{
    private readonly IClock _clock;

    public Frm004NvGiaoDichModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    // ---- Bộ lọc (nằm trên địa chỉ trang, nên có thể lưu lại hoặc gửi cho người khác) ----
    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    [BindProperty(SupportsGet = true)]
    public TransactionKind? FilterKind { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? FilterAccountId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? FilterCategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Keyword { get; set; }

    [BindProperty]
    public NewTransactionInput Input { get; set; } = new();

    public IReadOnlyList<Transaction> Transactions { get; private set; } = [];

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public decimal TotalIncome => Transactions.Sum(t => t.IncomeAmount);

    public decimal TotalExpense => Transactions.Sum(t => t.ExpenseAmount);

    public void OnGet()
    {
        Input.Date = _clock.Today;
        Load();
    }

    public IActionResult OnPostAdd()
    {
        Validate();
        string what = Format.Of(Input.Kind).ToLowerInvariant();
        if (ModelState.IsValid && Run(Save, $"Đã ghi {what} {Format.Money(Input.Amount)}."))
        {
            return RedirectToPage();
        }

        Load();
        return Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        if (Run(() => App.Transactions.Delete(id), "Đã xoá giao dịch và hoàn lại số dư."))
        {
            return RedirectToPage(new { From, To, FilterKind, FilterAccountId, FilterCategoryId, Keyword });
        }

        Load();
        return Page();
    }

    /// <summary>Kiểm tra từng ô nhập và báo lỗi ngay tại ô đó.</summary>
    private void Validate()
    {
        if (Input.Amount <= 0)
        {
            FieldError("Input.Amount", "Số tiền phải lớn hơn 0.");
        }

        if (Input.AccountId is null || Input.AccountId == Guid.Empty)
        {
            FieldError("Input.AccountId", "Hãy chọn tài khoản.");
        }

        if (Input.Kind == TransactionKind.Transfer)
        {
            if (Input.ToAccountId is null || Input.ToAccountId == Guid.Empty)
            {
                FieldError("Input.ToAccountId", "Hãy chọn tài khoản đến.");
            }
            else if (Input.ToAccountId == Input.AccountId)
            {
                FieldError("Input.ToAccountId", "Tài khoản đến phải khác tài khoản đi.");
            }
        }
        else if (Input.CategoryId is null || Input.CategoryId == Guid.Empty)
        {
            FieldError("Input.CategoryId", "Hãy chọn danh mục.");
        }

        if (Input.Date > _clock.Today)
        {
            FieldError("Input.Date", "Ngày giao dịch không được ở tương lai.");
        }
    }

    private void Save()
    {
        switch (Input.Kind)
        {
            case TransactionKind.Income:
                App.Transactions.AddIncome(Input.Date, Input.Amount, Input.AccountId!.Value, Input.CategoryId!.Value, Input.Note);
                break;
            case TransactionKind.Expense:
                App.Transactions.AddExpense(Input.Date, Input.Amount, Input.AccountId!.Value, Input.CategoryId!.Value, Input.Note);
                break;
            default:
                App.Transactions.AddTransfer(Input.Date, Input.Amount, Input.AccountId!.Value, Input.ToAccountId!.Value, Input.Note);
                break;
        }
    }

    private void Load()
    {
        Accounts = App.Accounts.GetAll();
        Categories = App.Categories.GetAll();
        try
        {
            Transactions = App.Transactions.Search(
                new TransactionFilter(From, To, FilterKind, FilterAccountId, FilterCategoryId, Keyword));
        }
        catch (Domain.Exceptions.DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            Transactions = [];
        }
    }

    public sealed class NewTransactionInput
    {
        public TransactionKind Kind { get; set; } = TransactionKind.Expense;

        public DateOnly Date { get; set; }

        public decimal Amount { get; set; }

        public Guid? AccountId { get; set; }

        public Guid? CategoryId { get; set; }

        public Guid? ToAccountId { get; set; }

        public string? Note { get; set; }
    }
}
