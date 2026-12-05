using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;
using PersonalFinance.Infrastructure.Configuration;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Auditing;
using PersonalFinance.Services.Import;
using PersonalFinance.Services.Security;
using PersonalFinance.Web.Common;

namespace PersonalFinance.Web.Composition;

/// <summary>
/// Bộ service đã lắp ráp sẵn cho MỘT lượt yêu cầu web (một lần bấm nút, một lần mở trang).
/// Mỗi lượt có bộ riêng, nên hai người dùng đăng nhập cùng lúc không dùng lẫn phiên của nhau.
/// Đây là phần lắp ráp (composition root) giống hàm Compose() của bản WinForms trước đây.
/// </summary>
public sealed class AppServices
{
    private AppServices(
        UserSession session,
        AuthService auth,
        AccountService accounts,
        CategoryService categories,
        TransactionService transactions,
        BudgetService budgets,
        PortfolioService portfolio,
        ReportService reports,
        BillService bills,
        AuditService audit,
        PlanningService planning,
        GoalService goals,
        CategoryRuleService rules,
        StatementImportService import,
        MemberService members,
        RegistrationService registration,
        LedgerLoginService login,
        Guid ledgerId,
        IClock clock,
        BudgetAlertCollector budgetAlerts)
    {
        Session = session;
        Auth = auth;
        Accounts = accounts;
        Categories = categories;
        Transactions = transactions;
        Budgets = budgets;
        Portfolio = portfolio;
        Reports = reports;
        Bills = bills;
        Audit = audit;
        Planning = planning;
        Goals = goals;
        Rules = rules;
        Import = import;
        Members = members;
        Registration = registration;
        Login = login;
        LedgerId = ledgerId;
        Clock = clock;
        BudgetAlerts = budgetAlerts;
    }

    public UserSession Session { get; }

    public AuthService Auth { get; }

    public AccountService Accounts { get; }

    public CategoryService Categories { get; }

    public TransactionService Transactions { get; }

    public BudgetService Budgets { get; }

    public PortfolioService Portfolio { get; }

    public ReportService Reports { get; }

    public BillService Bills { get; }

    public AuditService Audit { get; }

    /// <summary>Dự báo số dư 30 ngày và đánh giá quỹ khẩn cấp.</summary>
    public PlanningService Planning { get; }

    public GoalService Goals { get; }

    /// <summary>Quy tắc tự phân loại (từ khóa → hạng mục).</summary>
    public CategoryRuleService Rules { get; }

    /// <summary>Nhập sao kê ngân hàng từ file CSV.</summary>
    public StatementImportService Import { get; }

    public MemberService Members { get; }

    /// <summary>Đăng ký tài khoản mới, kèm một sổ riêng.</summary>
    public RegistrationService Registration { get; }

    /// <summary>Đăng nhập: tìm sổ của tên đăng nhập rồi kiểm tra mật khẩu trong sổ đó.</summary>
    public LedgerLoginService Login { get; }

    /// <summary>Mã sổ của lượt yêu cầu này.</summary>
    public Guid LedgerId { get; }

    /// <summary>"Hôm nay" của chương trình (ngày thật, hoặc ngày cố định khi demo).</summary>
    public IClock Clock { get; }

    /// <summary>Người quan sát (mẫu Observer) gom các cảnh báo ngân sách phát sinh trong lượt yêu cầu này.</summary>
    public BudgetAlertCollector BudgetAlerts { get; }

    public bool CanModify => Session.Can(Permission.ModifyData);

    public bool CanViewAuditLog => Session.Can(Permission.ViewAuditLog);

    public bool CanManageMembers => Session.Can(Permission.ManageMembers);

    public static AppServices Create(
        CurrentLedger ledger, ILedgerCatalog ledgers, UserSession session, IClock clock, IPasswordHasher hasher, AppConfig config)
    {
        IDataStore store = ledger.Store;

        // Mẫu Decorator: bọc mỗi kho để mọi lần thêm/sửa/xoá đều được ghi nhật ký,
        // không sửa kho nào, không sửa service nào.
        IRepository<T> Audited<T>(IRepository<T> inner, string entityType, Func<T, string> describe)
            where T : class, IEntity
        {
            return new AuditingRepository<T>(inner, store.AuditLog, session, clock, entityType, describe);
        }

        IRepository<Account> accounts = Audited(store.Accounts, "Tài khoản", AuditDescriptions.Account);
        IRepository<Category> categories = Audited(store.Categories, "Danh mục", AuditDescriptions.Category);
        IRepository<Transaction> transactions = Audited(store.Transactions, "Giao dịch", AuditDescriptions.Transaction);
        IRepository<Budget> budgets = Audited(store.Budgets, "Ngân sách", AuditDescriptions.Budget);
        IRepository<Holding> holdings = Audited(store.Holdings, "Tài sản đầu tư", AuditDescriptions.Holding);
        IRepository<Trade> trades = Audited(store.Trades, "Lệnh mua bán", AuditDescriptions.Trade);
        IRepository<Bill> bills = Audited(store.Bills, "Hóa đơn", AuditDescriptions.Bill);
        IRepository<SavingsGoal> goals = Audited(store.Goals, "Mục tiêu", AuditDescriptions.Goal);
        IRepository<CategoryRule> rules = Audited(store.Rules, "Quy tắc phân loại", AuditDescriptions.Rule);

        // Mẫu Observer: BudgetMonitor là chủ thể, BudgetAlertCollector là người quan sát của bản web.
        var budgetMonitor = new BudgetMonitor(budgets, transactions);
        var budgetAlerts = new BudgetAlertCollector();
        budgetMonitor.Subscribe(budgetAlerts);

        // Mẫu Strategy: cách tính giá vốn mặc định lấy từ cấu hình, đứng đầu danh sách.
        ICostBasisStrategy[] strategies = config.UsesFifoByDefault
            ? [new FifoCostStrategy(), new AverageCostStrategy()]
            : [new AverageCostStrategy(), new FifoCostStrategy()];

        var transactionService = new TransactionService(
            accounts, categories, transactions, bills, budgetMonitor, clock, store.UnitOfWork, session);
        var ruleService = new CategoryRuleService(rules, categories, session);

        return new AppServices(
            session,
            new AuthService(store.Users, hasher, session),
            new AccountService(accounts, transactions, trades, bills, session),
            new CategoryService(categories, transactions, budgets, bills, session),
            transactionService,
            new BudgetService(budgets, categories, transactions, config.BudgetWarningThreshold, session),
            new PortfolioService(holdings, trades, accounts, strategies, clock, store.UnitOfWork, session),
            new ReportService(accounts, transactions, holdings, trades),
            new BillService(bills, accounts, categories, transactions, budgetMonitor, clock, store.UnitOfWork, session),
            new AuditService(store.AuditLog, session),
            new PlanningService(accounts, transactions, bills, clock),
            new GoalService(goals, clock, session),
            ruleService,
            new StatementImportService(accounts, transactions, ruleService, transactionService, clock, store.UnitOfWork, session),
            new MemberService(store.Users, hasher, store.AuditLog, clock, session, ledgers.Directory, ledger.Id),
            new RegistrationService(ledgers.Directory, ledgers.Provisioner, hasher),
            new LedgerLoginService(ledgers.Directory, id => ledgers.Open(id)?.Users, hasher, session),
            ledger.Id,
            clock,
            budgetAlerts);
    }
}
