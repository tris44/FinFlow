using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Services;

/// <summary>Use case phụ trợ: quản lý danh mục thu/chi.</summary>
public class CategoryService
{
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Budget> _budgets;

    public CategoryService(
        IRepository<Category> categories, IRepository<Transaction> transactions, IRepository<Budget> budgets)
    {
        _categories = categories;
        _transactions = transactions;
        _budgets = budgets;
    }

    public IReadOnlyList<Category> GetAll()
    {
        return _categories.GetAll();
    }

    /// <summary>Lần chạy đầu tiên chưa có danh mục nào: tạo sẵn một bộ danh mục thông dụng.</summary>
    public void CreateDefaultsIfEmpty()
    {
        if (_categories.GetAll().Count > 0)
        {
            return;
        }

        foreach (string name in new[] { "Lương", "Thưởng", "Thu nhập khác" })
        {
            Create(name, CategoryKind.Income);
        }

        foreach (string name in new[] { "Ăn uống", "Đi lại", "Nhà ở", "Mua sắm", "Giải trí", "Chi phí khác" })
        {
            Create(name, CategoryKind.Expense);
        }
    }

    public Category Create(string name, CategoryKind kind)
    {
        var category = new Category(Guid.NewGuid(), name, kind);

        foreach (Category existing in _categories.GetAll())
        {
            if (existing.Kind == kind && string.Equals(existing.Name, category.Name, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException($"Đã có danh mục '{category.Name}'.");
            }
        }

        _categories.Add(category);
        return category;
    }

    public void Rename(Guid categoryId, string newName)
    {
        Category category = _categories.Require(categoryId, "danh mục");
        category.Rename(newName);
        _categories.Update(category);
    }

    /// <summary>Quy tắc: không xoá danh mục đang được giao dịch hoặc ngân sách sử dụng.</summary>
    public void Delete(Guid categoryId)
    {
        Category category = _categories.Require(categoryId, "danh mục");

        foreach (Transaction transaction in _transactions.GetAll())
        {
            bool used = transaction switch
            {
                IncomeTransaction income => income.Category.Id == categoryId,
                ExpenseTransaction expense => expense.Category.Id == categoryId,
                _ => false,
            };

            if (used)
            {
                throw new DomainException($"Không thể xoá danh mục '{category.Name}' vì đã có giao dịch.");
            }
        }

        foreach (Budget budget in _budgets.GetAll())
        {
            if (budget.Category.Id == categoryId)
            {
                throw new DomainException($"Không thể xoá danh mục '{category.Name}' vì đang có ngân sách.");
            }
        }

        _categories.Remove(categoryId);
    }
}
