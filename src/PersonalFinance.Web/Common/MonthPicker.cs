using System.Globalization;

namespace PersonalFinance.Web.Common;

/// <summary>Đọc và liệt kê tháng dạng "yyyy-MM" trên địa chỉ trang (?thang=2026-10), dùng chung cho các trang theo tháng.</summary>
public static class MonthPicker
{
    public static (int Year, int Month) Parse(string? value, DateOnly today, int maxMonthsAhead = 0)
    {
        DateOnly latest = new DateOnly(today.Year, today.Month, 1).AddMonths(maxMonthsAhead);
        if (value is not null
            && DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsed)
            && parsed <= latest
            && parsed.Year >= 2000)
        {
            return (parsed.Year, parsed.Month);
        }

        return (today.Year, today.Month);
    }

    /// <summary>Danh sách tháng để chọn: từ <paramref name="monthsBack"/> tháng trước tới <paramref name="monthsAhead"/> tháng sau, mới nhất đứng đầu.</summary>
    public static IReadOnlyList<(string Value, string Label)> Options(DateOnly today, int monthsBack = 5, int monthsAhead = 0)
    {
        return Enumerable.Range(-monthsAhead, monthsBack + monthsAhead + 1)
            .Select(back => today.AddMonths(-back))
            .Select(d => (Value(d.Year, d.Month), $"Tháng {d.Month}/{d.Year}"))
            .ToList();
    }

    public static string Value(int year, int month) => $"{year:D4}-{month:D2}";
}
