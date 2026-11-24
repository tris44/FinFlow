using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Dialogs;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Đầu tư": các tài sản đang theo dõi, giá trị và lãi/lỗ; mua, bán, cập nhật giá.</summary>
internal sealed class frm006_nv_dau_tu : ListFormBase
{
    private readonly PortfolioService _portfolioService;
    private readonly AccountService _accountService;
    private readonly ComboBox _strategy = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210 };
    private readonly Label _totals = new() { AutoSize = true, Margin = new Padding(12, 8, 3, 3) };

    public frm006_nv_dau_tu(PortfolioService portfolioService, AccountService accountService, bool canModify)
        : base("Danh mục đầu tư", canModify)
    {
        _portfolioService = portfolioService;
        _accountService = accountService;

        AddButton("Thêm tài sản", AddAsset);
        AddButton("Mua", () => Trade(TradeSide.Buy));
        AddButton("Bán", () => Trade(TradeSide.Sell));
        AddButton("Cập nhật giá", UpdatePrice);
        AddButton("Xoá", DeleteAsset);
        AddToolbarControl(new Label { Text = "Giá vốn:", AutoSize = true, Margin = new Padding(12, 8, 3, 3) });
        AddToolbarControl(_strategy);
        AddToolbarControl(_totals);

        AddColumn("Mã");
        AddColumn("Tên");
        AddColumn("Loại");
        AddColumn("Số lượng", alignRight: true);
        AddColumn("Giá vốn bình quân", alignRight: true);
        AddColumn("Giá hiện tại", alignRight: true);
        AddColumn("Giá trị", alignRight: true);
        AddColumn("Lãi/lỗ chưa thực hiện", alignRight: true);

        foreach (ICostBasisStrategy strategy in _portfolioService.AvailableStrategies)
        {
            _strategy.Items.Add(new ComboItem<ICostBasisStrategy>(strategy.Name, strategy));
        }

        _strategy.SelectedIndex = 0;
        _strategy.SelectedIndexChanged += (_, _) =>
        {
            if (_strategy.SelectedItem is ComboItem<ICostBasisStrategy> item)
            {
                _portfolioService.UseStrategy(item.Value);
            }
        };

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();
        Portfolio portfolio = _portfolioService.GetPortfolio();

        foreach (Holding holding in portfolio.Holdings)
        {
            DataGridViewRow row = AddRow(
                holding.Id,
                holding.Asset.Symbol,
                holding.Asset.Name,
                DisplayText.Of(holding.Asset.Kind),
                DisplayText.Quantity(holding.Quantity),
                DisplayText.Money(holding.AverageCost),
                DisplayText.Money(holding.Asset.CurrentPrice),
                DisplayText.Money(holding.MarketValue),
                DisplayText.Money(holding.UnrealizedProfit));

            if (holding.UnrealizedProfit < 0m)
            {
                row.DefaultCellStyle.ForeColor = Color.Firebrick;
            }
        }

        _totals.Text =
            $"Tổng giá trị: {DisplayText.Money(portfolio.TotalMarketValue)}   "
            + $"Lãi/lỗ: {DisplayText.Money(portfolio.TotalUnrealizedProfit)}";
    }

    private Holding? FindSelectedHolding()
    {
        if (!TryGetSelectedId(out Guid id))
        {
            return null;
        }

        return _portfolioService.GetHoldings().FirstOrDefault(holding => holding.Id == id);
    }

    private void AddAsset()
    {
        using var dialog = new AssetDialog(_portfolioService);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void Trade(TradeSide side)
    {
        Holding? holding = FindSelectedHolding();
        if (holding is null)
        {
            return;
        }

        using var dialog = new TradeDialog(_portfolioService, _accountService, holding, side);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void UpdatePrice()
    {
        Holding? holding = FindSelectedHolding();
        if (holding is null)
        {
            return;
        }

        using var dialog = new AmountPromptDialog(
            $"Cập nhật giá {holding.Asset.Symbol}",
            "Giá mới",
            holding.Asset.CurrentPrice,
            newPrice => UiActions.Run(this, () => _portfolioService.UpdatePrice(holding.Id, newPrice)));

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteAsset()
    {
        if (!TryGetSelectedId(out Guid id) || !UiActions.Confirm(this, "Xoá tài sản đang chọn?"))
        {
            return;
        }

        if (UiActions.Run(this, () => _portfolioService.DeleteAsset(id)))
        {
            Reload();
        }
    }
}
