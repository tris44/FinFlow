using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Security;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Security;

/// <summary>
/// Phân quyền được chặn ở tầng Service: gọi thẳng Service (không qua giao diện) với vai trò Khách
/// vẫn bị từ chối, và dữ liệu không thay đổi.
/// </summary>
public class PermissionTests
{
    private readonly ServiceTestContext _context = new();
    private readonly Account _wallet;
    private readonly Account _bank;
    private readonly Category _food;
    private readonly Holding _fpt;
    private readonly Bill _rent;

    public PermissionTests()
    {
        // Arrange chung: chủ sở hữu tạo sẵn dữ liệu, rồi chuyển sang tài khoản khách.
        _wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 500_000m);
        _bank = _context.AccountService.Create(AccountKind.Bank, "Đầu tư", 5_000_000m, bankName: "BIDV");
        _food = _context.CategoryService.Create("Ăn uống", CategoryKind.Expense);
        _fpt = _context.PortfolioService.AddAsset(AssetKind.Stock, "FPT", "FPT Corp", 30_000m);
        _rent = _context.BillService.Create(
            "Tiền nhà", 100_000m, _food.Id, _bank.Id, ServiceTestContext.Today, BillFrequency.Monthly);
        _context.Session.SignIn(ServiceTestContext.Viewer);
    }

    public static IEnumerable<object[]> WriteOperations()
    {
        yield return [(Action<PermissionTests>)(t => t._context.AccountService.Create(AccountKind.Cash, "Mới", 0m))];
        yield return [(Action<PermissionTests>)(t => t._context.AccountService.Rename(t._wallet.Id, "Đổi tên"))];
        yield return [(Action<PermissionTests>)(t => t._context.AccountService.Delete(t._wallet.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.CategoryService.Create("Mới", CategoryKind.Expense))];
        yield return [(Action<PermissionTests>)(t => t._context.CategoryService.Rename(t._food.Id, "Đổi tên"))];
        yield return [(Action<PermissionTests>)(t => t._context.CategoryService.Delete(t._food.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 10_000m, t._wallet.Id, t._food.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.TransactionService.AddTransfer(
            ServiceTestContext.SomeDay, 10_000m, t._bank.Id, t._wallet.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.BudgetService.Create(t._food.Id, 2026, 10, 1_000m))];
        yield return [(Action<PermissionTests>)(t => t._context.PortfolioService.AddAsset(AssetKind.Gold, "SJC", "Vàng", 1m))];
        yield return [(Action<PermissionTests>)(t => t._context.PortfolioService.UpdatePrice(t._fpt.Id, 40_000m))];
        yield return [(Action<PermissionTests>)(t => t._context.PortfolioService.Buy(
            t._fpt.Id, t._bank.Id, ServiceTestContext.SomeDay, 10m, 30_000m))];
        yield return [(Action<PermissionTests>)(t => t._context.PortfolioService.DeleteAsset(t._fpt.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.BillService.Create(
            "Điện", 50_000m, t._food.Id, t._wallet.Id, ServiceTestContext.Today, BillFrequency.Monthly))];
        yield return [(Action<PermissionTests>)(t => t._context.BillService.Pay(t._rent.Id, ServiceTestContext.Today))];
        yield return [(Action<PermissionTests>)(t => t._context.BillService.Cancel(t._rent.Id))];
        yield return [(Action<PermissionTests>)(t => t._context.BillService.Delete(t._rent.Id))];
    }

    [Theory]
    [MemberData(nameof(WriteOperations))]
    public void Viewer_CallingAnyWriteOperation_IsDenied(Action<PermissionTests> operation)
    {
        Assert.Throws<PermissionDeniedException>(() => operation(this));
    }

    [Fact]
    public void Viewer_DeniedWrite_ChangesNothing()
    {
        Assert.Throws<PermissionDeniedException>(() => _context.TransactionService.AddExpense(
            ServiceTestContext.SomeDay, 10_000m, _wallet.Id, _food.Id));

        Assert.Equal(500_000m, _wallet.Balance);
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void Viewer_CanStillReadData()
    {
        Assert.Equal(2, _context.AccountService.GetAll().Count);
        Assert.Single(_context.PortfolioService.GetHoldings());
    }

    [Fact]
    public void NobodySignedIn_WriteIsDenied()
    {
        _context.Session.SignOut();

        PermissionDeniedException error = Assert.Throws<PermissionDeniedException>(
            () => _context.AccountService.Create(AccountKind.Cash, "Mới", 0m));
        Assert.Contains("đăng nhập", error.Message);
    }

    [Fact]
    public void PermissionMatrix_OwnerHasAll_ViewerOnlyViews()
    {
        Assert.True(ServiceTestContext.Owner.Has(Permission.ViewData));
        Assert.True(ServiceTestContext.Owner.Has(Permission.ModifyData));
        Assert.True(ServiceTestContext.Viewer.Has(Permission.ViewData));
        Assert.False(ServiceTestContext.Viewer.Has(Permission.ModifyData));
    }
}
