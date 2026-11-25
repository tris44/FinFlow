using PersonalFinance.Domain.Time;

namespace PersonalFinance.Tests.Fakes;

/// <summary>Đồng hồ giả cho test: "hôm nay" là ngày do test tự đặt, không phụ thuộc ngày chạy máy.</summary>
internal sealed class FakeClock : IClock
{
    public FakeClock(DateOnly today)
    {
        Today = today;
    }

    public DateOnly Today { get; set; }

    /// <summary>Giờ giả cố định 09:00 của ngày "hôm nay".</summary>
    public DateTime Now => Today.ToDateTime(new TimeOnly(9, 0));
}
