using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Services.Import;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm019_nv_nhap_sao_ke: nhập sao kê ngân hàng từ file CSV, hai bước.
/// Bước 1 chọn tài khoản và file; bước 2 xem trước (hạng mục gợi ý theo quy tắc, dòng có thể đã ghi bỏ chọn sẵn) rồi xác nhận.
/// </summary>
public class Frm019NvNhapSaoKeModel : PageBase
{
    /// <summary>File sao kê một tháng chỉ vài chục KB; giới hạn 1 MB cho chắc.</summary>
    public const long MaxFileBytes = 1024 * 1024;

    public Frm019NvNhapSaoKeModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public Guid? AccountId { get; set; }

    [BindProperty]
    public IFormFile? Upload { get; set; }

    /// <summary>Các dòng ở bước xem trước (gửi lại khi xác nhận).</summary>
    [BindProperty]
    public List<RowInput> Rows { get; set; } = [];

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public IReadOnlyList<string> Skipped { get; private set; } = [];

    /// <summary>Đang ở bước xem trước.</summary>
    public bool Previewing => Rows.Count > 0;

    public string? AccountName => Accounts.FirstOrDefault(a => a.Id == AccountId)?.Name;

    public void OnGet()
    {
        Load();
        AccountId ??= Accounts.FirstOrDefault()?.Id;
    }

    public async Task<IActionResult> OnPostPreviewAsync()
    {
        Load();
        if (AccountId is null)
        {
            FieldError(nameof(AccountId), "Hãy chọn tài khoản nhận các giao dịch.");
        }

        if (Upload is null || Upload.Length == 0)
        {
            FieldError(nameof(Upload), "Hãy chọn file sao kê (.csv).");
        }
        else if (Upload.Length > MaxFileBytes)
        {
            FieldError(nameof(Upload), "File lớn hơn 1 MB. Hãy tách file theo tháng.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        string text;
        using (var reader = new StreamReader(Upload!.OpenReadStream(), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true))
        {
            text = await reader.ReadToEndAsync();
        }

        IReadOnlyList<ImportPreviewRow> preview = [];
        if (!Run(() => (preview, Skipped) = App.Import.Preview(AccountId!.Value, text), string.Empty))
        {
            return Page();
        }

        Success = null;
        Rows = preview.Select(row => new RowInput
        {
            Include = !row.LikelyDuplicate,
            DateText = row.Line.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            AmountText = row.Line.Amount.ToString(CultureInfo.InvariantCulture),
            Kind = row.Line.Kind,
            Description = row.Line.Description,
            CategoryId = row.SuggestedCategory?.Id ?? DefaultCategory(row.Line.Kind)?.Id,
            ByRule = row.SuggestedCategory is not null,
            LikelyDuplicate = row.LikelyDuplicate,
        }).ToList();
        return Page();
    }

    public IActionResult OnPostImport()
    {
        Load();
        List<RowInput> chosen = Rows.Where(row => row.Include).ToList();
        if (AccountId is null)
        {
            ModelState.AddModelError(string.Empty, "Thiếu tài khoản nhận. Hãy chọn lại file.");
            return Page();
        }

        if (chosen.Any(row => row.Date is null || row.Amount is null))
        {
            ModelState.AddModelError(string.Empty, "Dữ liệu xem trước bị hỏng. Hãy chọn lại file.");
            return Page();
        }

        if (chosen.Any(row => row.CategoryId is null))
        {
            ModelState.AddModelError(string.Empty, "Mỗi dòng được chọn cần có hạng mục.");
            return Page();
        }

        var items = chosen
            .Select(row => new ImportItem(row.Date!.Value, row.Amount!.Value, row.Kind, row.Description, row.CategoryId!.Value))
            .ToList();
        int count = 0;
        if (!Run(() => count = App.Import.Import(AccountId.Value, items), string.Empty))
        {
            return Page();
        }

        Success = $"Đã nhập {count} giao dịch vào tài khoản '{AccountName}'.";
        return RedirectToPage("/frm004_nv_giao_dich");
    }

    private void Load()
    {
        Accounts = App.Accounts.GetAll();
        Categories = App.Categories.GetAll();
    }

    /// <summary>Không quy tắc nào khớp: tạm xếp vào "Chi phí khác" / "Thu nhập khác" (nếu còn), người dùng đổi được.</summary>
    private Category? DefaultCategory(TransactionKind kind)
    {
        CategoryKind wanted = kind == TransactionKind.Income ? CategoryKind.Income : CategoryKind.Expense;
        string fallback = wanted == CategoryKind.Income ? "Thu nhập khác" : "Chi phí khác";
        List<Category> sameKind = Categories.Where(c => c.Kind == wanted).ToList();
        return sameKind.FirstOrDefault(c => c.Name == fallback) ?? sameKind.FirstOrDefault();
    }

    /// <summary>Một dòng trong bảng xem trước.</summary>
    public sealed class RowInput
    {
        public bool Include { get; set; }

        /// <summary>Ngày dạng yyyy-MM-dd và số tiền dạng số thuần: không phụ thuộc cài đặt ngôn ngữ của máy chủ.</summary>
        public string DateText { get; set; } = string.Empty;

        public string AmountText { get; set; } = string.Empty;

        public DateOnly? Date => DateOnly.TryParseExact(DateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly d) ? d : null;

        public decimal? Amount => decimal.TryParse(AmountText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal a) && a > 0m ? a : null;

        public TransactionKind Kind { get; set; }

        public string Description { get; set; } = string.Empty;

        public Guid? CategoryId { get; set; }

        /// <summary>Hạng mục do quy tắc gợi ý (không phải xếp tạm).</summary>
        public bool ByRule { get; set; }

        public bool LikelyDuplicate { get; set; }
    }
}
