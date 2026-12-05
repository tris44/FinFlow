using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence.SqlServer;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Auditing;
using PersonalFinance.Services.Security;
using PersonalFinance.Tests.Fakes;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Integration;

/// <summary>
/// Test tích hợp: chạy service và kho dữ liệu thật trên SQL Server LocalDB (không dùng kho bộ nhớ),
/// để kiểm tra những thứ chỉ CSDL thật mới chứng minh được: script tạo bảng, giao dịch CSDL,
/// ràng buộc CHECK/khoá ngoại, câu lệnh có tham số.
/// Mỗi test có một CSDL riêng, tạo mới và xoá đi khi test xong.
/// </summary>
[Trait("Category", "Integration")]
[Collection(SqlServerCollection.Name)]
public sealed class SqlServerIntegrationTests : IDisposable
{
    private readonly LocalDbDatabase? _db;

    public SqlServerIntegrationTests()
    {
        // Máy không có LocalDB thì test đã được đánh dấu bỏ qua, không tạo CSDL.
        if (LocalDbDatabase.IsAvailable)
        {
            _db = new LocalDbDatabase();
        }
    }

    private LocalDbDatabase Db => _db!;

    public void Dispose()
    {
        _db?.Dispose();
    }

    [LocalDbFact]
    public void FirstStart_CreatesTwelveTables_AndLoadsSampleDataOnce()
    {
        int tables = Db.Count("sys.tables");
        Assert.Equal(12, tables);
        Assert.Equal(5, Db.Count("dbo.Accounts"));
        Assert.Equal(9, Db.Count("dbo.Categories"));
        Assert.Equal(38, Db.Count("dbo.Transactions"));
        Assert.Equal(3, Db.Count("dbo.Users"));
        Assert.Equal(6, Db.Count("dbo.Bills"));
        Assert.Equal(4, Db.Count("dbo.SavingsGoals"));
        Assert.Equal(7, Db.Count("dbo.CategoryRules"));

        // Khởi động lần hai (giống mở lại chương trình): không tạo trùng bảng, không nạp trùng dữ liệu mẫu.
        SqlServerDataStore.Open(Db.ConnectionString, Db.ScriptsDirectory, seedSampleData: true);

        Assert.Equal(12, Db.Count("sys.tables"));
        Assert.Equal(38, Db.Count("dbo.Transactions"));
        Assert.Equal(7, Db.Count("dbo.CategoryRules"));
        Assert.Equal(6, Db.Count("dbo.Bills"));
        Assert.Equal(4, Db.Count("dbo.SavingsGoals"));
    }

    [LocalDbFact]
    public void Expense_ThroughService_IsSavedWithNewBalance()
    {
        (Account wallet, Category food) = AddWalletAndCategory(balance: 1_000_000m);
        TransactionService service = NewTransactionService(Db.Store);

        Transaction expense = service.AddExpense(ServiceTestContext.Today, 150_000m, wallet.Id, food.Id, "Đi chợ");

        // Đọc lại bằng một bộ kho mới: dữ liệu phải nằm trong CSDL, không chỉ trong bộ nhớ.
        SqlServerDataStore fresh = Db.Reconnect();
        Assert.Equal(850_000m, fresh.Accounts.FindById(wallet.Id)!.Balance);
        Transaction saved = Assert.IsAssignableFrom<Transaction>(fresh.Transactions.FindById(expense.Id));
        Assert.Equal(150_000m, saved.Amount);
        Assert.Equal("Đi chợ", saved.Note);
    }

    [LocalDbFact]
    public void ErrorInsideUnitOfWork_RollsBackEveryWrite()
    {
        Guid accountId = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(() => Db.Store.UnitOfWork.Execute(() =>
        {
            Db.Store.Accounts.Add(new CashAccount(accountId, "Ví tạm", 500_000m));
            throw new InvalidOperationException("Giả lập lỗi giữa chừng");
        }));

        // Câu INSERT đã chạy nhưng giao dịch CSDL bị huỷ: không còn dấu vết nào.
        Assert.Null(Db.Reconnect().Accounts.FindById(accountId));
        Assert.Equal(5, Db.Count("dbo.Accounts"));
    }

    [LocalDbFact]
    public void CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed()
    {
        (Account wallet, _) = AddWalletAndCategory(balance: 100_000m);

        // Ghi thẳng bằng SQL, đi vòng qua lớp Account: CSDL vẫn chặn (lớp bảo vệ thứ hai).
        RepositoryException error = Assert.Throws<RepositoryException>(() => Db.Execute(
            "UPDATE dbo.Accounts SET Balance = -1 WHERE Id = @Id;",
            p => p.AddGuid("@Id", wallet.Id)));

        Assert.Contains("547", error.Message);
        Assert.Equal(100_000m, Db.Reconnect().Accounts.FindById(wallet.Id)!.Balance);
    }

    [LocalDbFact]
    public void ForeignKey_BlocksDeletingAccountThatStillHasTransactions()
    {
        (Account wallet, Category food) = AddWalletAndCategory(balance: 300_000m);
        NewTransactionService(Db.Store).AddExpense(ServiceTestContext.Today, 50_000m, wallet.Id, food.Id);

        RepositoryException error = Assert.Throws<RepositoryException>(() => Db.Store.Accounts.Remove(wallet.Id));

        Assert.Contains("547", error.Message);
        Assert.NotNull(Db.Reconnect().Accounts.FindById(wallet.Id));
    }

    [LocalDbFact]
    public void SqlInjectionText_IsStoredAsPlainText()
    {
        (Account wallet, Category food) = AddWalletAndCategory(balance: 200_000m);
        const string attack = "x'); DROP TABLE dbo.Transactions; --";

        Transaction expense = NewTransactionService(Db.Store)
            .AddExpense(ServiceTestContext.Today, 10_000m, wallet.Id, food.Id, attack);

        // Chuỗi đi qua tham số @Note nên chỉ là chữ: bảng vẫn còn, ghi chú giữ nguyên từng ký tự.
        Assert.Equal(39, Db.Count("dbo.Transactions"));
        Assert.Equal(attack, Db.Reconnect().Transactions.FindById(expense.Id)!.Note);
    }

    [LocalDbFact]
    public void AuditingDecorator_WritesRowsIntoAuditLogsTable()
    {
        var session = new UserSession();
        session.SignIn(ServiceTestContext.Owner);
        var clock = new FakeClock(ServiceTestContext.Today);
        IRepository<Account> audited = new AuditingRepository<Account>(
            Db.Store.Accounts, Db.Store.AuditLog, session, clock, "Tài khoản", AuditDescriptions.Account);
        var account = new CashAccount(Guid.NewGuid(), "Ví nhật ký", 70_000m);

        audited.Add(account);

        AuditEntry entry = Assert.Single(Db.Reconnect().AuditLog.GetRecent(10));
        Assert.Equal(AuditAction.Add, entry.Action);
        Assert.Equal(account.Id, entry.EntityId);
        Assert.Equal("owner", entry.Username);
    }

    [LocalDbFact]
    public void BalanceAdjustment_And_Goal_And_MemberRole_PassDatabaseConstraints()
    {
        (Account wallet, _) = AddWalletAndCategory(balance: 400_000m);
        TransactionService service = NewTransactionService(Db.Store);
        Transaction adjust = service.AdjustBalance(wallet.Id, 350_000m, ServiceTestContext.Today);

        var goal = new PersonalFinance.Domain.Goals.SavingsGoal(
            Guid.NewGuid(), "Mục tiêu kiểm thử", 1_000_000m, null, 250_000m, ServiceTestContext.Today);
        Db.Store.Goals.Add(goal);
        var member = new User(Guid.NewGuid(), "thanhvien_test", "PBKDF2-SHA256$1$AA==$AA==", UserRole.Member, "Thành viên");
        Db.Store.Users.Add(member);

        SqlServerDataStore fresh = Db.Reconnect();
        Assert.Equal(TransactionKind.AdjustDown, fresh.Transactions.FindById(adjust.Id)!.Kind);
        Assert.Equal(350_000m, fresh.Accounts.FindById(wallet.Id)!.Balance);
        Assert.Equal(250_000m, fresh.Goals.FindById(goal.Id)!.SavedAmount);
        Assert.Equal(UserRole.Member, fresh.Users.FindByUsername("thanhvien_test")!.Role);
        Assert.Equal("Thành viên", fresh.Users.FindByUsername("thanhvien_test")!.DisplayName);
    }

    private (Account Wallet, Category Category) AddWalletAndCategory(decimal balance)
    {
        var wallet = new CashAccount(Guid.NewGuid(), "Ví kiểm thử " + Guid.NewGuid().ToString("N")[..6], balance);
        var category = new Category(Guid.NewGuid(), "Chi kiểm thử " + Guid.NewGuid().ToString("N")[..6], CategoryKind.Expense);
        Db.Store.Accounts.Add(wallet);
        Db.Store.Categories.Add(category);
        return (wallet, category);
    }

    private static TransactionService NewTransactionService(SqlServerDataStore store)
    {
        var session = new UserSession();
        session.SignIn(ServiceTestContext.Owner);
        var monitor = new BudgetMonitor(store.Budgets, store.Transactions);
        return new TransactionService(
            store.Accounts, store.Categories, store.Transactions, store.Bills, monitor,
            new FakeClock(ServiceTestContext.Today), store.UnitOfWork, session);
    }
}
