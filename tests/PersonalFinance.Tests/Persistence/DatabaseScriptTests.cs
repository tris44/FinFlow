using PersonalFinance.Infrastructure.Persistence.SqlServer;

namespace PersonalFinance.Tests.Persistence;

/// <summary>Kiểm tra cách tách script SQL thành các khối lệnh (không cần CSDL thật).</summary>
public class DatabaseScriptTests
{
    [Fact]
    public void SplitBatches_SplitsOnGoLines_AndSkipsCommentOnlyBlocks()
    {
        const string script = """
            -- chỉ có chú thích
            GO
            CREATE TABLE A (Id INT);
            go
              GO  
            INSERT INTO A VALUES (1); -- GO ở cuối dòng này không phải dấu ngăn
            GO
            """;

        IReadOnlyList<string> batches = DatabaseInitializer.SplitBatches(script);

        Assert.Equal(2, batches.Count);
        Assert.Equal("CREATE TABLE A (Id INT);", batches[0]);
        Assert.StartsWith("INSERT INTO A VALUES (1);", batches[1]);
    }

    [Fact]
    public void SchemaAndSeedScripts_ShipWithTheSolution()
    {
        string root = FindSolutionRoot();

        string schema = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SchemaFileName));
        string seed = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SeedFileName));

        Assert.Equal(12, DatabaseInitializer.SplitBatches(schema).Count(batch => batch.Contains("CREATE TABLE")));
        Assert.True(seed.Split("INSERT INTO").Length - 1 >= 60, "Dữ liệu mẫu phải có ít nhất 60 bản ghi.");

        string users = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.DefaultUsersFileName));
        Assert.Contains("N'Owner'", users);
        Assert.Contains("N'Member'", users);
        Assert.Contains("N'Viewer'", users);

        // Hóa đơn mẫu phủ đủ 4 trạng thái của máy trạng thái.
        string bills = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SampleBillsFileName));
        foreach (string status in new[] { "N'Pending'", "N'Overdue'", "N'Paid'", "N'Cancelled'" })
        {
            Assert.Contains(status, bills);
        }

        // Mục tiêu mẫu và phần nâng cấp CSDL cũ đi kèm solution.
        Assert.True(File.Exists(Path.Combine(root, "Database", DatabaseInitializer.SampleGoalsFileName)));

        // CSDL tạo từ bản cũ được nâng lên hộ 3 vai trò; câu INSERT có điều kiện nên chạy lại không tạo trùng.
        string household = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SampleHouseholdFileName));
        Assert.Contains("IF NOT EXISTS", household);
        Assert.Contains("N'Member'", household);
        Assert.Contains("CK_Users_Role", schema[schema.IndexOf("Nâng cấp CSDL", StringComparison.Ordinal)..]);
    }

    [Fact]
    public void LedgerDirectoryAndRuleScripts_AreRerunnable()
    {
        string root = FindSolutionRoot();
        string schema = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SchemaFileName));
        string directory = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.LedgerDirectoryFileName));
        string rules = File.ReadAllText(Path.Combine(root, "Database", DatabaseInitializer.SampleRulesFileName));

        // Danh bạ đăng nhập: tên đăng nhập là khoá chính; người dùng sẵn có của sổ gốc được ghi vào, không trùng.
        Assert.Contains("CONSTRAINT PK_LedgerLogins PRIMARY KEY", directory);
        Assert.Contains("00000000-0000-0000-0000-000000000001", directory);
        Assert.Contains("WHERE NOT EXISTS", directory);

        // Quy tắc phân loại: xoá hạng mục thì quy tắc xoá theo; quy tắc mẫu không chèn trùng.
        Assert.Contains("ON DELETE CASCADE", schema);
        Assert.Contains("dbo.CategoryRules", schema);
        Assert.Contains("NOT EXISTS", rules);
    }

    private static string FindSolutionRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "PersonalFinance.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Không tìm thấy thư mục solution.");
    }
}
