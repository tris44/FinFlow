using PersonalFinance.Domain.Investments;
using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>Hộp thoại thêm một tài sản đầu tư để theo dõi.</summary>
internal sealed class AssetDialog : InputDialog
{
    private readonly PortfolioService _portfolioService;
    private readonly ComboBox _kind = CreateCombo();
    private readonly TextBox _symbol = new();
    private readonly TextBox _name = new();
    private readonly NumericUpDown _price = CreateAmountBox();

    public AssetDialog(PortfolioService portfolioService)
        : base("Thêm tài sản")
    {
        _portfolioService = portfolioService;

        AddRow("Loại tài sản", _kind);
        AddRow("Mã", _symbol);
        AddRow("Tên", _name);
        AddRow("Giá hiện tại", _price);

        Fill(_kind, Enum.GetValues<AssetKind>().Select(kind => new ComboItem<AssetKind>(DisplayText.Of(kind), kind)));
    }

    protected override bool TryCommit()
    {
        if (!TryGetSelected(_kind, out AssetKind kind))
        {
            return Warn("Hãy chọn loại tài sản.");
        }

        return UiActions.Run(this, () => _portfolioService.AddAsset(kind, _symbol.Text, _name.Text, _price.Value));
    }
}
