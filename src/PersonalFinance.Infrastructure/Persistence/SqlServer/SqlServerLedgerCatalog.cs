using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Các sổ trên SQL Server: mỗi sổ một CSDL riêng. Sổ gốc là CSDL trong chuỗi kết nối (VD PersonalFinance);
/// sổ của người đăng ký sau đặt tên "&lt;tên CSDL gốc&gt;_&lt;mã sổ&gt;". Danh bạ đăng nhập nằm ở CSDL gốc.
/// Mọi CSDL dùng chung một schema (01_schema.sql), nên các kho SQL không phải sửa gì.
/// </summary>
public sealed class SqlServerLedgerCatalog : ILedgerCatalog, ILedgerProvisioner
{
    private readonly string _defaultConnectionString;
    private readonly string _scriptsDirectory;

    private SqlServerLedgerCatalog(string defaultConnectionString, string scriptsDirectory)
    {
        _defaultConnectionString = defaultConnectionString;
        _scriptsDirectory = scriptsDirectory;
        Directory = new SqlLedgerDirectory(new SqlServerSession(defaultConnectionString));
    }

    public ILedgerDirectory Directory { get; }

    public ILedgerProvisioner Provisioner => this;

    /// <summary>
    /// Chuẩn bị CSDL gốc như trước (bảng, dữ liệu mẫu, người dùng mặc định) và danh bạ đăng nhập,
    /// rồi trả về danh sách sổ. Gọi một lần lúc khởi động.
    /// </summary>
    public static SqlServerLedgerCatalog Prepare(string connectionString, string scriptsDirectory, bool seedSampleData)
    {
        DatabaseInitializer.EnsureReady(connectionString, scriptsDirectory, seedSampleData);
        DatabaseInitializer.EnsureLedgerDirectory(connectionString, scriptsDirectory);
        return new SqlServerLedgerCatalog(connectionString, scriptsDirectory);
    }

    /// <summary>Mỗi lượt yêu cầu mở một bộ kho (một kết nối) riêng trên CSDL của sổ.</summary>
    public IDataStore? Open(Guid ledgerId)
    {
        return SqlServerDataStore.Connect(ConnectionStringFor(ledgerId));
    }

    public void Create(Guid ledgerId, User owner, IReadOnlyList<Category> categories)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(categories);
        if (ledgerId == LedgerIds.Default)
        {
            throw new RepositoryException("Không tạo lại được sổ gốc.");
        }

        string connectionString = ConnectionStringFor(ledgerId);
        DatabaseInitializer.CreateLedgerDatabase(connectionString, _scriptsDirectory);

        // Chủ sổ và danh mục mặc định ghi trọn gói.
        var session = new SqlServerSession(connectionString);
        var users = new SqlUserRepository(session);
        var categoryRepository = new SqlCategoryRepository(session);
        session.InTransaction(() =>
        {
            users.Add(owner);
            foreach (Category category in categories)
            {
                categoryRepository.Add(category);
            }
        });
    }

    public void Delete(Guid ledgerId)
    {
        if (ledgerId != LedgerIds.Default)
        {
            DatabaseInitializer.DropDatabase(ConnectionStringFor(ledgerId));
        }
    }

    /// <summary>Chuỗi kết nối tới CSDL của một sổ: giống chuỗi gốc, chỉ khác tên CSDL.</summary>
    public string ConnectionStringFor(Guid ledgerId)
    {
        if (ledgerId == LedgerIds.Default)
        {
            return _defaultConnectionString;
        }

        var builder = new SqlConnectionStringBuilder(_defaultConnectionString);
        builder.InitialCatalog = $"{builder.InitialCatalog}_{ledgerId:N}";
        return builder.ConnectionString;
    }
}
