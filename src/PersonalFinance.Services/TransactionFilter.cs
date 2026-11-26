using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Services;

/// <summary>
/// Điều kiện tìm kiếm giao dịch (lọc nhiều tiêu chí). Tiêu chí nào để trống (null) thì bỏ qua.
/// </summary>
public sealed record TransactionFilter(
    DateOnly? From = null,
    DateOnly? To = null,
    TransactionKind? Kind = null,
    Guid? AccountId = null,
    Guid? CategoryId = null,
    string? Keyword = null)
{
    /// <summary>Một giao dịch có thoả mọi tiêu chí không.</summary>
    public bool Matches(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (From is DateOnly from && transaction.Date < from)
        {
            return false;
        }

        if (To is DateOnly to && transaction.Date > to)
        {
            return false;
        }

        if (Kind is TransactionKind kind && transaction.Kind != kind)
        {
            return false;
        }

        // Chuyển khoản liên quan tới hai tài khoản: khớp nếu là tài khoản đi hoặc tài khoản đến.
        if (AccountId is Guid accountId
            && transaction.MainAccount.Id != accountId
            && transaction.DestinationAccount?.Id != accountId)
        {
            return false;
        }

        if (CategoryId is Guid categoryId && transaction.Category?.Id != categoryId)
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(Keyword)
            || transaction.Note.Contains(Keyword.Trim(), StringComparison.CurrentCultureIgnoreCase)
            || (transaction.Category?.Name.Contains(Keyword.Trim(), StringComparison.CurrentCultureIgnoreCase) ?? false);
    }
}
