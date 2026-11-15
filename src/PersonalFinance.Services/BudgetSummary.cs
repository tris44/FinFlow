using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Services;

/// <summary>Một dòng trên màn hình ngân sách: hạn mức, đã chi, còn lại và tình trạng.</summary>
public sealed record BudgetSummary(Budget Budget, decimal Spent, BudgetStatus Status)
{
    public decimal Remaining => Budget.Limit - Spent;
}
