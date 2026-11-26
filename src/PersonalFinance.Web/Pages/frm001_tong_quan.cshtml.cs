using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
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
        Today = _clock.Today;
        (Year, Month) = MonthPicker.Parse(MonthParam, Today);
        MonthOptions = MonthPicker.Options(Today);

        NetWorth = App.Reports.GetNetWorth();
        Accounts = App.Accounts.GetAll();
        Summary = App.Reports.GetMonthlySummary(Year, Month);
        Budgets = App.Budgets.GetSummaries(Year, Month);
        Slices = BuildSlices(Summary.ExpensesByCategory, App.Categories.GetAll());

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
        Recent = recent.Take(8).ToList();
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
