using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Tests.Entities;

public class CategoryTests
{
    [Fact]
    public void Constructor_TrimsName()
    {
        var category = new Category(Guid.NewGuid(), "  Ăn uống ", CategoryKind.Expense);

        Assert.Equal("Ăn uống", category.Name);
        Assert.Equal(CategoryKind.Expense, category.Kind);
    }

    [Fact]
    public void Constructor_BlankName_Throws()
    {
        Assert.Throws<DomainException>(() => new Category(Guid.NewGuid(), " ", CategoryKind.Income));
    }
}
