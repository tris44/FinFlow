using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Tests.EdgeCases;

/// <summary>Các tình huống xấu của việc đọc/ghi file: chương trình phải báo lỗi rõ ràng chứ không sập.</summary>
public class StorageEdgeCaseTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "PersonalFinanceTests", Guid.NewGuid().ToString("N"));

    public StorageEdgeCaseTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    private void WriteFile(string fileName, string content)
    {
        File.WriteAllText(Path.Combine(_directory, fileName), content);
    }

    [Fact]
    public void EmptyFile_IsReportedAsCorrupted()
    {
        WriteFile("accounts.json", string.Empty);

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }

    [Fact]
    public void FileContainingGarbage_IsReportedAsCorrupted()
    {
        WriteFile("transactions.json", "đây không phải JSON");

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }

    [Fact]
    public void FileContainingNull_IsTreatedAsEmpty()
    {
        WriteFile("accounts.json", "null");

        Assert.Empty(JsonDataStore.Open(_directory).Accounts.GetAll());
    }

    [Fact]
    public void UnknownKindInFile_IsReportedAsCorrupted()
    {
        WriteFile(
            "accounts.json",
            $$"""[ { "Id": "{{Guid.NewGuid()}}", "Kind": "Bitcoin", "Name": "Ví", "Balance": 0 } ]""");

        Assert.Throws<RepositoryException>(() => JsonDataStore.Open(_directory));
    }

    [Fact]
    public void WhenFileCannotBeWritten_SaveReportsRepositoryException()
    {
        JsonDataStore store = JsonDataStore.Open(_directory);

        // Chiếm chỗ của file dữ liệu bằng một thư mục cùng tên để việc ghi chắc chắn thất bại.
        Directory.CreateDirectory(Path.Combine(_directory, "categories.json"));

        Assert.Throws<RepositoryException>(
            () => store.Categories.Add(new Category(Guid.NewGuid(), "Ăn uống", CategoryKind.Expense)));
    }

    [Fact]
    public void DataDirectoryIsCreatedWhenMissing_EvenNested()
    {
        string nested = Path.Combine(_directory, "a", "b", "data");

        JsonDataStore.Open(nested);

        Assert.True(Directory.Exists(nested));
    }
}
