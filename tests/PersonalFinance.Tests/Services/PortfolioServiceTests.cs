using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Tests.Fakes;
using PersonalFinance.Services;

namespace PersonalFinance.Tests.Services;

public class PortfolioServiceTests
{
    private static readonly DateOnly January = new(2026, 1, 10);
    private static readonly DateOnly February = new(2026, 2, 10);
    private static readonly DateOnly March = new(2026, 3, 10);

    private readonly ServiceTestContext _context = new();
    private readonly Account _bank;
    private readonly Holding _fpt;

    public PortfolioServiceTests()
    {
        _bank = _context.AccountService.Create(AccountKind.Bank, "Đầu tư", 10_000_000m, bankName: "BIDV");
        _fpt = _context.PortfolioService.AddAsset(AssetKind.Stock, "fpt", "FPT Corp", 30_000m);
    }

    private PortfolioService Service => _context.PortfolioService;

    [Fact]
    public void AddAsset_DuplicateSymbol_Throws()
    {
        Assert.Throws<DomainException>(() => Service.AddAsset(AssetKind.Stock, "FPT", "Trùng mã", 1m));
        Assert.Single(Service.GetHoldings());
    }

    [Fact]
    public void Buy_DeductsMoneyAddsLotAndRecordsTrade()
    {
        Trade trade = Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);

        Assert.Equal(9_000_000m, _bank.Balance);
        Assert.Equal(100m, _fpt.Quantity);
        Assert.Equal(TradeSide.Buy, trade.Side);
        Assert.Equal(1_000_000m, trade.Total);
        Assert.Same(trade, Assert.Single(Service.GetTrades()));
    }

    [Fact]
    public void Buy_WhenAccountCannotAfford_ChangesNothing()
    {
        Assert.Throws<DomainException>(() => Service.Buy(_fpt.Id, _bank.Id, January, 2_000m, 10_000m));

        Assert.Equal(10_000_000m, _bank.Balance);
        Assert.Equal(0m, _fpt.Quantity);
        Assert.Empty(Service.GetTrades());
    }

    [Fact]
    public void Buy_WhenQuantityInvalidForAsset_ChangesNothing()
    {
        Assert.Throws<DomainException>(() => Service.Buy(_fpt.Id, _bank.Id, January, 1.5m, 10_000m));

        Assert.Equal(10_000_000m, _bank.Balance);
        Assert.Empty(_fpt.Lots);
    }

    [Fact]
    public void Buy_WhenDateInFuture_ChangesNothing()
    {
        DateOnly tomorrow = ServiceTestContext.Today.AddDays(1);

        Assert.Throws<DomainException>(() => Service.Buy(_fpt.Id, _bank.Id, tomorrow, 10m, 10_000m));

        Assert.Equal(10_000_000m, _bank.Balance);
        Assert.Empty(_fpt.Lots);
        Assert.Empty(Service.GetTrades());
    }

    [Fact]
    public void Sell_AddsMoneyAndRecordsRealizedProfit_WithDefaultAverageCost()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);
        Service.Buy(_fpt.Id, _bank.Id, February, 100m, 20_000m);

        Trade sale = Service.Sell(_fpt.Id, _bank.Id, March, 50m, 30_000m);

        Assert.Equal(750_000m, sale.RealizedProfit);
        Assert.Equal(10_000_000m - 3_000_000m + 1_500_000m, _bank.Balance);
        Assert.Equal(150m, _fpt.Quantity);
        Assert.Equal(3, Service.GetTrades().Count);
    }

    [Fact]
    public void UseStrategy_ChangesHowNextSaleIsCosted()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);
        Service.Buy(_fpt.Id, _bank.Id, February, 100m, 20_000m);
        ICostBasisStrategy fifo = Service.AvailableStrategies.Single(strategy => strategy is FifoCostStrategy);

        Service.UseStrategy(fifo);
        Trade sale = Service.Sell(_fpt.Id, _bank.Id, March, 50m, 30_000m);

        Assert.Same(fifo, Service.Strategy);
        Assert.Equal(1_000_000m, sale.RealizedProfit);
    }

    [Fact]
    public void Sell_MoreThanHeld_ChangesNothing()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);

        Assert.Throws<DomainException>(() => Service.Sell(_fpt.Id, _bank.Id, March, 101m, 30_000m));

        Assert.Equal(9_000_000m, _bank.Balance);
        Assert.Equal(100m, _fpt.Quantity);
        Assert.Single(Service.GetTrades());
    }

    [Fact]
    public void Sell_WhenDateInFuture_ChangesNothing()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);
        DateOnly tomorrow = ServiceTestContext.Today.AddDays(1);

        Assert.Throws<DomainException>(() => Service.Sell(_fpt.Id, _bank.Id, tomorrow, 10m, 30_000m));

        Assert.Equal(9_000_000m, _bank.Balance);
        Assert.Equal(100m, _fpt.Quantity);
        Assert.Single(Service.GetTrades());
    }

    [Fact]
    public void Buy_WhenSavingFails_ReportsError()
    {
        var failing = new FailingUnitOfWork();
        var context = new ServiceTestContext(failing);
        Account bank = context.AccountService.Create(AccountKind.Bank, "Đầu tư", 10_000_000m, bankName: "BIDV");
        Holding fpt = context.PortfolioService.AddAsset(AssetKind.Stock, "FPT", "FPT Corp", 30_000m);

        Assert.Throws<RepositoryException>(
            () => context.PortfolioService.Buy(fpt.Id, bank.Id, January, 100m, 10_000m));

        Assert.Equal(1, failing.Attempts);
        Assert.Empty(context.PortfolioService.GetTrades());
    }

    [Fact]
    public void UpdatePrice_ChangesMarketValue()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);

        Service.UpdatePrice(_fpt.Id, 50_000m);

        Assert.Equal(5_000_000m, Service.GetPortfolio().TotalMarketValue);
        Assert.Equal(4_000_000m, Service.GetPortfolio().TotalUnrealizedProfit);
    }

    [Fact]
    public void DeleteAsset_OnlyWhenNeverTraded()
    {
        Holding gold = Service.AddAsset(AssetKind.Gold, "SJC", "Vàng SJC", 8_000_000m);
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);

        Assert.Throws<DomainException>(() => Service.DeleteAsset(_fpt.Id));
        Service.DeleteAsset(gold.Id);

        Assert.Same(_fpt, Assert.Single(Service.GetHoldings()));
    }

    [Fact]
    public void AccountWithTrades_CannotBeDeleted()
    {
        Service.Buy(_fpt.Id, _bank.Id, January, 100m, 10_000m);

        Assert.Throws<DomainException>(() => _context.AccountService.Delete(_bank.Id));
    }
}
