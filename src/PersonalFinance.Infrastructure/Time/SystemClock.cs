using PersonalFinance.Domain.Time;

namespace PersonalFinance.Infrastructure.Time;

/// <summary>
/// Đồng hồ thật, luôn theo giờ Việt Nam (UTC+7) dù máy chủ đặt ở đâu: máy chủ trên mạng thường chạy giờ UTC,
/// nếu lấy giờ của máy thì 9 giờ sáng ở Việt Nam thành 2 giờ sáng và lời chào, ngày "hôm nay" đều sai.
/// Chỉ được tạo ở composition root.
/// </summary>
public sealed class SystemClock : IClock
{
    private static readonly TimeZoneInfo Vietnam = FindVietnamTimeZone();

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Vietnam);

    private static TimeZoneInfo FindVietnamTimeZone()
    {
        // Tên IANA (Linux, macOS; .NET trên Windows cũng hiểu) rồi tên Windows; không tìm được thì dùng UTC+7 cố định
        // (Việt Nam không đổi giờ theo mùa).
        foreach (string id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("UTC+07", TimeSpan.FromHours(7), "Giờ Việt Nam", "Giờ Việt Nam");
    }
}
