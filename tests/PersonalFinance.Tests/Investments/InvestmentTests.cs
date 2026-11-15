using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;

namespace PersonalFinance.Tests.Investments;

public class InvestmentTests
{
    private static readonly DateOnly January = new(2026, 1, 10);
    private static readonly DateOnly February = new(2026, 2, 10);

    private static Holding HoldingWithTwoLots()
    {
        var holding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 30_000m));
        holding.Buy(January, 100m, 10_000m);
        holding.Buy(February, 100m, 20_000m);
        return holding;
    }

    [Fact]
    public void Asset_NormalizesSymbolAndRejectsBadData()
    {
        var stock = new Stock(" fpt ", " FPT Corp ", 100_000m);

        Assert.Equal("FPT", stock.Symbol);
        Assert.Equal("FPT Corp", stock.Name);
        Assert.Throws<DomainException>(() => new Stock("", "FPT", 1m));
        Assert.Throws<DomainException>(() => new Stock("FPT", " ", 1m));
        Assert.Throws<DomainException>(() => new Stock("FPT", "FPT", 0m));
    }

    [Fact]
    public void UpdatePrice_ChangesPriceAndRejectsNonPositive()
    {
        var gold = new Gold("SJC", "Vàng SJC", 8_000_000m);

        gold.UpdatePrice(8_500_000m);

        Assert.Equal(8_500_000m, gold.CurrentPrice);
        Assert.Throws<DomainException>(() => gold.UpdatePrice(0m));
    }

    [Fact]
    public void Stock_RejectsFractionalQuantity_ButGoldAndFundAllowIt()
    {
        var stockHolding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 100_000m));
        var goldHolding = new Holding(Guid.NewGuid(), new Gold("SJC", "Vàng SJC", 8_000_000m));
        var fundHolding = new Holding(Guid.NewGuid(), new Fund("VFM", "Quỹ VFM", 20_000m));

        Assert.Throws<DomainException>(() => stockHolding.Buy(January, 1.5m, 100_000m));
        goldHolding.Buy(January, 1.5m, 8_000_000m);
        fundHolding.Buy(January, 10.25m, 20_000m);

        Assert.Equal(0m, stockHolding.Quantity);
        Assert.Equal(1.5m, goldHolding.Quantity);
        Assert.Equal(10.25m, fundHolding.Quantity);
    }

    [Fact]
    public void AssetFactory_CreatesClassMatchingKind()
    {
        Assert.IsType<Stock>(AssetFactory.Create(AssetKind.Stock, "FPT", "FPT Corp", 1m));
        Assert.IsType<Fund>(AssetFactory.Create(AssetKind.Fund, "VFM", "Quỹ VFM", 1m));
        Assert.IsType<Gold>(AssetFactory.Create(AssetKind.Gold, "SJC", "Vàng SJC", 1m));
    }

    [Fact]
    public void Buy_AddsLotAndUpdatesTotals()
    {
        Holding holding = HoldingWithTwoLots();

        Assert.Equal(2, holding.Lots.Count);
        Assert.Equal(200m, holding.Quantity);
        Assert.Equal(3_000_000m, holding.CostBasis);
        Assert.Equal(15_000m, holding.AverageCost);
        Assert.Equal(6_000_000m, holding.MarketValue);
        Assert.Equal(3_000_000m, holding.UnrealizedProfit);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Buy_NonPositiveQuantity_Throws(int quantity)
    {
        var holding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 30_000m));

        Assert.Throws<DomainException>(() => holding.Buy(January, quantity, 10_000m));
    }

    [Fact]
    public void Buy_FutureDateOrNonPositivePrice_Throws()
    {
        var holding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 30_000m));
        DateOnly tomorrow = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

        Assert.Throws<DomainException>(() => holding.Buy(tomorrow, 10m, 10_000m));
        Assert.Throws<DomainException>(() => holding.Buy(January, 10m, 0m));
        Assert.Empty(holding.Lots);
    }

    [Fact]
    public void Sell_MoreThanHeld_ThrowsAndKeepsLots()
    {
        Holding holding = HoldingWithTwoLots();

        Assert.Throws<DomainException>(() => holding.Sell(February, 201m, 30_000m, new FifoCostStrategy()));
        Assert.Equal(200m, holding.Quantity);
        Assert.Equal(2, holding.Lots.Count);
    }

    [Fact]
    public void Sell_WithAverageCost_UsesAveragePriceForCost()
    {
        Holding holding = HoldingWithTwoLots();

        decimal profit = holding.Sell(February, 50m, 30_000m, new AverageCostStrategy());

        // Giá vốn bình quân 15.000; bán 50 với giá 30.000: lãi 50 x (30.000 - 15.000).
        Assert.Equal(750_000m, profit);
        Assert.Equal(150m, holding.Quantity);
        Assert.Equal(2_250_000m, holding.CostBasis);
        Lot remaining = Assert.Single(holding.Lots);
        Assert.Equal(15_000m, remaining.UnitCost);
        Assert.Equal(January, remaining.Date);
    }

    [Fact]
    public void Sell_WithFifo_UsesOldestLotsFirst()
    {
        Holding holding = HoldingWithTwoLots();

        decimal profit = holding.Sell(February, 50m, 30_000m, new FifoCostStrategy());

        // Lô cũ nhất giá 10.000 được bán trước: lãi 50 x (30.000 - 10.000).
        Assert.Equal(1_000_000m, profit);
        Assert.Equal(150m, holding.Quantity);
        Assert.Equal(2_500_000m, holding.CostBasis);
        Assert.Equal(2, holding.Lots.Count);
        Assert.Equal(50m, holding.Lots[0].Quantity);
        Assert.Equal(10_000m, holding.Lots[0].UnitCost);
    }

    [Fact]
    public void Sell_WithFifo_AcrossSeveralLots()
    {
        Holding holding = HoldingWithTwoLots();

        decimal profit = holding.Sell(February, 150m, 30_000m, new FifoCostStrategy());

        // Giá vốn: 100 x 10.000 + 50 x 20.000 = 2.000.000; tiền bán 4.500.000.
        Assert.Equal(2_500_000m, profit);
        Lot remaining = Assert.Single(holding.Lots);
        Assert.Equal(50m, remaining.Quantity);
        Assert.Equal(20_000m, remaining.UnitCost);
    }

    [Fact]
    public void Sell_Everything_GivesSameProfitWithEitherStrategy()
    {
        Holding averageHolding = HoldingWithTwoLots();
        Holding fifoHolding = HoldingWithTwoLots();

        decimal averageProfit = averageHolding.Sell(February, 200m, 30_000m, new AverageCostStrategy());
        decimal fifoProfit = fifoHolding.Sell(February, 200m, 30_000m, new FifoCostStrategy());

        Assert.Equal(3_000_000m, averageProfit);
        Assert.Equal(averageProfit, fifoProfit);
        Assert.Empty(averageHolding.Lots);
        Assert.Empty(fifoHolding.Lots);
        Assert.Equal(0m, averageHolding.AverageCost);
    }

    [Fact]
    public void Sell_FutureDate_ThrowsAndKeepsLots()
    {
        Holding holding = HoldingWithTwoLots();
        DateOnly tomorrow = DateOnly.FromDateTime(DateTime.Today).AddDays(1);

        Assert.Throws<DomainException>(() => holding.Sell(tomorrow, 10m, 30_000m, new FifoCostStrategy()));
        Assert.Equal(200m, holding.Quantity);
    }

    [Fact]
    public void Sell_AtLowerPrice_ReturnsLoss()
    {
        Holding holding = HoldingWithTwoLots();

        decimal profit = holding.Sell(February, 100m, 12_000m, new AverageCostStrategy());

        Assert.Equal(-300_000m, profit);
    }

    [Fact]
    public void Portfolio_SumsHoldingsAndComputesAllocation()
    {
        var stockHolding = new Holding(Guid.NewGuid(), new Stock("FPT", "FPT Corp", 30_000m));
        stockHolding.Buy(January, 100m, 20_000m);
        var goldHolding = new Holding(Guid.NewGuid(), new Gold("SJC", "Vàng SJC", 9_000_000m));
        goldHolding.Buy(January, 1m, 8_000_000m);

        var portfolio = new Portfolio([stockHolding, goldHolding]);
        IReadOnlyDictionary<AssetKind, decimal> allocation = portfolio.GetAllocation();

        Assert.Equal(12_000_000m, portfolio.TotalMarketValue);
        Assert.Equal(10_000_000m, portfolio.TotalCostBasis);
        Assert.Equal(2_000_000m, portfolio.TotalUnrealizedProfit);
        Assert.Equal(0.25m, allocation[AssetKind.Stock]);
        Assert.Equal(0.75m, allocation[AssetKind.Gold]);
    }

    [Fact]
    public void Portfolio_WhenEmpty_HasZeroTotalsAndNoAllocation()
    {
        var portfolio = new Portfolio([]);

        Assert.Equal(0m, portfolio.TotalMarketValue);
        Assert.Empty(portfolio.GetAllocation());
    }
}
