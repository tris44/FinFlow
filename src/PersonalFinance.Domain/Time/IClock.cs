namespace PersonalFinance.Domain.Time;

/// <summary>
/// Nguồn "hôm nay" của hệ thống. Code nghiệp vụ hỏi ngày qua interface này thay vì gọi thẳng DateTime.Today,
/// nhờ vậy test có thể cố định một ngày bất kỳ (FakeClock) và kết quả không đổi theo ngày chạy test.
/// </summary>
public interface IClock
{
    DateOnly Today { get; }

    /// <summary>Ngày giờ hiện tại, dùng để ghi thời điểm vào nhật ký thao tác.</summary>
    DateTime Now { get; }
}
