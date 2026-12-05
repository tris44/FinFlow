using Microsoft.Data.SqlClient;
using PersonalFinance.Infrastructure.Persistence.SqlServer;

namespace PersonalFinance.Tests.Integration;

/// <summary>
/// Một CSDL thật, dùng riêng cho MỘT test: tạo trên SQL Server LocalDB với tên ngẫu nhiên,
/// chạy đúng các script trong thư mục Database/ như lúc chương trình khởi động, rồi xoá khi test xong.
/// Nhờ mỗi test có CSDL riêng, các test không ảnh hưởng nhau và không đụng vào CSDL "PersonalFinance" đang dùng.
/// </summary>
internal sealed class LocalDbDatabase : IDisposable
{
    private const string Server = @"(localdb)\MSSQLLocalDB";

    public LocalDbDatabase(bool seedSampleData = true)
    {
        Name = "FinFlowTest_" + Guid.NewGuid().ToString("N")[..12];
        ConnectionString = ConnectionTo(Name);
        ScriptsDirectory = Path.Combine(FindSolutionRoot(), "Database");
        Store = SqlServerDataStore.Open(ConnectionString, ScriptsDirectory, seedSampleData);
    }

    public string Name { get; }

    public string ConnectionString { get; }

    public string ScriptsDirectory { get; }

    /// <summary>Bộ kho mở lúc tạo CSDL.</summary>
    public SqlServerDataStore Store { get; }

    /// <summary>Mở một bộ kho MỚI trên cùng CSDL, giống một lượt yêu cầu web khác: dùng để chắc chắn dữ liệu đã thật sự nằm trong CSDL.</summary>
    public SqlServerDataStore Reconnect()
    {
        return SqlServerDataStore.Connect(ConnectionString);
    }

    /// <summary>Đếm số dòng của một bảng (tên bảng cố định trong test, không phải dữ liệu nhập).</summary>
    public int Count(string table)
    {
        return new SqlServerSession(ConnectionString)
            .Query($"SELECT COUNT(*) AS Total FROM {table};", null, r => r.GetInt32(0))[0];
    }

    /// <summary>Gửi thẳng một câu lệnh SQL, đi vòng qua mọi quy tắc của tầng Domain.</summary>
    public int Execute(string sql, Action<SqlParameterCollection>? bind = null)
    {
        return new SqlServerSession(ConnectionString).NonQuery(sql, bind);
    }

    public void Dispose()
    {
        // Kết nối test tắt bể kết nối (Pooling=false), nên lúc này không còn kết nối nào giữ CSDL.
        using var connection = new SqlConnection(ConnectionTo("master"));
        connection.Open();
        using var command = new SqlCommand(
            "IF DB_ID(@Name) IS NOT NULL BEGIN "
            + "DECLARE @Sql NVARCHAR(400) = N'ALTER DATABASE ' + QUOTENAME(@Name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; '"
            + " + N'DROP DATABASE ' + QUOTENAME(@Name) + N';'; "
            + "EXEC sp_executesql @Sql; END",
            connection);
        command.Parameters.AddWithValue("@Name", Name);
        command.ExecuteNonQuery();
    }

    /// <summary>Máy có LocalDB không? Chỉ kiểm tra một lần cho cả lượt chạy test.</summary>
    public static bool IsAvailable => Availability.Value;

    private static readonly Lazy<bool> Availability = new(() =>
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using var connection = new SqlConnection(ConnectionTo("master"));
            connection.Open();
            return true;
        }
        catch (Exception ex) when (ex is SqlException or InvalidOperationException)
        {
            return false;
        }
    });

    private static string ConnectionTo(string database)
    {
        return $"Server={Server};Database={database};Integrated Security=true;TrustServerCertificate=true;Connect Timeout=60;Command Timeout=180;Pooling=false";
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

/// <summary>
/// Nhóm test dùng SQL Server: chạy riêng, không song song với các lớp test khác,
/// để LocalDB không bị tranh tài nguyên khi tạo và xoá CSDL (dễ gây hết thời gian chờ).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SqlServerCollection
{
    public const string Name = "SQL Server LocalDB";
}

/// <summary>
/// Test chỉ chạy khi máy có SQL Server LocalDB; máy không có thì báo "bỏ qua" (Skipped) thay vì báo lỗi,
/// để <c>dotnet test</c> vẫn chạy được trên máy khác.
/// </summary>
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (!LocalDbDatabase.IsAvailable)
        {
            Skip = "Máy này không có SQL Server LocalDB (kiểm tra bằng lệnh: sqllocaldb info).";
        }
    }
}
