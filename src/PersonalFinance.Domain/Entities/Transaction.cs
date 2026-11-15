using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>
/// Một lần tiền vào, ra hoặc chuyển giữa các tài khoản.
/// Lớp trừu tượng: mỗi loại giao dịch tự quyết định nó tác động lên số dư thế nào.
/// </summary>
public abstract class Transaction : IEntity
{
    protected Transaction(Guid id, DateOnly date, decimal amount, string? note)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã giao dịch không hợp lệ.");
        }

        if (amount <= 0m)
        {
            throw new DomainException("Số tiền giao dịch phải lớn hơn 0.");
        }

        if (date > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new DomainException("Ngày giao dịch không được ở tương lai.");
        }

        Id = id;
        Date = date;
        Amount = amount;
        Note = note?.Trim() ?? string.Empty;
    }

    public Guid Id { get; }

    /// <summary>Ngày phát sinh giao dịch.</summary>
    public DateOnly Date { get; }

    /// <summary>Số tiền, luôn dương. Chiều tăng/giảm do loại giao dịch quyết định.</summary>
    public decimal Amount { get; }

    /// <summary>Ghi chú tự do của người dùng, có thể rỗng.</summary>
    public string Note { get; }

    public abstract TransactionKind Kind { get; }

    /// <summary>Các tài khoản bị thay đổi số dư bởi giao dịch này (cần lưu lại sau khi thực hiện).</summary>
    public abstract IReadOnlyList<Account> AffectedAccounts { get; }

    /// <summary>Thực hiện giao dịch: cập nhật số dư các tài khoản liên quan.</summary>
    public abstract void Apply();

    /// <summary>Hoàn tác giao dịch (dùng khi xoá): đưa số dư về như trước khi thực hiện.</summary>
    public abstract void Revert();
}
