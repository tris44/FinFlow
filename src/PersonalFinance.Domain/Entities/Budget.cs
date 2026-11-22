using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Hạn mức chi cho một danh mục trong một tháng.</summary>
public class Budget : IEntity
{
    public Budget(Guid id, Category category, int year, int month, decimal limit, decimal warningThreshold = 0.8m)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (id == Guid.Empty)
        {
            throw new DomainException("Mã ngân sách không hợp lệ.");
        }

        if (category.Kind != CategoryKind.Expense)
        {
            throw new DomainException("Chỉ lập ngân sách cho danh mục chi.");
        }

        if (year < 1 || year > 9999 || month < 1 || month > 12)
        {
            throw new DomainException("Tháng/năm của ngân sách không hợp lệ.");
        }

        if (warningThreshold <= 0m || warningThreshold > 1m)
        {
            throw new DomainException("Ngưỡng cảnh báo phải lớn hơn 0 và không quá 1.");
        }

        Id = id;
        Category = category;
        Year = year;
        Month = month;
        Limit = EnsureValidLimit(limit);
        WarningThreshold = warningThreshold;
    }

    public Guid Id { get; }

    /// <summary>Danh mục chi mà ngân sách này theo dõi.</summary>
    public Category Category { get; }

    public int Year { get; }

    public int Month { get; }

    /// <summary>Số tiền tối đa dự định chi trong tháng.</summary>
    public decimal Limit { get; private set; }

    /// <summary>Tỉ lệ đã dùng thì bắt đầu cảnh báo, ví dụ 0.8 nghĩa là 80%.</summary>
    public decimal WarningThreshold { get; }

    public void ChangeLimit(decimal newLimit)
    {
        Limit = EnsureValidLimit(newLimit);
    }

    /// <summary>Ngày này có thuộc tháng của ngân sách không.</summary>
    public bool Covers(DateOnly date)
    {
        return date.Year == Year && date.Month == Month;
    }

    /// <summary>Tổng các khoản chi thuộc đúng danh mục và đúng tháng của ngân sách.</summary>
    public decimal CalculateSpent(IEnumerable<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        decimal spent = 0m;
        foreach (Transaction transaction in transactions)
        {
            // Đa hình: khoản thu và chuyển khoản có ExpenseAmount = 0 nên không cần hỏi "đây là loại gì".
            if (transaction.Category?.Id == Category.Id && Covers(transaction.Date))
            {
                spent += transaction.ExpenseAmount;
            }
        }

        return spent;
    }

    /// <summary>
    /// Quy tắc nghiệp vụ: chi vượt hạn mức là Exceeded; từ ngưỡng cảnh báo tới đúng hạn mức là Warning.
    /// </summary>
    public BudgetStatus Evaluate(decimal spent)
    {
        if (spent > Limit)
        {
            return BudgetStatus.Exceeded;
        }

        if (spent >= Limit * WarningThreshold)
        {
            return BudgetStatus.Warning;
        }

        return BudgetStatus.Ok;
    }

    public BudgetStatus Evaluate(IEnumerable<Transaction> transactions)
    {
        return Evaluate(CalculateSpent(transactions));
    }

    private static decimal EnsureValidLimit(decimal limit)
    {
        if (limit <= 0m)
        {
            throw new DomainException("Hạn mức ngân sách phải lớn hơn 0.");
        }

        return limit;
    }
}
