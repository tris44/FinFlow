using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm001_tong_quan: trang chính sau khi đăng nhập, tóm tắt tình hình tài chính.</summary>
public class Frm001TongQuanModel : PageBase
{
    private readonly IClock _clock;

    public Frm001TongQuanModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    public DateOnly Today { get; private set; }

    public NetWorthSummary NetWorth { get; private set; } = null!;

    public MonthlySummary ThisMonth { get; private set; } = null!;

    public IReadOnlyList<BudgetSummary> Budgets { get; private set; } = [];

    public IReadOnlyList<Bill> BillsToWatch { get; private set; } = [];

    public IReadOnlyList<Transaction> Recent { get; private set; } = [];

    public void OnGet()
    {
        Today = _clock.Today;
        NetWorth = App.Reports.GetNetWorth();
        ThisMonth = App.Reports.GetMonthlySummary(Today.Year, Today.Month);
        Budgets = App.Budgets.GetSummaries(Today.Year, Today.Month);

        // Hóa đơn cần chú ý: quá hạn, hoặc chờ thanh toán và đến hạn trong 14 ngày tới.
        BillsToWatch = App.Bills.GetAll()
            .Where(bill => bill.Status == BillStatus.Overdue
                || (bill.Status == BillStatus.Pending && bill.DueDate <= Today.AddDays(14)))
            .ToList();
        Recent = App.Transactions.GetAll().Take(8).ToList();
    }
}
