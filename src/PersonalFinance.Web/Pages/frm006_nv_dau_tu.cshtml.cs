using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm006_nv_dau_tu: danh mục đầu tư (cổ phiếu, chứng chỉ quỹ, vàng): thêm mã, mua, bán, cập nhật giá,
/// chọn cách tính giá vốn (mẫu Strategy) và xem lịch sử lệnh.
/// </summary>
public class Frm006NvDauTuModel : PageBase
{
    /// <summary>Cookie nhớ cách tính giá vốn người dùng đã chọn (mỗi lượt yêu cầu tạo bộ service mới nên phải nhớ ở đây).</summary>
    public const string StrategyCookie = "pf.costbasis";

    private readonly IClock _clock;

    public Frm006NvDauTuModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    [BindProperty]
    public NewAssetInput NewAsset { get; set; } = new();

    [BindProperty]
    public OrderInput Order { get; set; } = new();

    [BindProperty]
    public decimal? NewPrice { get; set; }

    public IReadOnlyList<Holding> Holdings { get; private set; } = [];

    public Portfolio Portfolio { get; private set; } = null!;

    public IReadOnlyList<Trade> Trades { get; private set; } = [];

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public decimal RealizedProfit { get; private set; }

    public void OnGet()
    {
        Load();
        Order.Date = _clock.Today;
    }

    /// <summary>Đổi cách tính giá vốn. Chỉ ảnh hưởng các lệnh bán sau này; lệnh đã bán giữ nguyên lãi/lỗ đã ghi.</summary>
    public IActionResult OnPostStrategy(string name)
    {
        ICostBasisStrategy? chosen = App.Portfolio.AvailableStrategies.FirstOrDefault(s => s.GetType().Name == name);
        if (chosen is not null)
        {
            Response.Cookies.Append(StrategyCookie, name, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(365) });
            Success = $"Từ giờ các lệnh bán tính giá vốn theo: {chosen.Name}.";
        }

        return RedirectToPage();
    }

    public IActionResult OnPostAddAsset()
    {
        Load();
        if (string.IsNullOrWhiteSpace(NewAsset.Symbol))
        {
            FieldError("NewAsset.Symbol", "Hãy nhập mã.");
        }

        if (string.IsNullOrWhiteSpace(NewAsset.Name))
        {
            FieldError("NewAsset.Name", "Hãy nhập tên.");
        }

        if (NewAsset.Price is null or <= 0)
        {
            FieldError("NewAsset.Price", "Giá hiện tại phải lớn hơn 0.");
        }

        return ModelState.IsValid
            && Run(() => App.Portfolio.AddAsset(NewAsset.Kind, NewAsset.Symbol!.Trim().ToUpperInvariant(), NewAsset.Name!.Trim(), NewAsset.Price!.Value),
                $"Đã thêm mã {NewAsset.Symbol?.Trim().ToUpperInvariant()}.")
            ? RedirectToPage()
            : Page();
    }

    public IActionResult OnPostTrade()
    {
        Load();
        if (Order.HoldingId is null)
        {
            FieldError("Order.HoldingId", "Hãy chọn mã.");
        }

        if (Order.AccountId is null)
        {
            FieldError("Order.AccountId", "Hãy chọn tài khoản.");
        }

        if (Order.Quantity is null or <= 0)
        {
            FieldError("Order.Quantity", "Số lượng phải lớn hơn 0.");
        }

        if (Order.UnitPrice is null or <= 0)
        {
            FieldError("Order.UnitPrice", "Giá phải lớn hơn 0.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        bool buy = Order.Side == TradeSide.Buy;
        string message = $"Đã {(buy ? "mua" : "bán")} {Format.Quantity(Order.Quantity!.Value)} đơn vị, giá {Format.Money(Order.UnitPrice!.Value)}.";
        bool ok = Run(
            () =>
            {
                Trade trade = buy
                    ? App.Portfolio.Buy(Order.HoldingId!.Value, Order.AccountId!.Value, Order.Date, Order.Quantity.Value, Order.UnitPrice.Value)
                    : App.Portfolio.Sell(Order.HoldingId!.Value, Order.AccountId!.Value, Order.Date, Order.Quantity.Value, Order.UnitPrice.Value);
                if (!buy)
                {
                    message += $" Lãi/lỗ đã thực hiện: {Format.Money(trade.RealizedProfit)} ({App.Portfolio.Strategy.Name}).";
                }
            },
            message);
        if (ok)
        {
            Success = message;
            return RedirectToPage();
        }

        return Page();
    }

    public IActionResult OnPostPrice(Guid id)
    {
        Load();
        if (NewPrice is null or <= 0)
        {
            ModelState.AddModelError(string.Empty, "Giá mới phải lớn hơn 0.");
            return Page();
        }

        return Run(() => App.Portfolio.UpdatePrice(id, NewPrice.Value), "Đã cập nhật giá.") ? RedirectToPage() : Page();
    }

    public IActionResult OnPostDeleteAsset(Guid id)
    {
        Load();
        return Run(() => App.Portfolio.DeleteAsset(id), "Đã xoá mã khỏi danh mục.") ? RedirectToPage() : Page();
    }

    /// <summary>Áp cách tính giá vốn đã lưu trong cookie (nếu có) trước khi làm bất cứ việc gì.</summary>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (Request.Cookies.TryGetValue(StrategyCookie, out string? saved))
        {
            ICostBasisStrategy? strategy = App.Portfolio.AvailableStrategies.FirstOrDefault(s => s.GetType().Name == saved);
            if (strategy is not null)
            {
                App.Portfolio.UseStrategy(strategy);
            }
        }

        base.OnPageHandlerExecuting(context);
    }

    private void Load()
    {
        Holdings = App.Portfolio.GetHoldings();
        Portfolio = App.Portfolio.GetPortfolio();
        Trades = App.Portfolio.GetTrades();
        Accounts = App.Accounts.GetAll();
        RealizedProfit = Trades.Sum(t => t.RealizedProfit);
    }

    public sealed class NewAssetInput
    {
        public AssetKind Kind { get; set; } = AssetKind.Stock;

        public string? Symbol { get; set; }

        public string? Name { get; set; }

        public decimal? Price { get; set; }
    }

    public sealed class OrderInput
    {
        public TradeSide Side { get; set; } = TradeSide.Buy;

        public Guid? HoldingId { get; set; }

        public Guid? AccountId { get; set; }

        public DateOnly Date { get; set; }

        public decimal? Quantity { get; set; }

        public decimal? UnitPrice { get; set; }
    }
}
