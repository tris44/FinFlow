using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Security;
using PersonalFinance.Tests.Fakes;

namespace PersonalFinance.Tests.Services;

/// <summary>Dựng đủ bộ service trên kho bộ nhớ, dùng chung cho các lớp test của tầng Services.</summary>
internal sealed class ServiceTestContext
{
    public static readonly DateOnly SomeDay = new(2026, 10, 15);

    /// <summary>"Hôm nay" cố định của mọi test tầng Services.</summary>
    public static readonly DateOnly Today = new(2026, 11, 20);

    public ServiceTestContext(IUnitOfWork? unitOfWork = null)
    {
        UnitOfWork = unitOfWork ?? new InMemoryUnitOfWork();

        // Mặc định mọi test chạy với quyền Chủ sở hữu; test phân quyền tự đổi người dùng.
        Session.SignIn(Owner);
        BudgetMonitor = new BudgetMonitor(Budgets, Transactions);
        AccountService = new AccountService(Accounts, Transactions, Trades, Bills, Session);
        CategoryService = new CategoryService(Categories, Transactions, Budgets, Bills, Session);
        TransactionService = new TransactionService(
            Accounts, Categories, Transactions, Bills, BudgetMonitor, Clock, UnitOfWork, Session);
        BudgetService = new BudgetService(Budgets, Categories, Transactions, warningThreshold: 0.8m, Session);
        PortfolioService = new PortfolioService(
            Holdings, Trades, Accounts, [new AverageCostStrategy(), new FifoCostStrategy()], Clock, UnitOfWork, Session);
        ReportService = new ReportService(Accounts, Transactions, Holdings, Trades);
        BillService = new BillService(
            Bills, Accounts, Categories, Transactions, BudgetMonitor, Clock, UnitOfWork, Session);
        GoalService = new GoalService(Goals, Clock, Session);
    }

    public static readonly User Owner = new(Guid.NewGuid(), "owner", "PBKDF2-SHA256$1$AA==$AA==", UserRole.Owner);

    public static readonly User Viewer = new(Guid.NewGuid(), "khach", "PBKDF2-SHA256$1$AA==$AA==", UserRole.Viewer);

    public static readonly User Member = new(Guid.NewGuid(), "thanhvien", "PBKDF2-SHA256$1$AA==$AA==", UserRole.Member);

    public UserSession Session { get; } = new();

    public FakeClock Clock { get; } = new(Today);

    public IUnitOfWork UnitOfWork { get; }

    public InMemoryRepository<Account> Accounts { get; } = new();

    public InMemoryRepository<Category> Categories { get; } = new();

    public InMemoryRepository<Transaction> Transactions { get; } = new();

    public InMemoryRepository<Budget> Budgets { get; } = new();

    public InMemoryRepository<Holding> Holdings { get; } = new();

    public InMemoryRepository<Trade> Trades { get; } = new();

    public InMemoryRepository<Bill> Bills { get; } = new();

    public InMemoryRepository<SavingsGoal> Goals { get; } = new();

    public BudgetMonitor BudgetMonitor { get; }

    public AccountService AccountService { get; }

    public CategoryService CategoryService { get; }

    public TransactionService TransactionService { get; }

    public BudgetService BudgetService { get; }

    public PortfolioService PortfolioService { get; }

    public ReportService ReportService { get; }

    public BillService BillService { get; }

    public GoalService GoalService { get; }
}

/// <summary>Người quan sát giả: chỉ ghi lại các cảnh báo nhận được để test kiểm tra.</summary>
internal sealed class RecordingObserver : IBudgetObserver
{
    public List<BudgetAlert> Alerts { get; } = [];

    public void OnBudgetAlert(BudgetAlert alert)
    {
        Alerts.Add(alert);
    }
}
