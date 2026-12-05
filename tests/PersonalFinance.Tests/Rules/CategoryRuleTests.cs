using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Rules;

/// <summary>Quy tắc tự phân loại: so khớp không dấu, từ khóa dài nhất thắng, đúng loại thu hoặc chi.</summary>
public class CategoryRuleTests
{
    private readonly ServiceTestContext _ctx = new();
    private readonly InMemoryRepository<CategoryRule> _rules = new();
    private readonly CategoryRuleService _service;
    private readonly Category _food;
    private readonly Category _transport;
    private readonly Category _salary;

    public CategoryRuleTests()
    {
        _ctx.CategoryService.CreateDefaultsIfEmpty();
        _food = Find("Ăn uống");
        _transport = Find("Đi lại");
        _salary = Find("Lương");
        _service = new CategoryRuleService(_rules, _ctx.Categories, _ctx.Session);
    }

    [Theory]
    [InlineData("Ăn  trưa Đà Lạt", "an trua da lat")]
    [InlineData("ĐIỆN THOẠI", "dien thoai")]
    [InlineData("  Grab   Food ", "grab food")]
    public void Normalize_RemovesVietnameseMarks_LowercasesAndCollapsesSpaces(string input, string expected)
    {
        Assert.Equal(expected, CategoryRule.Normalize(input));
    }

    [Theory]
    [InlineData("THANH TOAN GRAB 12/11", true)]
    [InlineData("Grab Food cơm tấm", true)]
    [InlineData("gráb", true)] // gõ nhầm dấu vẫn khớp
    [InlineData("GOJEK", false)]
    [InlineData("", false)]
    public void Matches_IgnoresCaseAndDiacritics(string text, bool expected)
    {
        var rule = new CategoryRule(Guid.NewGuid(), "Grab", _transport);
        Assert.Equal(expected, rule.Matches(text));
    }

    [Theory]
    [InlineData("a")]
    [InlineData(" ")]
    [InlineData("123456789012345678901234567890123456789012345678901")]
    public void Keyword_LengthOutOfRange_Rejected(string keyword)
    {
        Assert.Throws<DomainException>(() => new CategoryRule(Guid.NewGuid(), keyword, _food));
    }

    [Fact]
    public void Suggest_LongestKeywordWins()
    {
        _service.Create("grab", _transport.Id);
        _service.Create("grab food", _food.Id);

        Assert.Equal(_food.Id, _service.Suggest("GRAB FOOD COM TAM", CategoryKind.Expense)!.Id);
        Assert.Equal(_transport.Id, _service.Suggest("THANH TOAN GRAB CAR", CategoryKind.Expense)!.Id);
        Assert.Null(_service.Suggest("HIGHLANDS COFFEE", CategoryKind.Expense));
    }

    [Fact]
    public void Suggest_OnlyRulesOfTheSameKind()
    {
        _service.Create("lương", _salary.Id);

        Assert.Equal(_salary.Id, _service.Suggest("TRA LUONG THANG 11", CategoryKind.Income)!.Id);
        Assert.Null(_service.Suggest("TRA LUONG THANG 11", CategoryKind.Expense));
    }

    [Fact]
    public void Create_SameKeywordIgnoringMarksAndCase_Rejected()
    {
        _service.Create("Grab", _transport.Id);
        var ex = Assert.Throws<DomainException>(() => _service.Create("GRÁB", _food.Id));
        Assert.Contains("Đã có quy tắc", ex.Message);
    }

    [Fact]
    public void Update_ChangesKeywordAndCategory_AndKeepsUniqueness()
    {
        CategoryRule a = _service.Create("grab", _transport.Id);
        _service.Create("be", _transport.Id);

        _service.Update(a.Id, "grab food", _food.Id);
        Assert.Equal(_food.Id, _service.Suggest("grab food", CategoryKind.Expense)!.Id);
        Assert.Throws<DomainException>(() => _service.Update(a.Id, "BE", _transport.Id));
    }

    [Fact]
    public void Viewer_CannotChangeRules_ButCanUseSuggestions()
    {
        _service.Create("grab", _transport.Id);
        _ctx.Session.SignIn(ServiceTestContext.Viewer);

        Assert.Throws<PermissionDeniedException>(() => _service.Create("shopee", _food.Id));
        Assert.Throws<PermissionDeniedException>(() => _service.Delete(_rules.GetAll()[0].Id));
        Assert.NotNull(_service.Suggest("grab", CategoryKind.Expense));
    }

    [Fact]
    public void RulesOfDeletedCategory_NoLongerApply()
    {
        Category gifts = _ctx.CategoryService.Create("Quà tặng", CategoryKind.Expense);
        _service.Create("qua tang", gifts.Id);
        _ctx.CategoryService.Delete(gifts.Id);

        Assert.Empty(_service.GetAll());
        Assert.Null(_service.Suggest("MUA QUA TANG", CategoryKind.Expense));
    }

    private Category Find(string name)
    {
        return _ctx.Categories.GetAll().Single(c => c.Name == name);
    }
}
