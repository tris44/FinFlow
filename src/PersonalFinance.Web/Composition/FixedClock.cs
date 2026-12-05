using PersonalFinance.Domain.Time;

namespace PersonalFinance.Web.Composition;

/// <summary>
/// Đồng hồ ghim một ngày cố định, chỉ dùng khi trình diễn với dữ liệu mẫu.
/// Bật bằng khóa "DemoToday" (dạng yyyy-MM-dd) trong appsettings.json; để trống thì chạy theo đồng hồ máy như bình thường.
/// Lý do: dữ liệu mẫu ghi cứng các ngày trong tháng 11/2026, nếu để ngày thật trôi qua thì hóa đơn bị tính quá hạn thêm
/// và trang Tổng quan mở sang tháng mới gần như trống. Không đổi quy tắc nghiệp vụ nào, chỉ đổi "hôm nay" là ngày nào.
/// </summary>
public sealed class FixedClock(DateOnly today) : IClock
{
    private static readonly PersonalFinance.Infrastructure.Time.SystemClock RealClock = new();

    public DateOnly Today => today;

    // Giữ giờ thật trong ngày (giờ Việt Nam) để lời chào đúng buổi và thời điểm ghi nhật ký vẫn tăng dần.
    public DateTime Now => today.ToDateTime(TimeOnly.FromDateTime(RealClock.Now));
}
