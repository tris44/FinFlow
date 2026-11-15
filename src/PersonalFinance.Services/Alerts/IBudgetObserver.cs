namespace PersonalFinance.Services.Alerts;

/// <summary>
/// Mẫu Observer, vai "người quan sát": ai muốn nhận cảnh báo ngân sách thì cài đặt interface này
/// rồi đăng ký với <see cref="BudgetMonitor"/>.
/// </summary>
public interface IBudgetObserver
{
    void OnBudgetAlert(BudgetAlert alert);
}
