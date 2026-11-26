using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Auditing;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm010_bc_nhat_ky: nhật ký thao tác (ai, lúc nào, thêm/sửa/xoá gì). Chỉ chủ sở hữu được xem.
/// Nhật ký do mẫu Decorator (AuditingRepository) tự ghi, các service không phải viết thêm dòng nào.
/// </summary>
public class Frm010BcNhatKyModel : PageBase
{
    public Frm010BcNhatKyModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty(SupportsGet = true, Name = "thaoTac")]
    public AuditAction? ActionFilter { get; set; }

    [BindProperty(SupportsGet = true, Name = "doiTuong")]
    public string? EntityFilter { get; set; }

    [BindProperty(SupportsGet = true, Name = "tuKhoa")]
    public string? Keyword { get; set; }

    public IReadOnlyList<AuditEntry> All { get; private set; } = [];

    public IReadOnlyList<AuditEntry> Entries { get; private set; } = [];

    public IActionResult OnGet()
    {
        // Tầng 2 của phân quyền: AuditService.GetRecent tự kiểm tra quyền, kể cả khi ai đó gõ thẳng địa chỉ trang.
        if (!Run(() => All = App.Audit.GetRecent(), string.Empty))
        {
            return Page();
        }

        Success = null;
        Entries = All
            .Where(e => ActionFilter is null || e.Action == ActionFilter)
            .Where(e => string.IsNullOrEmpty(EntityFilter) || e.EntityType == EntityFilter)
            .Where(e => string.IsNullOrWhiteSpace(Keyword)
                || e.Description.Contains(Keyword.Trim(), StringComparison.CurrentCultureIgnoreCase)
                || e.Username.Contains(Keyword.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .ToList();
        return Page();
    }
}
