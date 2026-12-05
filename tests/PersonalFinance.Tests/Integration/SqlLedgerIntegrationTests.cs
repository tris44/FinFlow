using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Infrastructure.Persistence.SqlServer;
using PersonalFinance.Infrastructure.Security;
using PersonalFinance.Services;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Tests.Integration;

/// <summary>
/// Đăng ký trên SQL Server thật: mỗi sổ một CSDL riêng, danh bạ đăng nhập ở CSDL gốc;
/// và quy tắc phân loại tự xoá theo khi xoá hạng mục (khoá ngoại ON DELETE CASCADE).
/// </summary>
[Trait("Category", "Integration")]
[Collection(SqlServerCollection.Name)]
public sealed class SqlLedgerIntegrationTests : IDisposable
{
    private readonly LocalDbDatabase? _db;

    public SqlLedgerIntegrationTests()
    {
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
    public void Register_CreatesSeparateDatabase_AndLoginFindsIt()
    {
        // Mật khẩu băm thật: bảng Users có ràng buộc CK_Users_PasswordHash chỉ nhận chuỗi bắt đầu bằng "PBKDF2-SHA256$".
        var hasher = new Pbkdf2PasswordHasher();
        SqlServerLedgerCatalog catalog = SqlServerLedgerCatalog.Prepare(Db.ConnectionString, Db.ScriptsDirectory, seedSampleData: true);

        // Ba người dùng của sổ gốc đã được ghi vào danh bạ.
        Assert.Equal(3, Db.Count("dbo.LedgerLogins"));
        Assert.Equal(LedgerIds.Default, catalog.Directory.FindLedger("OWNER"));

        var registration = new RegistrationService(catalog.Directory, catalog.Provisioner, hasher);
        Registration reg = registration.Register("Lan Anh", "lananh", "matkhau123", "matkhau123", acceptedTerms: true);
        try
        {
            IDataStore mine = catalog.Open(reg.LedgerId)!;
            Assert.Single(mine.Users.GetAll());
            Assert.Equal(CategoryService.Defaults.Count, mine.Categories.GetAll().Count);
            Assert.Empty(mine.Transactions.GetAll()); // sổ mới không có dữ liệu mẫu
            Assert.Equal(38, catalog.Open(LedgerIds.Default)!.Transactions.GetAll().Count); // sổ gốc không đổi

            var login = new LedgerLoginService(catalog.Directory, id => catalog.Open(id)?.Users, hasher, new UserSession());
            Assert.Equal(reg.LedgerId, login.Login("lananh", "matkhau123").LedgerId);
            Assert.Throws<DomainException>(() => registration.Register("X", "LanAnh", "matkhau123", "matkhau123", true));
        }
        finally
        {
            catalog.Delete(reg.LedgerId);
        }
    }

    [LocalDbFact]
    public void DeletingCategory_DeletesItsRules()
    {
        IDataStore store = Db.Reconnect();
        var session = new UserSession();
        session.SignIn(store.Users.FindByUsername("owner")!);
        var categories = new CategoryService(store.Categories, store.Transactions, store.Budgets, store.Bills, session);
        var rules = new CategoryRuleService(store.Rules, store.Categories, session);

        Category gifts = categories.Create("Quà tặng", CategoryKind.Expense);
        CategoryRule rule = rules.Create("qua tang", gifts.Id);
        Assert.Equal(gifts.Id, Db.Reconnect().Rules.FindById(rule.Id)!.Category.Id);

        categories.Delete(gifts.Id);

        Assert.Null(Db.Reconnect().Rules.FindById(rule.Id));
    }
}
