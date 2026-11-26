using PersonalFinance.Domain.Entities;
using PersonalFinance.Services.Alerts;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Người quan sát của bản web (mẫu Observer). Bản WinForms hiện hộp thông báo; bản web gom cảnh báo lại
/// để trang hiển thị sau khi lưu. Lớp BudgetMonitor (chủ thể) không phải sửa dòng nào.
/// </summary>
public sealed class BudgetAlertCollector : IBudgetObserver
{
    private readonly List<string> _messages = [];

    public IReadOnlyList<string> Messages => _messages;

    public void OnBudgetAlert(BudgetAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Budget budget = alert.Budget;
        string situation = alert.Status == BudgetStatus.Exceeded ? "đã VƯỢT hạn mức" : "sắp hết";
        _messages.Add(
            $"Ngân sách '{budget.Category.Name}' tháng {budget.Month}/{budget.Year} {situation}: "
            + $"đã chi {Format.Money(alert.Spent)} trên {Format.Money(budget.Limit)}.");
    }
}
