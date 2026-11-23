using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Investments.CostBasis;
using PersonalFinance.Infrastructure.Configuration;
using PersonalFinance.Infrastructure.Persistence.SqlServer;
using PersonalFinance.Infrastructure.Time;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.WinForms.Common;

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

        MainForm mainForm;
        try
        {
            mainForm = BuildMainForm();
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

        Application.Run(mainForm);
    }

    private static MainForm BuildMainForm()
    {
        // 1. Cấu hình và kho dữ liệu (tầng Infrastructure).
        AppConfig config = AppConfigLoader.Load(AppContext.BaseDirectory);
        string scriptsDirectory = Path.Combine(AppContext.BaseDirectory, "Database");
        SqlServerDataStore store = SqlServerDataStore.Open(config.ConnectionString, scriptsDirectory, config.SeedSampleData);
        DisplayText.CurrencyCode = config.CurrencyCode;
        var clock = new SystemClock();

        // 2. Các service (tầng Services) chỉ nhận interface IRepository/IUnitOfWork, không biết kho là SQL Server.
        var budgetMonitor = new BudgetMonitor(store.Budgets, store.Transactions);
        var accountService = new AccountService(store.Accounts, store.Transactions, store.Trades);
        var categoryService = new CategoryService(store.Categories, store.Transactions, store.Budgets);
        var transactionService = new TransactionService(
            store.Accounts, store.Categories, store.Transactions, budgetMonitor, clock, store.UnitOfWork);
        var budgetService = new BudgetService(
            store.Budgets, store.Categories, store.Transactions, config.BudgetWarningThreshold);

        // Mẫu Strategy: cách tính giá vốn mặc định lấy từ cấu hình, đứng đầu danh sách.
        ICostBasisStrategy[] strategies = config.UsesFifoByDefault
            ? [new FifoCostStrategy(), new AverageCostStrategy()]
            : [new AverageCostStrategy(), new FifoCostStrategy()];
        var portfolioService = new PortfolioService(
            store.Holdings, store.Trades, store.Accounts, strategies, clock, store.UnitOfWork);
        var reportService = new ReportService(store.Accounts, store.Transactions, store.Holdings, store.Trades);

        categoryService.CreateDefaultsIfEmpty();

        // 3. Giao diện (tầng Presentation) chỉ nhận các service.
        return new MainForm(
            accountService,
            categoryService,
            transactionService,
            budgetService,
            portfolioService,
            reportService,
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
}
