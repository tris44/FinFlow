namespace PersonalFinance.Web.Common;

/// <summary>Một khối trên trang Tổng quan mà người dùng bật hoặc tắt được.</summary>
public sealed record DashboardWidget(string Id, string Name, string Description, bool OnByDefault);

/// <summary>
/// Các khối của trang Tổng quan và lựa chọn bật/tắt của từng người dùng, nhớ bằng cookie trên trình duyệt
/// (mỗi người dùng một cookie riêng). Mặc định chỉ bật các khối cần xem hằng ngày; khối còn lại người dùng tự bật.
/// Đây là tùy chọn hiển thị, không phải dữ liệu tài chính, nên không lưu vào CSDL.
/// </summary>
public sealed class DashboardLayout
{
    public static readonly IReadOnlyList<DashboardWidget> All =
    [
        new("so-chinh", "Số liệu chính", "Tài sản ròng, thu nhập, chi tiêu, tỷ lệ tiết kiệm", true),
        new("chi-tieu", "Chi tiêu trong tháng", "So với cùng kỳ tháng trước", true),
        new("tai-khoan", "Tài khoản", "Số dư từng tài khoản", true),
        new("ngan-sach", "Ngân sách", "Đã chi bao nhiêu so với hạn mức", true),
        new("hoa-don", "Hóa đơn sắp đến hạn", "Quá hạn hoặc đến hạn trong 14 ngày", true),
        new("gan-day", "Ghi chép gần đây", "5 khoản thu chi mới nhất", true),
        new("co-cau", "Tiền đi đâu", "Tỷ trọng từng hạng mục chi", false),
        new("muc-tieu", "Mục tiêu tiết kiệm", "Tiến độ các mục tiêu đang góp", false),
        new("dau-tu", "Danh mục đầu tư", "Giá trị và lãi lỗ chưa thực hiện", false),
    ];

    private readonly HashSet<string> _shown;

    private DashboardLayout(IEnumerable<string> shown)
    {
        _shown = shown.ToHashSet(StringComparer.Ordinal);
    }

    public static DashboardLayout Default { get; } = new(All.Where(w => w.OnByDefault).Select(w => w.Id));

    public bool Shows(string id) => _shown.Contains(id);

    /// <summary>Tên cookie riêng cho từng người dùng, để hai người dùng chung một trình duyệt không lẫn lựa chọn.</summary>
    public static string CookieName(Guid userId) => $"pf.dash.{userId:N}";

    public static DashboardLayout FromCookie(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Default;
        }

        HashSet<string> known = All.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
        return new DashboardLayout(value.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(known.Contains));
    }

    /// <summary>Giá trị cookie cho các khối được chọn. Không chọn khối nào thì ghi "none" (khác với chưa từng tùy chỉnh).</summary>
    public static string ToCookie(IEnumerable<string>? shown)
    {
        HashSet<string> known = All.Select(w => w.Id).ToHashSet(StringComparer.Ordinal);
        string value = string.Join(',', (shown ?? []).Where(known.Contains).Distinct());
        return value.Length == 0 ? "none" : value;
    }
}
