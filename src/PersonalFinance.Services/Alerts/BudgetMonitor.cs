using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Services.Alerts;

/// <summary>
/// Mẫu Observer, vai "chủ thể": giữ danh sách người quan sát và báo cho tất cả
/// khi một khoản chi làm ngân sách chạm ngưỡng cảnh báo hoặc vượt hạn mức.
/// Lớp này không biết người quan sát là màn hình, file log hay thứ gì khác.
/// </summary>
public class BudgetMonitor
{
    private readonly IRepository<Budget> _budgets;
    private readonly IRepository<Transaction> _transactions;
    private readonly List<IBudgetObserver> _observers = [];

    public BudgetMonitor(IRepository<Budget> budgets, IRepository<Transaction> transactions)
    {
        _budgets = budgets;
        _transactions = transactions;
    }

    public void Subscribe(IBudgetObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Unsubscribe(IBudgetObserver observer)
    {
        _observers.Remove(observer);
    }

    /// <summary>Gọi sau khi một giao dịch đã được ghi nhận. Chỉ khoản chi mới ảnh hưởng tới ngân sách.</summary>
    public void CheckAfter(Transaction transaction)
    {
        // Đa hình: chỉ giao dịch có phần chi mới ảnh hưởng tới ngân sách.
        if (transaction.ExpenseAmount == 0m || transaction.Category is null)
        {
            return;
        }

        IReadOnlyList<Transaction> allTransactions = _transactions.GetAll();

        foreach (Budget budget in _budgets.GetAll())
        {
            if (budget.Category.Id != transaction.Category.Id || !budget.Covers(transaction.Date))
            {
                continue;
            }

            decimal spent = budget.CalculateSpent(allTransactions);
            BudgetStatus status = budget.Evaluate(spent);

            if (status != BudgetStatus.Ok)
            {
                Notify(new BudgetAlert(budget, spent, status));
            }
        }
    }

    private void Notify(BudgetAlert alert)
    {
        // Duyệt trên bản sao để người quan sát có thể tự huỷ đăng ký ngay trong lúc nhận cảnh báo.
        foreach (IBudgetObserver observer in _observers.ToList())
        {
            observer.OnBudgetAlert(alert);
        }
    }
}
