using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Services.Import;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Import;

/// <summary>Nhập sao kê: xem trước có gợi ý hạng mục và dòng trùng; ghi trọn gói, cập nhật số dư như ghi tay.</summary>
public class StatementImportTests
{
    private const string Csv = "Ngày,Nội dung,Số tiền\n"
        + "14/11/2026,THANH TOAN GRAB CAR,-85000\n"
        + "17/11/2026,GRAB FOOD COM TAM,-72000\n"
        + "19/11/2026,HOAN TIEN SHOPEE,49000\n";

    private readonly ServiceTestContext _ctx = new();
    private readonly CategoryRuleService _rules;
    private readonly StatementImportService _import;
    private readonly Account _momo;

    public StatementImportTests()
    {
        _ctx.CategoryService.CreateDefaultsIfEmpty();
        _rules = new CategoryRuleService(new InMemoryRepository<CategoryRule>(), _ctx.Categories, _ctx.Session);
        _rules.Create("grab", Cat("Đi lại").Id);
        _rules.Create("grab food", Cat("Ăn uống").Id);
        _rules.Create("hoàn tiền", Cat("Thu nhập khác").Id);
        _import = new StatementImportService(
            _ctx.Accounts, _ctx.Transactions, _rules, _ctx.TransactionService, _ctx.Clock, _ctx.UnitOfWork, _ctx.Session);
        _momo = _ctx.AccountService.Create(AccountKind.EWallet, "Ví MoMo", 300_000m);
    }

    [Fact]
    public void Preview_SuggestsCategoriesByRule_InDateOrder()
    {
        (IReadOnlyList<ImportPreviewRow> rows, _) = _import.Preview(_momo.Id, Csv);

        Assert.Equal(["Đi lại", "Ăn uống", "Thu nhập khác"], rows.Select(r => r.SuggestedCategory!.Name));
        Assert.All(rows, r => Assert.False(r.LikelyDuplicate));
        Assert.Empty(_ctx.Transactions.GetAll()); // xem trước không ghi gì
    }

    [Fact]
    public void Import_RecordsEachLine_AndUpdatesBalance()
    {
        int count = _import.Import(_momo.Id, Items(Csv));

        Assert.Equal(3, count);
        Assert.Equal(300_000m - 85_000m - 72_000m + 49_000m, _ctx.Accounts.FindById(_momo.Id)!.Balance);
        Assert.Contains(_ctx.Transactions.GetAll(), t => t.Note == "GRAB FOOD COM TAM" && t.Category!.Name == "Ăn uống");
    }

    [Fact]
    public void Preview_AfterImport_FlagsLikelyDuplicates()
    {
        _import.Import(_momo.Id, Items(Csv));
        (IReadOnlyList<ImportPreviewRow> rows, _) = _import.Preview(_momo.Id, Csv);
        Assert.All(rows, r => Assert.True(r.LikelyDuplicate));
    }

    [Fact]
    public void Import_IncomesFirst_SoBalanceNeverDipsBelowZeroMidway()
    {
        Account empty = _ctx.AccountService.Create(AccountKind.Cash, "Ví trống", 0m);
        var items = new List<ImportItem>
        {
            new(new DateOnly(2026, 11, 10), 50_000m, TransactionKind.Expense, "An sang", Cat("Ăn uống").Id),
            new(new DateOnly(2026, 11, 12), 100_000m, TransactionKind.Income, "Ban do cu", Cat("Thu nhập khác").Id),
        };

        _import.Import(empty.Id, items);
        Assert.Equal(50_000m, _ctx.Accounts.FindById(empty.Id)!.Balance);
    }

    [Fact]
    public void Import_TotalExpenseTooLarge_RejectedAndNothingRecorded()
    {
        var items = new List<ImportItem>
        {
            new(new DateOnly(2026, 11, 10), 400_000m, TransactionKind.Expense, "Mua sam", Cat("Mua sắm").Id),
        };

        var ex = Assert.Throws<DomainException>(() => _import.Import(_momo.Id, items));
        Assert.Contains("lớn hơn số tiền", ex.Message);
        Assert.Empty(_ctx.Transactions.GetAll());
        Assert.Equal(300_000m, _ctx.Accounts.FindById(_momo.Id)!.Balance);
    }

    [Fact]
    public void Import_FutureDate_Rejected()
    {
        var items = new List<ImportItem>
        {
            new(ServiceTestContext.Today.AddDays(1), 10_000m, TransactionKind.Expense, "Mai", Cat("Ăn uống").Id),
        };

        Assert.Throws<DomainException>(() => _import.Import(_momo.Id, items));
        Assert.Empty(_ctx.Transactions.GetAll());
    }

    [Fact]
    public void Import_WrongCategoryKind_Rejected()
    {
        var items = new List<ImportItem>
        {
            new(new DateOnly(2026, 11, 10), 10_000m, TransactionKind.Expense, "Sai loai", Cat("Lương").Id),
        };

        Assert.ThrowsAny<DomainException>(() => _import.Import(_momo.Id, items));
    }

    [Fact]
    public void Viewer_CannotPreviewOrImport()
    {
        _ctx.Session.SignIn(ServiceTestContext.Viewer);
        Assert.Throws<PermissionDeniedException>(() => _import.Preview(_momo.Id, Csv));
        Assert.Throws<PermissionDeniedException>(() => _import.Import(_momo.Id, []));
    }

    private List<ImportItem> Items(string csv)
    {
        return _import.Preview(_momo.Id, csv).Rows
            .Select(r => new ImportItem(r.Line.Date, r.Line.Amount, r.Line.Kind, r.Line.Description, r.SuggestedCategory!.Id))
            .ToList();
    }

    private Category Cat(string name)
    {
        return _ctx.Categories.GetAll().Single(c => c.Name == name);
    }
}
