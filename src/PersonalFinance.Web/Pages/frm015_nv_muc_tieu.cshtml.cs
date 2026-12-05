using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm015_nv_muc_tieu: mục tiêu tiết kiệm. Đặt số tiền cần có và hạn (nếu muốn), góp dần hoặc rút bớt,
/// xem tiến độ, trạng thái và số tiền nên để dành mỗi tháng để kịp hạn.
/// </summary>
public class Frm015NvMucTieuModel : PageBase
{
    public Frm015NvMucTieuModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public GoalInput Input { get; set; } = new();

    public IReadOnlyList<SavingsGoal> Goals { get; private set; } = [];

    public DateOnly Today => App.Clock.Today;

    public decimal TotalSaved => Goals.Sum(g => g.SavedAmount);

    public decimal TotalTarget => Goals.Sum(g => g.TargetAmount);

    public int ReachedCount => Goals.Count(g => g.IsReached);

    /// <summary>Tổng số tiền nên để dành mỗi tháng cho các mục tiêu có hạn và chưa đạt.</summary>
    public decimal MonthlyTotal => Goals.Sum(g => g.MonthlyNeeded(Today) ?? 0m);

    public void OnGet()
    {
        Goals = App.Goals.GetAll();
    }

    public IActionResult OnPostCreate()
    {
        if (string.IsNullOrWhiteSpace(Input.Name))
        {
            FieldError("Input.Name", "Hãy đặt tên cho mục tiêu.");
        }

        if (Input.Target is not > 0)
        {
            FieldError("Input.Target", "Số tiền mục tiêu phải lớn hơn 0.");
        }

        if (Input.Initial is < 0)
        {
            FieldError("Input.Initial", "Số tiền đã có không được âm.");
        }

        if (ModelState.IsValid
            && Run(() => App.Goals.Create(Input.Name!, Input.Target!.Value, Input.Date, Input.Initial ?? 0m), $"Đã tạo mục tiêu '{Input.Name!.Trim()}'."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostUpdate(Guid id, string? name, decimal target, DateOnly? date)
    {
        return Act(() => App.Goals.Update(id, name ?? string.Empty, target, date), "Đã lưu thay đổi của mục tiêu.");
    }

    public IActionResult OnPostContribute(Guid id, decimal amount)
    {
        return Act(() => App.Goals.Contribute(id, amount), $"Đã góp thêm {Format.Money(amount)} vào mục tiêu.");
    }

    public IActionResult OnPostWithdraw(Guid id, decimal amount)
    {
        return Act(() => App.Goals.Withdraw(id, amount), $"Đã rút {Format.Money(amount)} khỏi mục tiêu.");
    }

    public IActionResult OnPostDelete(Guid id)
    {
        return Act(() => App.Goals.Delete(id), "Đã xoá mục tiêu.");
    }

    private IActionResult Act(Action action, string message)
    {
        if (Run(action, message))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public sealed class GoalInput
    {
        public string? Name { get; set; }

        public decimal? Target { get; set; }

        public DateOnly? Date { get; set; }

        /// <summary>Số đã có sẵn; bỏ trống nghĩa là 0.</summary>
        public decimal? Initial { get; set; }
    }
}
