using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case phụ trợ: quản lý danh mục thu/chi.</summary>
public class CategoryService
{
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Budget> _budgets;
    private readonly IRepository<Bill> _bills;
    private readonly UserSession _session;

    public CategoryService(
        IRepository<Category> categories,
        IRepository<Transaction> transactions,
        IRepository<Budget> budgets,
        IRepository<Bill> bills,
        UserSession session)
    {
        _categories = categories;
        _transactions = transactions;
        _budgets = budgets;
        _bills = bills;
        _session = session;
    }

    public IReadOnlyList<Category> GetAll()
    {
        return _categories.GetAll();
    }

    /// <summary>
    /// Lần chạy đầu tiên chưa có danh mục nào: tạo sẵn một bộ danh mục thông dụng.
    /// Đây là bước khởi tạo hệ thống, chạy trước khi đăng nhập nên không kiểm tra quyền.
    /// </summary>
    public void CreateDefaultsIfEmpty()
    {
        if (_categories.GetAll().Count > 0)
        {
            return;
        }

        foreach ((string name, CategoryKind kind) in Defaults)
        {
            AddCategory(name, kind);
        }
    }

    /// <summary>Bộ danh mục thông dụng có sẵn trong mọi sổ mới (lần chạy đầu, hoặc người vừa đăng ký).</summary>
    public static IReadOnlyList<(string Name, CategoryKind Kind)> Defaults { get; } =
    [
        ("Lương", CategoryKind.Income),
        ("Thưởng", CategoryKind.Income),
        ("Thu nhập khác", CategoryKind.Income),
        ("Ăn uống", CategoryKind.Expense),
        ("Đi lại", CategoryKind.Expense),
        ("Nhà ở", CategoryKind.Expense),
        ("Mua sắm", CategoryKind.Expense),
        ("Giải trí", CategoryKind.Expense),
        ("Chi phí khác", CategoryKind.Expense),
    ];

    public Category Create(string name, CategoryKind kind)
    {
        _session.Require(Permission.ModifyData);
        return AddCategory(name, kind);
    }

    private Category AddCategory(string name, CategoryKind kind)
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
        _session.Require(Permission.ModifyData);
        Category category = _categories.Require(categoryId, "danh mục");
        category.Rename(newName);
        _categories.Update(category);
    }

    /// <summary>Quy tắc: không xoá danh mục đang được giao dịch, ngân sách hoặc hóa đơn sử dụng.</summary>
    public void Delete(Guid categoryId)
    {
        _session.Require(Permission.ModifyData);
        Category category = _categories.Require(categoryId, "danh mục");

        foreach (Transaction transaction in _transactions.GetAll())
        {
            if (transaction.Category?.Id == categoryId)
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

        foreach (Bill bill in _bills.GetAll())
        {
            if (bill.Category.Id == categoryId)
            {
                throw new DomainException($"Không thể xoá danh mục '{category.Name}' vì đang có hóa đơn định kỳ.");
            }
        }

        _categories.Remove(categoryId);
    }
}
