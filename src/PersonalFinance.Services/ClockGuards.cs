using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Time;

namespace PersonalFinance.Services;

internal static class ClockGuards
{
    /// <summary>Quy tắc nghiệp vụ: ngày phát sinh không được sau ngày hôm nay (hôm nay vẫn hợp lệ).</summary>
    public static void EnsureNotInFuture(this IClock clock, DateOnly date, string what)
    {
        if (date > clock.Today)
        {
            throw new DomainException($"{what} không được ở tương lai.");
        }
    }
}
