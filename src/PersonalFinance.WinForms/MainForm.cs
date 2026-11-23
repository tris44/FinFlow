using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.WinForms.Common;
using PersonalFinance.WinForms.Views;

namespace PersonalFinance.WinForms;

/// <summary>
/// Cửa sổ chính: chứa các tab chức năng. Đồng thời là một "người quan sát" của mẫu Observer:
/// đăng ký với <see cref="BudgetMonitor"/> để hiện cảnh báo khi ngân sách chạm ngưỡng.
/// Không chứa quy tắc nghiệp vụ.
/// </summary>
public partial class MainForm : Form, IBudgetObserver
{
    private readonly BudgetMonitor _budgetMonitor;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly ToolStripStatusLabel _alertStatusLabel = new() { ForeColor = Color.Firebrick };

    public MainForm(
        AccountService accountService,
        CategoryService categoryService,
        TransactionService transactionService,
        BudgetService budgetService,
        PortfolioService portfolioService,
        ReportService reportService,
        BudgetMonitor budgetMonitor,
        string databaseDescription)
    {
        ArgumentNullException.ThrowIfNull(budgetMonitor);
        _budgetMonitor = budgetMonitor;

        InitializeComponent();
        dataDirectoryStatusLabel.Text = $"CSDL: {databaseDescription}";
        statusStrip.Items.Add(_alertStatusLabel);

        AddTab("Tài khoản", new AccountsView(accountService));
        AddTab("Giao dịch", new TransactionsView(transactionService, accountService, categoryService));
        AddTab("Ngân sách", new BudgetsView(budgetService, categoryService));
        AddTab("Đầu tư", new PortfolioView(portfolioService, accountService));
        AddTab("Lịch sử đầu tư", new TradesView(portfolioService));
        AddTab("Báo cáo", new ReportView(reportService));
        AddTab("Danh mục", new CategoriesView(categoryService));

        Controls.Add(_tabs);
        _tabs.BringToFront();
        _tabs.SelectedIndexChanged += (_, _) => ReloadCurrentTab();

        _budgetMonitor.Subscribe(this);
    }

    /// <summary>Được <see cref="BudgetMonitor"/> gọi khi một khoản chi làm ngân sách chạm ngưỡng.</summary>
    public void OnBudgetAlert(BudgetAlert alert)
    {
        Budget budget = alert.Budget;
        string situation = alert.Status == BudgetStatus.Exceeded ? "đã VƯỢT hạn mức" : "sắp hết";
        string message =
            $"Ngân sách '{budget.Category.Name}' tháng {budget.Month}/{budget.Year} {situation}: "
            + $"đã chi {DisplayText.Money(alert.Spent)} trên {DisplayText.Money(budget.Limit)}.";

        _alertStatusLabel.Text = message;
        MessageBox.Show(this, message, "Cảnh báo ngân sách", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _budgetMonitor.Unsubscribe(this);
        base.OnFormClosed(e);
    }

    private void AddTab(string title, Control view)
    {
        var page = new TabPage(title);
        view.Dock = DockStyle.Fill;
        page.Controls.Add(view);
        _tabs.TabPages.Add(page);
    }

    private void ReloadCurrentTab()
    {
        TabPage? page = _tabs.SelectedTab;
        if (page is not null && page.Controls.Count > 0 && page.Controls[0] is IRefreshableView view)
        {
            view.Reload();
        }
    }
}
