namespace PersonalFinance.Infrastructure.Configuration;

/// <summary>
/// Thông số cấu hình của ứng dụng, đọc từ appsettings.json.
/// Bất biến sau khi tạo: không lớp nào sửa được cấu hình lúc đang chạy.
/// </summary>
public sealed record AppConfig
{
    public const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=PersonalFinance;Integrated Security=true;"
        + "TrustServerCertificate=true;Connect Timeout=60";

    /// <summary>Chuỗi kết nối tới SQL Server. Đổi máy chủ CSDL chỉ cần sửa dòng này trong appsettings.json.</summary>
    public string ConnectionString { get; init; } = DefaultConnectionString;

    /// <summary>Có nạp dữ liệu mẫu (Database/02_seed.sql) khi CSDL còn trống hay không.</summary>
    public bool SeedSampleData { get; init; } = true;

    /// <summary>Mã tiền tệ hiển thị (hệ thống chỉ hỗ trợ một loại tiền).</summary>
    public string CurrencyCode { get; init; } = "VND";

    /// <summary>Tỉ lệ ngân sách đã dùng thì bắt đầu cảnh báo, nằm trong (0, 1].</summary>
    public decimal BudgetWarningThreshold { get; init; } = 0.8m;

    /// <summary>Phương pháp tính giá vốn mặc định khi bán tài sản: "Average" hoặc "Fifo".</summary>
    public string CostBasisMethod { get; init; } = "Average";

    /// <summary>
    /// true: chạy thử với dữ liệu mẫu trong bộ nhớ, không cần SQL Server (tắt là mất dữ liệu).
    /// Mặc định false: dùng SQL Server theo <see cref="ConnectionString"/>.
    /// </summary>
    public bool UseInMemoryDemo { get; init; }

    /// <summary>Phương pháp mặc định có phải FIFO không (không phân biệt hoa thường).</summary>
    public bool UsesFifoByDefault => string.Equals(CostBasisMethod, "Fifo", StringComparison.OrdinalIgnoreCase);
}
