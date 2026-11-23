using System.Text.Json;

namespace PersonalFinance.Infrastructure.Configuration;

/// <summary>Đọc và kiểm tra appsettings.json, trả về <see cref="AppConfig"/> đã chuẩn hoá.</summary>
public static class AppConfigLoader
{
    public const string DefaultFileName = "appsettings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>
    /// Nạp cấu hình từ <paramref name="baseDirectory"/>/<paramref name="fileName"/>.
    /// Thiếu file thì dùng giá trị mặc định; file hỏng hoặc giá trị sai thì ném <see cref="AppConfigException"/>.
    /// Chuỗi kết nối chỉ được kiểm tra không rỗng ở đây; kiểm tra chi tiết xảy ra khi kết nối CSDL.
    /// </summary>
    public static AppConfig Load(string baseDirectory, string fileName = DefaultFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        string path = Path.Combine(baseDirectory, fileName);
        AppConfig config = File.Exists(path) ? ReadFile(path) : new AppConfig();

        Validate(config, path);
        ValidateCostBasisMethod(config, path);

        return config with { ConnectionString = config.ConnectionString.Trim() };
    }

    private static AppConfig ReadFile(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions)
                ?? throw new AppConfigException($"File cấu hình '{path}' rỗng.");
        }
        catch (JsonException ex)
        {
            throw new AppConfigException($"File cấu hình '{path}' sai định dạng JSON: {ex.Message}", ex);
        }
    }

    private static void Validate(AppConfig config, string path)
    {
        if (string.IsNullOrWhiteSpace(config.ConnectionString))
        {
            throw new AppConfigException($"'{nameof(AppConfig.ConnectionString)}' trong '{path}' không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(config.CurrencyCode))
        {
            throw new AppConfigException($"'{nameof(AppConfig.CurrencyCode)}' trong '{path}' không được để trống.");
        }

        if (config.BudgetWarningThreshold <= 0m || config.BudgetWarningThreshold > 1m)
        {
            throw new AppConfigException(
                $"'{nameof(AppConfig.BudgetWarningThreshold)}' trong '{path}' phải lớn hơn 0 và không quá 1.");
        }
    }

    private static void ValidateCostBasisMethod(AppConfig config, string path)
    {
        bool known = string.Equals(config.CostBasisMethod, "Average", StringComparison.OrdinalIgnoreCase)
            || string.Equals(config.CostBasisMethod, "Fifo", StringComparison.OrdinalIgnoreCase);

        if (!known)
        {
            throw new AppConfigException(
                $"'{nameof(AppConfig.CostBasisMethod)}' trong '{path}' phải là \"Average\" hoặc \"Fifo\".");
        }
    }

}
