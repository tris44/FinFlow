using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Chuẩn bị CSDL khi chương trình khởi động, để máy mới chỉ cần chạy là dùng được:
/// 1) tạo database nếu chưa có; 2) chạy 01_schema.sql (tạo bảng còn thiếu);
/// 3) nếu được phép và CSDL còn trống thì chạy 02_seed.sql để nạp dữ liệu mẫu;
/// 4) nếu chưa có người dùng nào thì chạy 03_default_users.sql (luôn chạy, để luôn đăng nhập được);
/// 5) nếu bảng Bills vừa được tạo lần này thì chạy 04_sample_bills.sql (hóa đơn mẫu cho CSDL có dữ liệu mẫu);
/// 6) tương tự, bảng SavingsGoals vừa tạo thì chạy 05_sample_goals.sql;
/// 7) CSDL cũ vừa được thêm cột Users.DisplayName thì chạy 06_sample_household.sql (tên hiển thị, người dùng "thanhvien").
/// 8) bảng CategoryRules vừa tạo thì chạy 08_sample_rules.sql (quy tắc tự phân loại mẫu).
/// Ngoài ra: 07_ledger_directory.sql tạo danh bạ đăng nhập ở CSDL gốc; sổ của người đăng ký mới chỉ chạy 01_schema.sql.
/// </summary>
internal static partial class DatabaseInitializer
{
    public const string SchemaFileName = "01_schema.sql";
    public const string SeedFileName = "02_seed.sql";
    public const string DefaultUsersFileName = "03_default_users.sql";
    public const string SampleBillsFileName = "04_sample_bills.sql";
    public const string SampleGoalsFileName = "05_sample_goals.sql";
    public const string SampleHouseholdFileName = "06_sample_household.sql";
    public const string LedgerDirectoryFileName = "07_ledger_directory.sql";
    public const string SampleRulesFileName = "08_sample_rules.sql";

    public static void EnsureReady(string connectionString, string scriptsDirectory, bool seedSampleData)
    {
        CreateDatabaseIfMissing(connectionString);

        var session = new SqlServerSession(connectionString);

        // Ghi nhớ trước khi chạy schema: CSDL cũ (tạo từ bản N2 trở về trước) chưa có bảng Bills.
        bool billsTableIsNew = !TableExists(session, "dbo.Bills");
        bool goalsTableIsNew = !TableExists(session, "dbo.SavingsGoals");
        bool rulesTableIsNew = !TableExists(session, "dbo.CategoryRules");
        bool usersAreFromOldVersion = TableExists(session, "dbo.Users") && !ColumnExists(session, "dbo.Users", "DisplayName");
        RunScript(session, ReadScript(scriptsDirectory, SchemaFileName));

        if (seedSampleData && IsEmpty(session))
        {
            // Nạp dữ liệu mẫu trọn gói: lỗi giữa chừng thì không để lại dữ liệu dở dang.
            string seed = ReadScript(scriptsDirectory, SeedFileName);
            session.InTransaction(() => RunScript(session, seed));
        }

        if (Count(session, "dbo.Users") == 0)
        {
            string users = ReadScript(scriptsDirectory, DefaultUsersFileName);
            session.InTransaction(() => RunScript(session, users));
        }

        // Chỉ nạp hóa đơn mẫu đúng một lần, khi bảng vừa ra đời; người dùng xoá hết hóa đơn thì không nạp lại.
        if (seedSampleData && billsTableIsNew)
        {
            string bills = ReadScript(scriptsDirectory, SampleBillsFileName);
            session.InTransaction(() => RunScript(session, bills));
        }

        if (seedSampleData && goalsTableIsNew)
        {
            string goals = ReadScript(scriptsDirectory, SampleGoalsFileName);
            session.InTransaction(() => RunScript(session, goals));
        }

        if (seedSampleData && rulesTableIsNew)
        {
            string rules = ReadScript(scriptsDirectory, SampleRulesFileName);
            session.InTransaction(() => RunScript(session, rules));
        }

        if (seedSampleData && usersAreFromOldVersion)
        {
            string household = ReadScript(scriptsDirectory, SampleHouseholdFileName);
            session.InTransaction(() => RunScript(session, household));
        }
    }

    /// <summary>Tạo (nếu chưa có) danh bạ đăng nhập ở CSDL gốc và ghi người dùng sẵn có của sổ gốc vào đó.</summary>
    public static void EnsureLedgerDirectory(string connectionString, string scriptsDirectory)
    {
        var session = new SqlServerSession(connectionString);
        RunScript(session, ReadScript(scriptsDirectory, LedgerDirectoryFileName));
    }

    /// <summary>
    /// Tạo CSDL trống cho sổ của người vừa đăng ký: chỉ có bảng, không có dữ liệu mẫu hay người dùng mặc định.
    /// </summary>
    public static void CreateLedgerDatabase(string connectionString, string scriptsDirectory)
    {
        CreateDatabaseIfMissing(connectionString);
        var session = new SqlServerSession(connectionString);
        RunScript(session, ReadScript(scriptsDirectory, SchemaFileName));
    }

    /// <summary>Xoá CSDL của một sổ (dọn dẹp khi đăng ký hỏng giữa chừng). Không có thì bỏ qua.</summary>
    public static void DropDatabase(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        string databaseName = builder.InitialCatalog;
        builder.InitialCatalog = "master";
        SqlConnection.ClearAllPools();

        new SqlServerSession(builder.ConnectionString).NonQuery(
            "IF DB_ID(@Name) IS NOT NULL "
            + "BEGIN "
            + "DECLARE @Sql NVARCHAR(600) = N'ALTER DATABASE ' + QUOTENAME(@Name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; '"
            + " + N'DROP DATABASE ' + QUOTENAME(@Name); "
            + "EXEC sp_executesql @Sql; "
            + "END",
            p => p.AddText("@Name", databaseName, 128));
    }

    private static bool TableExists(SqlServerSession session, string table)
    {
        return session.Query(
            "SELECT CASE WHEN OBJECT_ID(@Table, N'U') IS NULL THEN 0 ELSE 1 END AS Found;",
            p => p.AddText("@Table", table, 128),
            r => r.ReadInt("Found"))[0] == 1;
    }

    private static bool ColumnExists(SqlServerSession session, string table, string column)
    {
        return session.Query(
            "SELECT CASE WHEN COL_LENGTH(@Table, @Column) IS NULL THEN 0 ELSE 1 END AS Found;",
            p =>
            {
                p.AddText("@Table", table, 128);
                p.AddText("@Column", column, 128);
            },
            r => r.ReadInt("Found"))[0] == 1;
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
        return Count(session, "dbo.Accounts") == 0 && Count(session, "dbo.Categories") == 0;
    }

    /// <param name="table">Tên bảng cố định trong code (không bao giờ là dữ liệu người dùng nhập).</param>
    private static int Count(SqlServerSession session, string table)
    {
        return session.Query($"SELECT COUNT(*) AS Total FROM {table};", null, r => r.ReadInt("Total"))[0];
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
