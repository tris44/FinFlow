using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case "Lập ngân sách theo danh mục và theo dõi mức đã chi".</summary>
public class BudgetService
{
    private readonly IRepository<Budget> _budgets;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Transaction> _transactions;
    private readonly decimal _warningThreshold;
    private readonly UserSession _session;

    public BudgetService(
        IRepository<Budget> budgets,
        IRepository<Category> categories,
        IRepository<Transaction> transactions,
        decimal warningThreshold,
        UserSession session)
    {
        _budgets = budgets;
        _categories = categories;
        _transactions = transactions;
        _warningThreshold = warningThreshold;
        _session = session;
    }

    public Budget Create(Guid categoryId, int year, int month, decimal limit)
    {
        _session.Require(Permission.ModifyData);
        Category category = _categories.Require(categoryId, "danh mục");

        foreach (Budget existing in _budgets.GetAll())
        {
            if (existing.Category.Id == categoryId && existing.Year == year && existing.Month == month)
            {
                throw new DomainException(
                    $"Danh mục '{category.Name}' đã có ngân sách cho tháng {month}/{year}.");
            }
        }

        var budget = new Budget(Guid.NewGuid(), category, year, month, limit, _warningThreshold);
        _budgets.Add(budget);
        return budget;
    }

    public void ChangeLimit(Guid budgetId, decimal newLimit)
    {
        _session.Require(Permission.ModifyData);
        Budget budget = _budgets.Require(budgetId, "ngân sách");
        budget.ChangeLimit(newLimit);
        _budgets.Update(budget);
    }

    public void Delete(Guid budgetId)
    {
        _session.Require(Permission.ModifyData);
        _budgets.Require(budgetId, "ngân sách");
        _budgets.Remove(budgetId);
    }

    /// <summary>Tình trạng mọi ngân sách của một tháng.</summary>
    public IReadOnlyList<BudgetSummary> GetSummaries(int year, int month)
    {
        IReadOnlyList<Transaction> transactions = _transactions.GetAll();
        var summaries = new List<BudgetSummary>();

        foreach (Budget budget in _budgets.GetAll())
        {
            if (budget.Year == year && budget.Month == month)
            {
                decimal spent = budget.CalculateSpent(transactions);
                summaries.Add(new BudgetSummary(budget, spent, budget.Evaluate(spent)));
            }
        }

        return summaries;
    }
}
