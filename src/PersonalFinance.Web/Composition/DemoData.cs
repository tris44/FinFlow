using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Infrastructure.Time;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Web.Composition;

/// <summary>
/// Dữ liệu mẫu cho chế độ chạy thử trong bộ nhớ ("UseInMemoryDemo": true).
/// Cùng nội dung với Database/02_seed.sql và 04_sample_bills.sql, và được tạo bằng chính các Service
/// nên số dư luôn khớp với giao dịch.
/// </summary>
public static class DemoData
{
    public static InMemoryDataStore Create(IPasswordHasher hasher)
    {
        var store = new InMemoryDataStore();
        store.Users.Add(new User(
            Guid.Parse("8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C01"), "owner", hasher.Hash("Owner@123"), UserRole.Owner, "Minh Trí"));
        store.Users.Add(new User(
            Guid.Parse("8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C03"), "thanhvien", hasher.Hash("ThanhVien@123"), UserRole.Member, "Thu Hà"));
        store.Users.Add(new User(
            Guid.Parse("8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C02"), "khach", hasher.Hash("Khach@123"), UserRole.Viewer, "Bố mẹ"));

        // Nạp dữ liệu bằng quyền chủ sở hữu, qua các Service thật (không ghi nhật ký).
        var session = new UserSession();
        session.SignIn(store.Users.FindByUsername("owner")!);
        var clock = new SystemClock();
        var monitor = new BudgetMonitor(store.Budgets, store.Transactions);
        var accounts = new AccountService(store.Accounts, store.Transactions, store.Trades, store.Bills, session);
        var categories = new CategoryService(store.Categories, store.Transactions, store.Budgets, store.Bills, session);
        var tx = new TransactionService(
            store.Accounts, store.Categories, store.Transactions, store.Bills, monitor, clock, store.UnitOfWork, session);
        var budgets = new BudgetService(store.Budgets, store.Categories, store.Transactions, 0.8m, session);
        var fifo = new FifoCostStrategy();
        var average = new AverageCostStrategy();
        var portfolio = new PortfolioService(
            store.Holdings, store.Trades, store.Accounts, [average, fifo], clock, store.UnitOfWork, session);

        categories.CreateDefaultsIfEmpty();
        Guid Cat(string name) => categories.GetAll().Single(c => c.Name == name).Id;
        static DateOnly D(int month, int day) => new(2026, month, day);

        Account wallet = accounts.Create(AccountKind.Cash, "Ví tiền mặt", 1_500_000m);
        Account salary = accounts.Create(AccountKind.Bank, "Tài khoản lương", 12_000_000m, bankName: "Vietcombank");
        Account visa = accounts.Create(AccountKind.Credit, "Thẻ Visa", 0m, creditLimit: 20_000_000m);
        Account momo = accounts.Create(AccountKind.EWallet, "Ví MoMo", 300_000m);
        Account broker = accounts.Create(AccountKind.Bank, "Tài khoản chứng khoán", 50_000_000m, bankName: "Techcombank");

        Holding fpt = portfolio.AddAsset(AssetKind.Stock, "FPT", "Công ty Cổ phần FPT", 95_000m);
        Holding sjc = portfolio.AddAsset(AssetKind.Gold, "SJC", "Vàng miếng SJC", 8_200_000m);
        Holding vesaf = portfolio.AddAsset(AssetKind.Fund, "VESAF", "Quỹ đầu tư cổ phiếu VinaCapital VESAF", 25_000m);

        // Các bước được chạy theo đúng thứ tự thời gian để số dư luôn hợp lệ.
        var plan = new List<(DateOnly Date, Action Do)>();
        foreach (int m in new[] { 9, 10, 11 })
        {
            int month = m;
            plan.Add((D(month, 5), () => tx.AddIncome(D(month, 5), 18_000_000m, salary.Id, Cat("Lương"), $"Lương tháng {month}")));
            plan.Add((D(month, 6), () => tx.AddExpense(D(month, 6), 4_500_000m, salary.Id, Cat("Nhà ở"), "Tiền thuê nhà")));
            plan.Add((D(month, 6), () => tx.AddTransfer(D(month, 6), 3_000_000m, salary.Id, wallet.Id, "Rút tiền mặt")));
            plan.Add((D(month, 7), () => tx.AddTransfer(D(month, 7), 1_000_000m, salary.Id, momo.Id, "Nạp MoMo")));
            plan.Add((D(month, 8), () => tx.AddExpense(D(month, 8), 650_000m, wallet.Id, Cat("Ăn uống"), "Đi chợ tuần 1")));
            plan.Add((D(month, 9), () => tx.AddExpense(D(month, 9), 300_000m, momo.Id, Cat("Đi lại"), "Xăng xe")));
            plan.Add((D(month, 12), () => tx.AddExpense(D(month, 12), 720_000m, wallet.Id, Cat("Ăn uống"), "Đi chợ tuần 2")));
            decimal week3 = month == 11 ? 300_000m : 540_000m;
            plan.Add((D(month, 15), () => tx.AddExpense(D(month, 15), week3, wallet.Id, Cat("Ăn uống"), "Đi chợ tuần 3")));
            plan.Add((D(month, 18), () => tx.AddExpense(D(month, 18), 250_000m, momo.Id, Cat("Giải trí"), "Xem phim")));
        }

        plan.Add((D(9, 20), () => tx.AddIncome(D(9, 20), 1_200_000m, salary.Id, Cat("Thu nhập khác"), "Bán đồ cũ")));
        plan.Add((D(9, 25), () => tx.AddExpense(D(9, 25), 900_000m, visa.Id, Cat("Mua sắm"), "Mua giày")));
        plan.Add((D(10, 10), () => tx.AddTransfer(D(10, 10), 900_000m, salary.Id, visa.Id, "Trả nợ thẻ tháng 9")));
        plan.Add((D(10, 20), () => tx.AddIncome(D(10, 20), 2_000_000m, salary.Id, Cat("Thưởng"), "Thưởng dự án")));
        plan.Add((D(10, 22), () => tx.AddExpense(D(10, 22), 1_200_000m, visa.Id, Cat("Mua sắm"), "Quần áo")));
        plan.Add((D(10, 25), () => tx.AddExpense(D(10, 25), 350_000m, momo.Id, Cat("Giải trí"), "Cà phê cuối tuần")));
        plan.Add((D(11, 3), () => tx.AddExpense(D(11, 3), 480_000m, wallet.Id, Cat("Ăn uống"), "Sinh nhật bạn")));
        plan.Add((D(11, 10), () => tx.AddTransfer(D(11, 10), 1_200_000m, salary.Id, visa.Id, "Trả nợ thẻ tháng 10")));
        plan.Add((D(11, 10), () => tx.AddExpense(D(11, 10), 2_300_000m, visa.Id, Cat("Mua sắm"), "Giày và balo")));
        plan.Add((D(11, 13), () => tx.AddExpense(D(11, 13), 620_000m, wallet.Id, Cat("Ăn uống"), "Ăn ngoài")));
        plan.Add((D(11, 14), () => tx.AddExpense(D(11, 14), 250_000m, momo.Id, Cat("Giải trí"), "Cà phê sách")));
        plan.Add((D(9, 15), () => portfolio.Buy(fpt.Id, broker.Id, D(9, 15), 100m, 95_000m)));
        plan.Add((D(9, 20), () => portfolio.Buy(sjc.Id, broker.Id, D(9, 20), 2m, 8_200_000m)));
        plan.Add((D(10, 12), () => portfolio.Buy(fpt.Id, broker.Id, D(10, 12), 100m, 110_000m)));
        plan.Add((D(10, 15), () => portfolio.Buy(vesaf.Id, broker.Id, D(10, 15), 500.5m, 25_000m)));
        plan.Add((D(11, 11), () =>
        {
            portfolio.UseStrategy(fifo);
            portfolio.Sell(fpt.Id, broker.Id, D(11, 11), 50m, 118_000m);
        }));
        plan.Add((D(11, 18), () =>
        {
            portfolio.UseStrategy(average);
            portfolio.Sell(sjc.Id, broker.Id, D(11, 18), 0.5m, 8_600_000m);
        }));

        foreach ((DateOnly _, Action step) in plan.OrderBy(p => p.Date))
        {
            step();
        }

        portfolio.UpdatePrice(fpt.Id, 120_000m);
        portfolio.UpdatePrice(sjc.Id, 8_500_000m);
        portfolio.UpdatePrice(vesaf.Id, 24_000m);

        foreach (int month in new[] { 10, 11 })
        {
            budgets.Create(Cat("Ăn uống"), 2026, month, 3_000_000m);
            budgets.Create(Cat("Đi lại"), 2026, month, 1_000_000m);
            budgets.Create(Cat("Mua sắm"), 2026, month, 2_000_000m);
            budgets.Create(Cat("Giải trí"), 2026, month, 800_000m);
        }

        AddSampleBills(store, wallet, salary, visa, momo);
        AddSampleGoals(store);

        // Quy tắc tự phân loại mẫu, giống Database/08_sample_rules.sql. "grab food" dài hơn "grab" nên thắng khi cùng khớp.
        var rules = new CategoryRuleService(store.Rules, store.Categories, session);
        foreach ((string keyword, string category) in SampleRules)
        {
            rules.Create(keyword, Cat(category));
        }

        return store;
    }

    /// <summary>Quy tắc mẫu: từ khóa → hạng mục (khớp với file mẫu wwwroot/files/mau-sao-ke.csv).</summary>
    public static readonly (string Keyword, string Category)[] SampleRules =
    [
        ("grab", "Đi lại"),
        ("grab food", "Ăn uống"),
        ("highlands", "Ăn uống"),
        ("shopee", "Mua sắm"),
        ("cinema", "Giải trí"),
        ("lương", "Lương"),
        ("hoàn tiền", "Thu nhập khác"),
    ];

    /// <summary>4 mục tiêu mẫu đủ 3 trạng thái, giống Database/05_sample_goals.sql.</summary>
    private static void AddSampleGoals(InMemoryDataStore store)
    {
        store.Goals.Add(new SavingsGoal(Guid.Parse("4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E01"), "Quỹ khẩn cấp 6 tháng", 60_000_000m, new DateOnly(2027, 6, 30), 34_500_000m, new DateOnly(2026, 3, 1)));
        store.Goals.Add(new SavingsGoal(Guid.Parse("4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E02"), "Du lịch Đà Lạt dịp Tết", 8_000_000m, new DateOnly(2027, 2, 10), 5_200_000m, new DateOnly(2026, 9, 1)));
        store.Goals.Add(new SavingsGoal(Guid.Parse("4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E03"), "Mua laptop mới", 25_000_000m, new DateOnly(2026, 12, 31), 25_000_000m, new DateOnly(2026, 5, 15)));
        store.Goals.Add(new SavingsGoal(Guid.Parse("4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E04"), "Khoá học IELTS", 12_000_000m, new DateOnly(2026, 10, 31), 4_000_000m, new DateOnly(2026, 6, 1)));
    }

    /// <summary>6 hóa đơn mẫu đủ 4 trạng thái, giống Database/04_sample_bills.sql.</summary>
    private static void AddSampleBills(InMemoryDataStore store, Account wallet, Account salary, Account visa, Account momo)
    {
        Category Find(string name) => store.Categories.GetAll().Single(c => c.Name == name);
        Category housing = Find("Nhà ở");
        Category fun = Find("Giải trí");
        Category other = Find("Chi phí khác");
        Transaction rent = store.Transactions.GetAll()
            .Single(t => t.Date == new DateOnly(2026, 11, 6) && t.Note == "Tiền thuê nhà");

        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Tiền thuê nhà", 4_500_000m, housing, salary, new DateOnly(2026, 11, 6),
            BillFrequency.Monthly, BillStatus.Paid, new DateOnly(2026, 11, 6), rent.Id));
        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Tiền thuê nhà", 4_500_000m, housing, salary, new DateOnly(2026, 12, 6), BillFrequency.Monthly));
        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Tiền điện", 850_000m, housing, salary, new DateOnly(2026, 11, 15), BillFrequency.Monthly));
        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Internet FPT", 250_000m, housing, momo, new DateOnly(2026, 11, 28), BillFrequency.Monthly));
        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Gói xem phim trực tuyến", 79_000m, fun, visa, new DateOnly(2026, 11, 10),
            BillFrequency.Monthly, BillStatus.Cancelled, null, null));
        store.Bills.Add(new Bill(
            Guid.NewGuid(), "Bảo hiểm xe máy", 66_000m, other, visa, new DateOnly(2027, 1, 10), BillFrequency.Yearly));
        _ = wallet;
    }
}
