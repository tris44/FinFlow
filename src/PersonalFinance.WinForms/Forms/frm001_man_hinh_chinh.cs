using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Auditing;
using PersonalFinance.Services.Security;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>
/// Màn hình chính: menu chức năng (theo sơ đồ phân rã chức năng) và vùng chứa các form con.
/// Đồng thời là một "người quan sát" của mẫu Observer: đăng ký với <see cref="BudgetMonitor"/>
/// để hiện cảnh báo khi ngân sách chạm ngưỡng. Không chứa quy tắc nghiệp vụ.
/// </summary>
internal sealed class frm001_man_hinh_chinh : Form, IBudgetObserver
{
    private readonly AccountService _accountService;
    private readonly CategoryService _categoryService;
    private readonly TransactionService _transactionService;
    private readonly BudgetService _budgetService;
    private readonly PortfolioService _portfolioService;
    private readonly ReportService _reportService;
    private readonly BillService _billService;
    private readonly AuditService _auditService;
    private readonly BudgetMonitor _budgetMonitor;
    private readonly bool _canModify;
    private readonly bool _canViewAuditLog;

    // Mỗi chức năng chỉ mở một cửa sổ; chọn lại menu thì đưa cửa sổ đang mở lên trước.
    private readonly Dictionary<string, Form> _openForms = [];
    private readonly ToolStripStatusLabel _alertStatusLabel = new() { ForeColor = Color.Firebrick };

    public frm001_man_hinh_chinh(
        AccountService accountService,
        CategoryService categoryService,
        TransactionService transactionService,
        BudgetService budgetService,
        PortfolioService portfolioService,
        ReportService reportService,
        BillService billService,
        AuditService auditService,
        BudgetMonitor budgetMonitor,
        UserSession session,
        string databaseDescription)
    {
        ArgumentNullException.ThrowIfNull(session);
        User user = session.CurrentUser
            ?? throw new InvalidOperationException("Phải đăng nhập trước khi mở màn hình chính.");

        _accountService = accountService;
        _categoryService = categoryService;
        _transactionService = transactionService;
        _budgetService = budgetService;
        _portfolioService = portfolioService;
        _reportService = reportService;
        _billService = billService;
        _auditService = auditService;
        _budgetMonitor = budgetMonitor;
        _canModify = session.Can(Permission.ModifyData);
        _canViewAuditLog = session.Can(Permission.ViewAuditLog);

        Text = "Quản lý tài chính cá nhân và danh mục đầu tư";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(900, 600);

        MainMenuStrip = BuildMenu();
        Controls.Add(MainMenuStrip);
        Controls.Add(BuildStatusBar(user, databaseDescription));

        _budgetMonitor.Subscribe(this);
    }

    /// <summary>true nếu người dùng chọn Đăng xuất (Program sẽ quay lại màn hình đăng nhập).</summary>
    public bool LogoutRequested { get; private set; }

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
        // Huỷ đăng ký Observer: tránh BudgetMonitor còn giữ tham chiếu tới cửa sổ đã đóng.
        _budgetMonitor.Unsubscribe(this);
        base.OnFormClosed(e);
    }

    private MenuStrip BuildMenu()
    {
        var menu = new MenuStrip();

        var catalogs = new ToolStripMenuItem("Danh mục");
        AddItem(catalogs, "Tài khoản", () => new frm002_dm_tai_khoan(_accountService, _canModify));
        AddItem(catalogs, "Danh mục thu/chi", () => new frm003_dm_danh_muc(_categoryService, _canModify));

        var operations = new ToolStripMenuItem("Nghiệp vụ");
        AddItem(operations, "Ghi thu chi, chuyển khoản", () => new frm004_nv_giao_dich(
            _transactionService, _accountService, _categoryService, _canModify));
        AddItem(operations, "Ngân sách tháng", () => new frm005_nv_ngan_sach(_budgetService, _categoryService, _canModify));
        AddItem(operations, "Danh mục đầu tư", () => new frm006_nv_dau_tu(_portfolioService, _accountService, _canModify));
        AddItem(operations, "Lịch sử lệnh mua bán", () => new frm007_nv_lich_su_lenh(_portfolioService, _canModify));
        AddItem(operations, "Hóa đơn định kỳ", () => new frm009_nv_hoa_don(
            _billService, _accountService, _categoryService, _canModify));

        var reports = new ToolStripMenuItem("Báo cáo");
        AddItem(reports, "Thu chi và tài sản ròng", () => new frm008_bc_bao_cao(_reportService, _canModify));

        var system = new ToolStripMenuItem("Hệ thống");

        // Lớp 1 của phân quyền: khách không thấy mục này bật. Lớp 2 nằm trong AuditService.GetRecent.
        ToolStripMenuItem auditItem = AddItem(system, "Nhật ký thao tác", () => new frm010_ht_nhat_ky(_auditService));
        auditItem.Enabled = _canViewAuditLog;
        system.DropDownItems.Add(new ToolStripSeparator());
        system.DropDownItems.Add(new ToolStripMenuItem("Đăng xuất", null, (_, _) =>
        {
            LogoutRequested = true;
            Close();
        }));
        system.DropDownItems.Add(new ToolStripMenuItem("Thoát", null, (_, _) => Close()));

        menu.Items.AddRange([system, catalogs, operations, reports]);
        menu.MdiWindowListItem = new ToolStripMenuItem("Cửa sổ");
        menu.Items.Add(menu.MdiWindowListItem);
        return menu;
    }

    private ToolStripMenuItem AddItem(ToolStripMenuItem parent, string title, Func<Form> createForm)
    {
        var item = new ToolStripMenuItem(title, null, (_, _) => OpenChild(title, createForm));
        parent.DropDownItems.Add(item);
        return item;
    }

    private void OpenChild(string key, Func<Form> createForm)
    {
        if (_openForms.TryGetValue(key, out Form? existing))
        {
            existing.Activate();
            return;
        }

        Form child = createForm();
        child.MdiParent = this;
        child.FormClosed += (_, _) => _openForms.Remove(key);
        _openForms[key] = child;
        child.Show();
        child.WindowState = FormWindowState.Maximized;
    }

    private StatusStrip BuildStatusBar(User user, string databaseDescription)
    {
        string role = user.Role == UserRole.Owner ? "Chủ sở hữu" : "Khách (chỉ xem)";
        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(new ToolStripStatusLabel($"Người dùng: {user.Username} — {role}"));
        statusStrip.Items.Add(new ToolStripStatusLabel($"CSDL: {databaseDescription}"));
        statusStrip.Items.Add(_alertStatusLabel);

        int overdue = _billService.CountOverdue();
        if (overdue > 0)
        {
            _alertStatusLabel.Text = $"Có {overdue} hóa đơn quá hạn — xem Nghiệp vụ → Hóa đơn định kỳ.";
        }

        return statusStrip;
    }
}
