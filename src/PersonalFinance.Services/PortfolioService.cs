using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Time;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case "Mua / bán tài sản đầu tư" và "Cập nhật giá, xem lãi lỗ danh mục".</summary>
public class PortfolioService
{
    private readonly IRepository<Holding> _holdings;
    private readonly IRepository<Trade> _trades;
    private readonly IRepository<Account> _accounts;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserSession _session;

    /// <param name="strategies">Các cách tính giá vốn được hỗ trợ; phần tử đầu là cách mặc định.</param>
    public PortfolioService(
        IRepository<Holding> holdings,
        IRepository<Trade> trades,
        IRepository<Account> accounts,
        IReadOnlyList<ICostBasisStrategy> strategies,
        IClock clock,
        IUnitOfWork unitOfWork,
        UserSession session)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        if (strategies.Count == 0)
        {
            throw new ArgumentException("Cần ít nhất một cách tính giá vốn.", nameof(strategies));
        }

        _holdings = holdings;
        _trades = trades;
        _accounts = accounts;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _session = session;
        AvailableStrategies = strategies;
        Strategy = strategies[0];
    }

    public IReadOnlyList<ICostBasisStrategy> AvailableStrategies { get; }

    /// <summary>Cách tính giá vốn đang dùng cho các lệnh bán tiếp theo.</summary>
    public ICostBasisStrategy Strategy { get; private set; }

    /// <summary>Mẫu Strategy: đổi cách tính giá vốn ngay lúc chương trình đang chạy.</summary>
    public void UseStrategy(ICostBasisStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        Strategy = strategy;
    }

    public IReadOnlyList<Holding> GetHoldings()
    {
        return _holdings.GetAll();
    }

    public Portfolio GetPortfolio()
    {
        return new Portfolio(_holdings.GetAll());
    }

    /// <summary>Lịch sử lệnh, mới nhất đứng trước.</summary>
    public IReadOnlyList<Trade> GetTrades()
    {
        return _trades.GetAll().OrderByDescending(trade => trade.Date).ToList();
    }

    /// <summary>Thêm một tài sản để theo dõi; lúc đầu chưa nắm giữ đơn vị nào.</summary>
    public Holding AddAsset(AssetKind kind, string symbol, string name, decimal currentPrice)
    {
        _session.Require(Permission.ModifyData);
        Asset asset = AssetFactory.Create(kind, symbol, name, currentPrice);

        foreach (Holding existing in _holdings.GetAll())
        {
            if (existing.Asset.Symbol == asset.Symbol)
            {
                throw new DomainException($"Đã có tài sản mang mã '{asset.Symbol}'.");
            }
        }

        var holding = new Holding(Guid.NewGuid(), asset);
        _holdings.Add(holding);
        return holding;
    }

    public void UpdatePrice(Guid holdingId, decimal newPrice)
    {
        _session.Require(Permission.ModifyData);
        Holding holding = _holdings.Require(holdingId, "tài sản");
        holding.Asset.UpdatePrice(newPrice);
        _holdings.Update(holding);
    }

    /// <summary>
    /// Mua tài sản bằng tiền của một tài khoản.
    /// Quy tắc nghiệp vụ: tiền phải được trừ đúng bằng giá trị lệnh; nếu bất kỳ điều kiện nào
    /// không thoả thì không có gì thay đổi (không trừ tiền, không thêm lô).
    /// </summary>
    public Trade Buy(Guid holdingId, Guid accountId, DateOnly date, decimal quantity, decimal unitPrice)
    {
        _session.Require(Permission.ModifyData);
        Holding holding = _holdings.Require(holdingId, "tài sản");
        Account account = _accounts.Require(accountId, "tài khoản");

        // 1. Kiểm tra trước những điều có thể kiểm tra mà chưa thay đổi gì.
        _clock.EnsureNotInFuture(date, "Ngày mua");
        holding.Asset.EnsureValidQuantity(quantity);
        decimal total = quantity * unitPrice;

        if (total > account.AvailableToSpend)
        {
            throw new DomainException(
                string.Create(
                    System.Globalization.CultureInfo.GetCultureInfo("vi-VN"),
                    $"Tài khoản '{account.Name}' không đủ tiền để mua: cần {total:N0}, chỉ được chi tối đa {account.AvailableToSpend:N0}."));
        }

        // 2. Thêm lô (có thể bị từ chối vì giá không hợp lệ; khi đó tiền chưa bị trừ).
        holding.Buy(date, quantity, unitPrice);

        // 3. Trừ tiền: chắc chắn thành công vì đã kiểm tra ở bước 1.
        account.Withdraw(total);

        var trade = new Trade(Guid.NewGuid(), date, TradeSide.Buy, holding, account, quantity, unitPrice);
        Save(holding, account, trade);
        return trade;
    }

    /// <summary>Bán tài sản, tiền bán cộng vào một tài khoản. Giá vốn tính theo <see cref="Strategy"/>.</summary>
    public Trade Sell(Guid holdingId, Guid accountId, DateOnly date, decimal quantity, decimal unitPrice)
    {
        _session.Require(Permission.ModifyData);
        Holding holding = _holdings.Require(holdingId, "tài sản");
        Account account = _accounts.Require(accountId, "tài khoản");

        _clock.EnsureNotInFuture(date, "Ngày bán");

        // Bị từ chối (bán quá số đang có...) thì ngoại lệ ném ra ở đây, tiền chưa được cộng.
        decimal realizedProfit = holding.Sell(quantity, unitPrice, Strategy);

        account.Deposit(quantity * unitPrice);

        var trade = new Trade(
            Guid.NewGuid(), date, TradeSide.Sell, holding, account, quantity, unitPrice, realizedProfit);
        Save(holding, account, trade);
        return trade;
    }

    /// <summary>Quy tắc: chỉ xoá được tài sản chưa từng có lệnh mua bán.</summary>
    public void DeleteAsset(Guid holdingId)
    {
        _session.Require(Permission.ModifyData);
        Holding holding = _holdings.Require(holdingId, "tài sản");

        foreach (Trade trade in _trades.GetAll())
        {
            if (trade.Holding.Id == holdingId)
            {
                throw new DomainException($"Không thể xoá '{holding.Asset.Symbol}' vì đã có lệnh mua bán.");
            }
        }

        _holdings.Remove(holdingId);
    }

    /// <summary>Lưu vị thế (kèm các lô), số dư tài khoản và lệnh trong cùng một giao dịch CSDL.</summary>
    private void Save(Holding holding, Account account, Trade trade)
    {
        _unitOfWork.Execute(() =>
        {
            _holdings.Update(holding);
            _accounts.Update(account);
            _trades.Add(trade);
        });
    }
}
