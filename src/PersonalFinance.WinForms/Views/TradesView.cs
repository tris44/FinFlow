using PersonalFinance.Domain.Investments;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Views;

/// <summary>Tab "Lịch sử đầu tư": các lệnh mua bán đã thực hiện, chỉ để xem.</summary>
internal sealed class TradesView : EntityListView
{
    private readonly PortfolioService _portfolioService;

    public TradesView(PortfolioService portfolioService)
    {
        _portfolioService = portfolioService;

        AddColumn("Ngày");
        AddColumn("Lệnh");
        AddColumn("Mã");
        AddColumn("Số lượng", alignRight: true);
        AddColumn("Giá", alignRight: true);
        AddColumn("Thành tiền", alignRight: true);
        AddColumn("Tài khoản");
        AddColumn("Lãi/lỗ đã thực hiện", alignRight: true);

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        foreach (Trade trade in _portfolioService.GetTrades())
        {
            AddRow(
                trade.Id,
                DisplayText.Date(trade.Date),
                DisplayText.Of(trade.Side),
                trade.Holding.Asset.Symbol,
                DisplayText.Quantity(trade.Quantity),
                DisplayText.Money(trade.UnitPrice),
                DisplayText.Money(trade.Total),
                trade.Account.Name,
                trade.Side == TradeSide.Sell ? DisplayText.Money(trade.RealizedProfit) : string.Empty);
        }
    }
}
