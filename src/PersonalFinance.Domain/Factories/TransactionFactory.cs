using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Factories;

/// <summary>
/// Nơi duy nhất quyết định "loại nào thì tạo lớp nào" cho giao dịch.
/// </summary>
public static class TransactionFactory
{
    /// <param name="account">Tài khoản nhận (thu), bị trừ (chi) hoặc tài khoản nguồn (chuyển khoản).</param>
    /// <param name="category">Bắt buộc với thu/chi; bỏ qua với chuyển khoản.</param>
    /// <param name="toAccount">Tài khoản đích, bắt buộc với chuyển khoản.</param>
    public static Transaction Create(
        TransactionKind kind,
        Guid id,
        DateOnly date,
        decimal amount,
        Account account,
        Category? category = null,
        Account? toAccount = null,
        string? note = null)
    {
        switch (kind)
        {
            case TransactionKind.Income:
                return new IncomeTransaction(id, date, amount, account, RequireCategory(category), note);

            case TransactionKind.Expense:
                return new ExpenseTransaction(id, date, amount, account, RequireCategory(category), note);

            case TransactionKind.Transfer:
                if (toAccount is null)
                {
                    throw new DomainException("Chuyển khoản phải có tài khoản đích.");
                }

                return new TransferTransaction(id, date, amount, account, toAccount, note);

            case TransactionKind.AdjustUp:
            case TransactionKind.AdjustDown:
                return new BalanceAdjustment(id, date, amount, account, kind == TransactionKind.AdjustUp, note);

            default:
                throw new DomainException($"Loại giao dịch '{kind}' không được hỗ trợ.");
        }
    }

    private static Category RequireCategory(Category? category)
    {
        return category ?? throw new DomainException("Giao dịch thu/chi phải có danh mục.");
    }
}
