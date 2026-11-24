using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Infrastructure.Configuration;
using PersonalFinance.Infrastructure.Persistence.SqlServer;
using PersonalFinance.Infrastructure.Security;
using PersonalFinance.Infrastructure.Time;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Security;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Forms;

namespace PersonalFinance.WinForms;

/// <summary>
/// Composition root: nơi duy nhất khởi tạo và ghép các tầng lại với nhau.
/// Chỉ file này được phép biết tới tầng Infrastructure; các Form thì không.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowUnexpectedError(e.ExceptionObject as Exception);

        ApplicationConfiguration.Initialize();

        AppComponents app;
        try
        {
            app = Compose();
        }
        catch (AppException ex)
        {
            MessageBox.Show(
                $"Không khởi động được chương trình.\n\n{ex.Message}",
                "Lỗi khởi động",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // Vòng lặp: đăng nhập → màn hình chính → nếu người dùng chọn Đăng xuất thì quay lại đăng nhập.
        while (true)
        {
            using (var login = new frm000_dang_nhap(app.Auth))
            {
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
            }

            using var main = new frm001_man_hinh_chinh(
                app.Accounts,
                app.Categories,
                app.Transactions,
                app.Budgets,
                app.Portfolio,
                app.Reports,
                app.Bills,
                app.BudgetMonitor,
                app.Session,
                app.DatabaseDescription);

            Application.Run(main);

            if (!main.LogoutRequested)
            {
                return;
            }

            app.Auth.Logout();
        }
    }

    /// <summary>Tạo mọi thành phần và nối chúng với nhau. Chạy một lần khi khởi động.</summary>
    private static AppComponents Compose()
    {
        // 1. Cấu hình và kho dữ liệu (tầng Infrastructure).
        AppConfig config = AppConfigLoader.Load(AppContext.BaseDirectory);
        string scriptsDirectory = Path.Combine(AppContext.BaseDirectory, "Database");
        SqlServerDataStore store = SqlServerDataStore.Open(config.ConnectionString, scriptsDirectory, config.SeedSampleData);
        DisplayText.CurrencyCode = config.CurrencyCode;
        var clock = new SystemClock();
        var session = new UserSession();

        // 2. Các service (tầng Services) chỉ nhận interface IRepository/IUnitOfWork, không biết kho là SQL Server.
        //    Mọi service dùng chung một phiên đăng nhập để kiểm tra quyền.
        var auth = new AuthService(store.Users, new Pbkdf2PasswordHasher(), session);
        var budgetMonitor = new BudgetMonitor(store.Budgets, store.Transactions);
        var accountService = new AccountService(store.Accounts, store.Transactions, store.Trades, store.Bills, session);
        var categoryService = new CategoryService(
            store.Categories, store.Transactions, store.Budgets, store.Bills, session);
        var transactionService = new TransactionService(
            store.Accounts, store.Categories, store.Transactions, store.Bills, budgetMonitor, clock, store.UnitOfWork,
            session);
        var budgetService = new BudgetService(
            store.Budgets, store.Categories, store.Transactions, config.BudgetWarningThreshold, session);

        // Mẫu Strategy: cách tính giá vốn mặc định lấy từ cấu hình, đứng đầu danh sách.
        ICostBasisStrategy[] strategies = config.UsesFifoByDefault
            ? [new FifoCostStrategy(), new AverageCostStrategy()]
            : [new AverageCostStrategy(), new FifoCostStrategy()];
        var portfolioService = new PortfolioService(
            store.Holdings, store.Trades, store.Accounts, strategies, clock, store.UnitOfWork, session);
        var reportService = new ReportService(store.Accounts, store.Transactions, store.Holdings, store.Trades);
        var billService = new BillService(
            store.Bills, store.Accounts, store.Categories, store.Transactions, budgetMonitor, clock, store.UnitOfWork,
            session);

        categoryService.CreateDefaultsIfEmpty();

        // 3. Giao diện (tầng Presentation) chỉ nhận các service, được tạo trong Main.
        return new AppComponents(
            auth,
            session,
            accountService,
            categoryService,
            transactionService,
            budgetService,
            portfolioService,
            reportService,
            billService,
            budgetMonitor,
            DescribeDatabase(config.ConnectionString));
    }

    /// <summary>Mô tả ngắn CSDL đang dùng để hiện trên thanh trạng thái, ví dụ "(localdb)\MSSQLLocalDB / PersonalFinance".</summary>
    private static string DescribeDatabase(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        return $"{builder.DataSource} / {builder.InitialCatalog}";
    }

    private static void ShowUnexpectedError(Exception? exception)
    {
        MessageBox.Show(
            $"Đã xảy ra lỗi ngoài dự kiến.\n\n{exception?.Message ?? "Không rõ nguyên nhân."}",
            "Lỗi",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    /// <summary>Các thành phần đã lắp ráp xong, dùng lại qua nhiều lần đăng nhập.</summary>
    private sealed record AppComponents(
        AuthService Auth,
        UserSession Session,
        AccountService Accounts,
        CategoryService Categories,
        TransactionService Transactions,
        BudgetService Budgets,
        PortfolioService Portfolio,
        ReportService Reports,
        BillService Bills,
        BudgetMonitor BudgetMonitor,
        string DatabaseDescription);
}
