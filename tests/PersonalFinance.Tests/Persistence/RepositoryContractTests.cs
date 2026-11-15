using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Tests.Persistence;

/// <summary>
/// Bộ test chung cho mọi loại kho. Hai lớp con bên dưới chạy đúng các test này
/// trên kho bộ nhớ và kho JSON: kho nào cũng phải giữ cùng một hợp đồng IRepository.
/// </summary>
public abstract class RepositoryContractTests
{
    protected abstract IRepository<Category> CreateRepository();

    private static Category NewCategory(string name = "Ăn uống")
    {
        return new Category(Guid.NewGuid(), name, CategoryKind.Expense);
    }

    [Fact]
    public void NewRepository_IsEmpty()
    {
        IRepository<Category> repository = CreateRepository();

        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void Add_ThenFindById_ReturnsSameObject()
    {
        IRepository<Category> repository = CreateRepository();
        Category category = NewCategory();

        repository.Add(category);

        Assert.Same(category, repository.FindById(category.Id));
        Assert.Single(repository.GetAll());
    }

    [Fact]
    public void FindById_WhenMissing_ReturnsNull()
    {
        IRepository<Category> repository = CreateRepository();

        Assert.Null(repository.FindById(Guid.NewGuid()));
    }

    [Fact]
    public void Add_DuplicateId_Throws()
    {
        IRepository<Category> repository = CreateRepository();
        Category category = NewCategory();
        repository.Add(category);

        Assert.Throws<InvalidOperationException>(() => repository.Add(category));
    }

    [Fact]
    public void Update_WhenMissing_Throws()
    {
        IRepository<Category> repository = CreateRepository();

        Assert.Throws<InvalidOperationException>(() => repository.Update(NewCategory()));
    }

    [Fact]
    public void Remove_DeletesOnlyThatItem()
    {
        IRepository<Category> repository = CreateRepository();
        Category food = NewCategory("Ăn uống");
        Category transport = NewCategory("Đi lại");
        repository.Add(food);
        repository.Add(transport);

        repository.Remove(food.Id);

        Assert.Null(repository.FindById(food.Id));
        Category remaining = Assert.Single(repository.GetAll());
        Assert.Equal("Đi lại", remaining.Name);
    }

    [Fact]
    public void GetAll_ReturnsSnapshot_NotAffectedByLaterChanges()
    {
        IRepository<Category> repository = CreateRepository();
        repository.Add(NewCategory());

        IReadOnlyList<Category> snapshot = repository.GetAll();
        repository.Add(NewCategory("Đi lại"));

        Assert.Single(snapshot);
    }
}

public class InMemoryRepositoryTests : RepositoryContractTests
{
    protected override IRepository<Category> CreateRepository()
    {
        return new InMemoryRepository<Category>();
    }
}

public class JsonRepositoryTests : RepositoryContractTests, IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), "PersonalFinanceTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    protected override IRepository<Category> CreateRepository()
    {
        return JsonDataStore.Open(_directory).Categories;
    }
}
