using PersonalFinance.Domain.Investments;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Lịch sử đầu tư": các lệnh mua bán đã thực hiện, chỉ để xem.</summary>
internal sealed class frm007_nv_lich_su_lenh : ListFormBase
{
    private readonly PortfolioService _portfolioService;

    public frm007_nv_lich_su_lenh(PortfolioService portfolioService, bool canModify)
        : base("Lịch sử lệnh mua bán", canModify)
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
