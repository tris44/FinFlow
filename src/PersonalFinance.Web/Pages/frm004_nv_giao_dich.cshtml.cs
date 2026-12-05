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

    /// <summary>Trang đang xem của bảng kết quả (?trang=2). Mỗi trang 15 giao dịch.</summary>
    [BindProperty(SupportsGet = true, Name = "trang")]
    public int PageNumber { get; set; } = 1;

    public const int PageSize = 15;

    public int PageCount => Math.Max(1, (int)Math.Ceiling(Transactions.Count / (double)PageSize));

    /// <summary>Các giao dịch của trang đang xem (Transactions là toàn bộ kết quả lọc, dùng để tính tổng).</summary>
    public IReadOnlyList<Transaction> PageRows => Transactions.Skip((PageNumber - 1) * PageSize).Take(PageSize).ToList();

    /// <summary>Bộ lọc hiện tại, để giữ nguyên khi chuyển trang hoặc xoá một dòng.</summary>
    public Dictionary<string, string?> FilterRoute(int? page = null) => new()
    {
        ["From"] = From?.ToString("yyyy-MM-dd"),
        ["To"] = To?.ToString("yyyy-MM-dd"),
        ["FilterKind"] = FilterKind?.ToString(),
        ["FilterAccountId"] = FilterAccountId?.ToString(),
        ["FilterCategoryId"] = FilterCategoryId?.ToString(),
        ["Keyword"] = Keyword,
        ["trang"] = (page ?? PageNumber) > 1 ? (page ?? PageNumber).ToString() : null,
    };

    /// <summary>
    /// Địa chỉ của nút xoá: bộ lọc hiện tại cộng mã giao dịch. Phải gộp chung một chỗ vì asp-all-route-data
    /// thay cả bộ tham số, nếu viết riêng asp-route-id thì mã giao dịch bị mất.
    /// </summary>
    public Dictionary<string, string?> DeleteRoute(Guid id)
    {
        Dictionary<string, string?> route = FilterRoute();
        route["id"] = id.ToString();
        return route;
    }

    public bool HasFilter => From is not null || To is not null || FilterKind is not null
        || FilterAccountId is not null || FilterCategoryId is not null || !string.IsNullOrWhiteSpace(Keyword);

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

    /// <summary>Xuất các giao dịch đang lọc ra tệp Excel (giữ nguyên điều kiện lọc trên địa chỉ trang).</summary>
    public IActionResult OnGetExcel()
    {
        Load();
        byte[] file = new XlsxWriter().AddTransactions("Giao dịch", Transactions).ToBytes();
        return File(file, ExcelExport.ContentType, $"giao-dich-{_clock.Today:yyyy-MM-dd}.xlsx");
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

    /// <summary>
    /// Nhận ghi chép từ hộp "Thêm ghi chép" (mở được ở mọi trang): chi, thu, chuyển khoản hoặc điều chỉnh số dư.
    /// Ghi xong quay về trang đang xem; lỗi thì mở lại hộp kèm lời báo. Với điều chỉnh, Amount là số dư thực tế.
    /// </summary>
    public IActionResult OnPostQuick(string quickKind, decimal amount, Guid? accountId, Guid? categoryId,
        Guid? toAccountId, DateOnly date, string? note, string? returnUrl, bool again = false)
    {
        string back = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Page("/frm004_nv_giao_dich")!;
        string? error = QuickError(quickKind, amount, accountId, categoryId, toAccountId, date);
        if (error is null)
        {
            bool ok = Run(() => SaveQuick(quickKind, amount, accountId!.Value, categoryId, toAccountId, date, note), QuickMessage(quickKind, amount));
            if (!ok)
            {
                error = string.Join(" ", ModelState[string.Empty]?.Errors.Select(e => e.ErrorMessage) ?? []);
            }
        }

        if (error is not null)
        {
            TempData["QuickError"] = error;
            TempData["QuickKind"] = quickKind;
        }
        else if (again)
        {
            TempData["QuickAgain"] = "1";
            TempData["QuickKind"] = quickKind;
        }

        return LocalRedirect(back);
    }

    private string? QuickError(string kind, decimal amount, Guid? accountId, Guid? categoryId, Guid? toAccountId, DateOnly date)
    {
        if (accountId is null || accountId == Guid.Empty)
        {
            return "Hãy chọn tài khoản.";
        }

        if (date > _clock.Today)
        {
            return "Ngày ghi không được ở tương lai.";
        }

        if (kind == "Adjust")
        {
            return null;
        }

        if (amount <= 0)
        {
            return "Số tiền phải lớn hơn 0.";
        }

        if (kind == "Transfer")
        {
            if (toAccountId is null || toAccountId == Guid.Empty)
            {
                return "Hãy chọn tài khoản đến.";
            }

            return toAccountId == accountId ? "Tài khoản đến phải khác tài khoản đi." : null;
        }

        return categoryId is null || categoryId == Guid.Empty ? "Hãy chọn hạng mục." : null;
    }

    private void SaveQuick(string kind, decimal amount, Guid accountId, Guid? categoryId, Guid? toAccountId, DateOnly date, string? note)
    {
        switch (kind)
        {
            case "Income":
                App.Transactions.AddIncome(date, amount, accountId, categoryId!.Value, note);
                break;
            case "Transfer":
                App.Transactions.AddTransfer(date, amount, accountId, toAccountId!.Value, note);
                break;
            case "Adjust":
                App.Transactions.AdjustBalance(accountId, amount, date, note);
                break;
            default:
                App.Transactions.AddExpense(date, amount, accountId, categoryId!.Value, note);
                break;
        }
    }

    private static string QuickMessage(string kind, decimal amount) => kind switch
    {
        "Income" => $"Đã ghi khoản thu {Format.Money(amount)}.",
        "Transfer" => $"Đã chuyển {Format.Money(amount)}.",
        "Adjust" => $"Đã điều chỉnh số dư về {Format.Money(amount)}.",
        _ => $"Đã ghi khoản chi {Format.Money(amount)}.",
    };

    public IActionResult OnPostDelete(Guid id)
    {
        if (Run(() => App.Transactions.Delete(id), "Đã xoá giao dịch và hoàn lại số dư."))
        {
            return RedirectToPage(FilterRoute());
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
            PageNumber = Math.Clamp(PageNumber, 1, PageCount);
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
