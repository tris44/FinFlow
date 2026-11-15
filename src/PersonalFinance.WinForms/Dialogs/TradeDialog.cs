using PersonalFinance.Domain.Investments;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại đặt lệnh mua hoặc bán cho một tài sản đã chọn.</summary>
internal sealed class TradeDialog : InputDialog
{
    private readonly PortfolioService _portfolioService;
    private readonly Holding _holding;
    private readonly TradeSide _side;

    private readonly DateTimePicker _date = new()
    {
        Format = DateTimePickerFormat.Short,
        MaxDate = DateTime.Today.AddDays(1).AddTicks(-1),
    };

    private readonly NumericUpDown _quantity = CreateQuantityBox();
    private readonly NumericUpDown _price = CreateAmountBox();
    private readonly ComboBox _account = CreateCombo();

    public TradeDialog(
        PortfolioService portfolioService, AccountService accountService, Holding holding, TradeSide side)
        : base($"{DisplayText.Of(side)} {holding.Asset.Symbol}")
    {
        _portfolioService = portfolioService;
        _holding = holding;
        _side = side;
        _price.Value = Math.Min(holding.Asset.CurrentPrice, _price.Maximum);

        AddRow("Ngày", _date);
        AddRow($"Số lượng ({holding.Asset.UnitName})", _quantity);
        AddRow("Giá mỗi đơn vị", _price);
        AddRow(side == TradeSide.Buy ? "Trả tiền từ" : "Nhận tiền vào", _account);

        if (side == TradeSide.Sell)
        {
            AddRow("Cách tính giá vốn", new Label { Text = portfolioService.Strategy.Name, AutoSize = true });
        }

        Fill(_account, accountService.GetAll()
            .Select(account => new ComboItem<Guid>($"{account.Name} ({DisplayText.Money(account.Balance)})", account.Id)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_account, out Guid accountId))
        {
            return Warn("Hãy chọn tài khoản. Nếu chưa có, tạo tài khoản ở tab Tài khoản trước.");
        }

        DateOnly date = DateOnly.FromDateTime(_date.Value);
        decimal quantity = _quantity.Value;
        decimal price = _price.Value;

        if (_side == TradeSide.Buy)
        {
            return UiActions.Run(this, () => _portfolioService.Buy(_holding.Id, accountId, date, quantity, price));
        }

        return UiActions.Run(this, () => _portfolioService.Sell(_holding.Id, accountId, date, quantity, price));
    }
}
