using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Chuẩn bị CSDL khi chương trình khởi động, để máy mới chỉ cần chạy là dùng được:
/// 1) tạo database nếu chưa có; 2) chạy 01_schema.sql (tạo bảng còn thiếu);
/// 3) nếu được phép và CSDL còn trống thì chạy 02_seed.sql để nạp dữ liệu mẫu.
/// </summary>
internal static partial class DatabaseInitializer
{
    public const string SchemaFileName = "01_schema.sql";
    public const string SeedFileName = "02_seed.sql";

    public static void EnsureReady(string connectionString, string scriptsDirectory, bool seedSampleData)
    {
        CreateDatabaseIfMissing(connectionString);

        var session = new SqlServerSession(connectionString);
        RunScript(session, ReadScript(scriptsDirectory, SchemaFileName));

        if (seedSampleData && IsEmpty(session))
        {
            // Nạp dữ liệu mẫu trọn gói: lỗi giữa chừng thì không để lại dữ liệu dở dang.
            string seed = ReadScript(scriptsDirectory, SeedFileName);
            session.InTransaction(() => RunScript(session, seed));
        }
    }

    private static void CreateDatabaseIfMissing(string connectionString)
    {
        SqlConnectionStringBuilder builder;
        try
        {
            builder = new SqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException ex)
        {
            throw new RepositoryException($"Chuỗi kết nối trong appsettings.json không hợp lệ: {ex.Message}", ex);
        }

        string databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new RepositoryException("Chuỗi kết nối phải có tên cơ sở dữ liệu (Database=...).");
        }

        // Kết nối vào CSDL hệ thống "master" để tạo CSDL của chương trình.
        builder.InitialCatalog = "master";
        var master = new SqlServerSession(builder.ConnectionString);

        // Tên CSDL đi qua tham số @Name và QUOTENAME, không ghép chuỗi trực tiếp.
        master.NonQuery(
            "IF DB_ID(@Name) IS NULL "
            + "BEGIN "
            + "DECLARE @Sql NVARCHAR(400) = N'CREATE DATABASE ' + QUOTENAME(@Name); "
            + "EXEC sp_executesql @Sql; "
            + "END",
            p => p.AddText("@Name", databaseName, 128));
    }

    private static bool IsEmpty(SqlServerSession session)
    {
        int accounts = session.Query("SELECT COUNT(*) AS Total FROM dbo.Accounts;", null, r => r.ReadInt("Total"))[0];
        int categories = session.Query("SELECT COUNT(*) AS Total FROM dbo.Categories;", null, r => r.ReadInt("Total"))[0];
        return accounts == 0 && categories == 0;
    }

    private static string ReadScript(string scriptsDirectory, string fileName)
    {
        string path = Path.Combine(scriptsDirectory, fileName);
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new RepositoryException($"Không đọc được script CSDL '{path}': {ex.Message}", ex);
        }
    }

    /// <summary>Chạy từng khối lệnh của script; các khối được ngăn cách bằng một dòng chỉ có chữ GO.</summary>
    private static void RunScript(SqlServerSession session, string script)
    {
        foreach (string batch in SplitBatches(script))
        {
            session.NonQuery(batch);
        }
    }

    internal static IReadOnlyList<string> SplitBatches(string script)
    {
        return GoLine().Split(script)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0 && !IsOnlyComments(batch))
            .ToList();
    }

    private static bool IsOnlyComments(string batch)
    {
        return batch.Split('\n').All(line => line.Trim().Length == 0 || line.TrimStart().StartsWith("--", StringComparison.Ordinal));
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoLine();
}
