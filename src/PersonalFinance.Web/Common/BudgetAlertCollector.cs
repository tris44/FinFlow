using PersonalFinance.Domain.Entities;
using PersonalFinance.Services.Alerts;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Người quan sát của bản web (mẫu Observer). Bản WinForms hiện hộp thông báo; bản web gom cảnh báo lại
/// để trang hiển thị sau khi lưu. Lớp BudgetMonitor (chủ thể) không phải sửa dòng nào.
/// </summary>
public sealed class BudgetAlertCollector : IBudgetObserver
{
    // Mỗi ngân sách giữ một câu mới nhất: nhập sao kê ghi nhiều khoản chi liền nhau thì chỉ báo tình trạng cuối cùng.
    private readonly List<Guid> _order = [];
    private readonly Dictionary<Guid, string> _latest = [];

    public IReadOnlyList<string> Messages => _order.Select(id => _latest[id]).ToList();

    public void OnBudgetAlert(BudgetAlert alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        Budget budget = alert.Budget;
        string situation = alert.Status == BudgetStatus.Exceeded ? "đã VƯỢT hạn mức" : "sắp hết";
        if (!_latest.ContainsKey(budget.Id))
        {
            _order.Add(budget.Id);
        }

        _latest[budget.Id] = $"Ngân sách '{budget.Category.Name}' tháng {budget.Month}/{budget.Year} {situation}: "
            + $"đã chi {Format.Money(alert.Spent)} trên {Format.Money(budget.Limit)}.";
    }
}
