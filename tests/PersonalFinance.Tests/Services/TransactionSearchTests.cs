using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

/// <summary>F1.3.4 Tìm kiếm, lọc giao dịch theo nhiều tiêu chí.</summary>
public class TransactionSearchTests
{
    private static readonly DateOnly Today = ServiceTestContext.Today;

    private readonly ServiceTestContext _context = new();
    private readonly Account _bank;
    private readonly Account _wallet;
    private readonly Category _salary;
    private readonly Category _food;

    public TransactionSearchTests()
    {
        _bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 0m, bankName: "VCB");
        _wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 0m);
        _salary = _context.CategoryService.Create("Lương", CategoryKind.Income);
        _food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);

        _context.TransactionService.AddIncome(Today.AddDays(-20), 10_000_000m, _bank.Id, _salary.Id, "Lương tháng");
        _context.TransactionService.AddTransfer(Today.AddDays(-10), 1_000_000m, _bank.Id, _wallet.Id, "Rút tiền");
        _context.TransactionService.AddExpense(Today.AddDays(-5), 200_000m, _wallet.Id, _food.Id, "Đi chợ");
        _context.TransactionService.AddExpense(Today, 50_000m, _wallet.Id, _food.Id, "Cà phê");
    }

    private IReadOnlyList<Transaction> Search(TransactionFilter filter)
    {
        return _context.TransactionService.Search(filter);
    }

    [Fact]
    public void EmptyFilter_ReturnsAll_NewestFirst()
    {
        IReadOnlyList<Transaction> result = Search(new TransactionFilter());

        Assert.Equal(4, result.Count);
        Assert.Equal(Today, result[0].Date);
    }

    [Fact]
    public void DateRange_IsInclusive()
    {
        IReadOnlyList<Transaction> result = Search(new TransactionFilter(From: Today.AddDays(-10), To: Today.AddDays(-5)));

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void ByAccount_IncludesTransfersInAndOut()
    {
        // Ví có: khoản chuyển vào (tài khoản đến) và 2 khoản chi.
        Assert.Equal(3, Search(new TransactionFilter(AccountId: _wallet.Id)).Count);
        // Lương có: khoản thu và khoản chuyển đi.
        Assert.Equal(2, Search(new TransactionFilter(AccountId: _bank.Id)).Count);
    }

    [Fact]
    public void CombinedCriteria_MustAllMatch()
    {
        IReadOnlyList<Transaction> result = Search(new TransactionFilter(
            Kind: TransactionKind.Expense, CategoryId: _food.Id, Keyword: "CHỢ"));

        Transaction only = Assert.Single(result);
        Assert.Equal("Đi chợ", only.Note);
    }

    [Fact]
    public void Keyword_AlsoMatchesCategoryName()
    {
        Assert.Equal(2, Search(new TransactionFilter(Keyword: "ăn uống")).Count);
    }

    [Fact]
    public void FromAfterTo_IsRejected()
    {
        Assert.Throws<DomainException>(() => Search(new TransactionFilter(From: Today, To: Today.AddDays(-1))));
    }
}
