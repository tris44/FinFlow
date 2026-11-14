namespace PersonalFinance.Infrastructure.Configuration;

/// <summary>
/// Thông số cấu hình của ứng dụng, đọc từ appsettings.json.
/// Bất biến sau khi tạo: không lớp nào sửa được cấu hình lúc đang chạy.
/// </summary>
public sealed record AppConfig
{
    /// <summary>Thư mục chứa file dữ liệu. Sau khi nạp luôn là đường dẫn tuyệt đối.</summary>
    public string DataDirectory { get; init; } = "data";

    /// <summary>Mã tiền tệ hiển thị (hệ thống chỉ hỗ trợ một loại tiền).</summary>
    public string CurrencyCode { get; init; } = "VND";

    /// <summary>Tỉ lệ ngân sách đã dùng thì bắt đầu cảnh báo, nằm trong (0, 1].</summary>
    public decimal BudgetWarningThreshold { get; init; } = 0.8m;
}
