using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm001_tong_quan: trang chính sau khi đăng nhập, tóm tắt tình hình tài chính của một tháng.</summary>
public class Frm001TongQuanModel : PageBase
{
    /// <summary>Bảng màu phân loại cho biểu đồ tròn (đã kiểm tra phân biệt được với người mù màu). Không dùng đỏ/xanh lá vì hai màu này dành cho chi/thu.</summary>
    public static readonly string[] SliceColors = ["#257de0", "#f47230", "#00b894", "#f2a600", "#ee7fac", "#6a4ce2"];

    public const string OtherColor = "#a3a8b3";

    private readonly IClock _clock;

    public Frm001TongQuanModel(AppServices app, IClock clock)
        : base(app)
    {
        _clock = clock;
    }

    /// <summary>Tháng đang xem, dạng yyyy-MM trên địa chỉ trang (?thang=2026-10). Bỏ trống là tháng hiện tại.</summary>
    [BindProperty(SupportsGet = true, Name = "thang")]
    public string? MonthParam { get; set; }

    /// <summary>Lọc giao dịch gần đây: "thu", "chi" hoặc bỏ trống.</summary>
    [BindProperty(SupportsGet = true, Name = "loai")]
    public string? RecentKind { get; set; }

    public DateOnly Today { get; private set; }

    /// <summary>Các khối người dùng chọn hiện trên trang (nút Tùy chỉnh).</summary>
    public DashboardLayout Layout { get; private set; } = DashboardLayout.Default;

    public int Year { get; private set; }

    public int Month { get; private set; }

    public IReadOnlyList<(string Value, string Label)> MonthOptions { get; private set; } = [];

    public NetWorthSummary NetWorth { get; private set; } = null!;

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public MonthlySummary Summary { get; private set; } = null!;

    public IReadOnlyList<BudgetSummary> Budgets { get; private set; } = [];

    public IReadOnlyList<Bill> BillsToWatch { get; private set; } = [];

    public IReadOnlyList<Transaction> Recent { get; private set; } = [];

    public IReadOnlyList<DonutSlice> Slices { get; private set; } = [];

    /// <summary>Thu chi của tháng liền trước tháng đang xem, để so sánh.</summary>
    public MonthlySummary PrevSummary { get; private set; } = null!;

    /// <summary>Chi tiêu cộng dồn theo ngày của tháng đang xem (chỉ đến hôm nay nếu là tháng hiện tại).</summary>
    public IReadOnlyList<decimal> SpendNow { get; private set; } = [];

    /// <summary>Chi tiêu cộng dồn theo ngày của tháng trước, đủ cả tháng.</summary>
    public IReadOnlyList<decimal> SpendPrev { get; private set; } = [];

    /// <summary>Tài khoản xếp theo loại: tiền mặt, ngân hàng, ví điện tử, thẻ tín dụng.</summary>
    public IReadOnlyList<IGrouping<AccountKind, Account>> AccountGroups { get; private set; } = [];

    /// <summary>Tối đa 3 mục tiêu chưa đạt, gần hạn nhất trước.</summary>
    public IReadOnlyList<SavingsGoal> Goals { get; private set; } = [];

    /// <summary>Mọi giao dịch, để cộng tổng thu chi của từng ngày trong danh sách gần đây.</summary>
    public IReadOnlyList<Transaction> AllTransactions { get; private set; } = [];

    /// <summary>Tháng hiện tại đã đặt ngân sách cho hạng mục nào chưa (bước 3 của phần "Bắt đầu").</summary>
    public bool HasBudgetThisMonth { get; private set; }

    /// <summary>Sổ còn trống hoàn toàn (vừa đăng ký): chỉ hiện phần hướng dẫn bắt đầu, chưa hiện số liệu.</summary>
    public bool IsBlankLedger => Accounts.Count == 0 && AllTransactions.Count == 0;

    /// <summary>Hiện phần "Bắt đầu" cho người ghi được, tới khi làm xong cả ba bước.</summary>
    public bool ShowOnboarding => App.CanModify && (Accounts.Count == 0 || AllTransactions.Count == 0 || !HasBudgetThisMonth);

    public string Greeting => _clock.Now.Hour switch
    {
        < 4 => "Chào buổi tối",
        < 11 => "Chào buổi sáng",
        < 14 => "Chào buổi trưa",
        < 18 => "Chào buổi chiều",
        _ => "Chào buổi tối",
    };

    /// <summary>Tỷ lệ tiết kiệm của tháng: phần còn lại chia cho thu nhập (null nếu chưa có thu).</summary>
    public decimal? SavingsRate => Summary.TotalIncome > 0 ? Summary.Net / Summary.TotalIncome : null;

    /// <summary>Chi tháng này so với tháng trước, dạng tỷ lệ thay đổi (null nếu tháng trước không chi).</summary>
    public decimal? ExpenseChange => PrevSummary.TotalExpense > 0
        ? (Summary.TotalExpense - PrevSummary.TotalExpense) / PrevSummary.TotalExpense
        : null;

    public decimal AccountAssets => Accounts.Where(a => a.Balance > 0).Sum(a => a.Balance);

    public decimal AccountDebts => -Accounts.Where(a => a.Balance < 0).Sum(a => a.Balance);

    /// <summary>Lãi chưa thực hiện tính theo phần trăm trên giá vốn (0 nếu chưa đầu tư).</summary>
    public decimal UnrealizedRatio
    {
        get
        {
            decimal cost = NetWorth.InvestmentValue - NetWorth.UnrealizedProfit;
            return cost == 0m ? 0m : NetWorth.UnrealizedProfit / cost;
        }
    }

    public void OnGet()
    {
        Layout = DashboardLayout.FromCookie(Request.Cookies[DashboardLayout.CookieName(App.Session.CurrentUser!.Id)]);
        Today = _clock.Today;
        (Year, Month) = MonthPicker.Parse(MonthParam, Today);
        MonthOptions = MonthPicker.Options(Today);

        NetWorth = App.Reports.GetNetWorth();
        Accounts = App.Accounts.GetAll();
        Summary = App.Reports.GetMonthlySummary(Year, Month);
        Budgets = App.Budgets.GetSummaries(Year, Month);
        Slices = BuildSlices(Summary.ExpensesByCategory, App.Categories.GetAll());

        DateOnly first = new(Year, Month, 1);
        DateOnly prevFirst = first.AddMonths(-1);
        PrevSummary = App.Reports.GetMonthlySummary(prevFirst.Year, prevFirst.Month);
        AllTransactions = App.Transactions.GetAll();
        HasBudgetThisMonth = App.Budgets.GetSummaries(Today.Year, Today.Month).Count > 0;
        int lastDay = first.Year == Today.Year && first.Month == Today.Month ? Today.Day : DateTime.DaysInMonth(Year, Month);
        SpendNow = Cumulative(first, lastDay);
        SpendPrev = Cumulative(prevFirst, DateTime.DaysInMonth(prevFirst.Year, prevFirst.Month));

        AccountGroups = Accounts.GroupBy(a => a.Kind).OrderBy(g => g.Key).ToList();
        Goals = App.Goals.GetAll().Where(g => !g.IsReached).Take(3).ToList();

        // Hóa đơn cần chú ý: quá hạn, hoặc chờ thanh toán và đến hạn trong 14 ngày tới.
        BillsToWatch = App.Bills.GetAll()
            .Where(bill => bill.Status == BillStatus.Overdue
                || (bill.Status == BillStatus.Pending && bill.DueDate <= Today.AddDays(14)))
            .OrderBy(bill => bill.DueDate)
            .ToList();

        IEnumerable<Transaction> recent = App.Transactions.GetAll();
        recent = RecentKind switch
        {
            "thu" => recent.Where(t => t.Kind == TransactionKind.Income),
            "chi" => recent.Where(t => t.Kind == TransactionKind.Expense),
            _ => recent,
        };
        Recent = recent.Take(5).ToList();
    }

    /// <summary>Lưu lựa chọn trong hộp Tùy chỉnh. <paramref name="reset"/>: trở về các khối mặc định.</summary>
    public IActionResult OnPostLayout(List<string>? shown, bool reset = false)
    {
        string name = DashboardLayout.CookieName(App.Session.CurrentUser!.Id);
        if (reset)
        {
            Response.Cookies.Delete(name);
        }
        else
        {
            Response.Cookies.Append(name, DashboardLayout.ToCookie(shown), new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
            });
        }

        return RedirectToPage(new { thang = MonthParam });
    }

    /// <summary>Bước chia trục tròn số (1, 2, 2,5, 5 × 10^k), khoảng 5 bước phủ được giá trị lớn nhất.</summary>
    public static decimal NiceStep(decimal max)
    {
        if (max <= 0m)
        {
            return 1_000_000m;
        }

        double raw = (double)max / 5;
        double pow = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double step = new[] { 1, 2, 2.5, 5, 10 }.Select(m => m * pow).First(v => v >= raw);
        return (decimal)step;
    }

    /// <summary>Cộng dồn tiền chi từ ngày 1 đến từng ngày (phần tử 0 là ngày 1).</summary>
    private List<decimal> Cumulative(DateOnly first, int days)
    {
        var perDay = AllTransactions
            .Where(t => t.Date.Year == first.Year && t.Date.Month == first.Month)
            .GroupBy(t => t.Date.Day)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.ExpenseAmount));
        var result = new List<decimal>(days);
        decimal running = 0m;
        for (int day = 1; day <= days; day++)
        {
            running += perDay.GetValueOrDefault(day);
            result.Add(running);
        }

        return result;
    }

    /// <summary>Câu mô tả hạn của hóa đơn, ví dụ "Quá hạn 3 ngày" hoặc "Còn 5 ngày".</summary>
    public string DueText(Bill bill)
    {
        int days = bill.DueDate.DayNumber - Today.DayNumber;
        return days switch
        {
            < 0 => $"Quá hạn {-days} ngày ({Format.Date(bill.DueDate)})",
            0 => $"Đến hạn hôm nay ({Format.Date(bill.DueDate)})",
            _ => $"Hạn {Format.Date(bill.DueDate)} (còn {days} ngày)",
        };
    }

    /// <summary>
    /// Dựng các lát của biểu đồ tròn. Màu gắn với hạng mục (theo thứ tự tên), không theo thứ hạng,
    /// nên đổi tháng thì "Ăn uống" vẫn giữ một màu. Hạng mục thứ 7 trở đi gộp vào "Khác".
    /// </summary>
    private static List<DonutSlice> BuildSlices(IReadOnlyList<CategoryTotal> totals, IReadOnlyList<Category> categories)
    {
        CultureInfo vi = CultureInfo.GetCultureInfo("vi-VN");
        List<string> order = categories
            .Where(c => c.Kind == CategoryKind.Expense)
            .Select(c => c.Name)
            .OrderBy(name => name, StringComparer.Create(vi, ignoreCase: true))
            .ToList();

        var slices = new List<DonutSlice>();
        decimal other = 0m;
        foreach (CategoryTotal total in totals)
        {
            int slot = order.IndexOf(total.CategoryName);
            if (slot >= 0 && slot < SliceColors.Length)
            {
                slices.Add(new DonutSlice(total.CategoryName, total.Amount, SliceColors[slot]));
            }
            else
            {
                other += total.Amount;
            }
        }

        slices = slices.OrderByDescending(s => s.Amount).ToList();
        if (other > 0m)
        {
            slices.Add(new DonutSlice("Khác", other, OtherColor)); // "Khác" luôn đứng cuối
        }

        return slices;
    }
}

/// <summary>Một lát của biểu đồ tròn cơ cấu chi tiêu.</summary>
public sealed record DonutSlice(string Name, decimal Amount, string Color);
