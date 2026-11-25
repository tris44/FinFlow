using PersonalFinance.Domain.Time;

namespace PersonalFinance.Infrastructure.Time;

/// <summary>Đồng hồ thật: lấy ngày theo giờ của máy tính. Chỉ được tạo ở composition root.</summary>
public sealed class SystemClock : IClock
{
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public DateTime Now => DateTime.Now;
}
