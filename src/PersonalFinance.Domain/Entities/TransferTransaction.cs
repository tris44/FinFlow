using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Chuyển khoản nội bộ giữa hai tài khoản của cùng người dùng.</summary>
public class TransferTransaction : Transaction
{
    public TransferTransaction(
        Guid id, DateOnly date, decimal amount, Account fromAccount, Account toAccount, string? note = null)
        : base(id, date, amount, note)
    {
        ArgumentNullException.ThrowIfNull(fromAccount);
        ArgumentNullException.ThrowIfNull(toAccount);

        if (fromAccount.Id == toAccount.Id)
        {
            throw new DomainException("Không thể chuyển khoản cho chính tài khoản đó.");
        }

        FromAccount = fromAccount;
        ToAccount = toAccount;
    }

    /// <summary>Tài khoản nguồn (bị trừ).</summary>
    public Account FromAccount { get; }

    /// <summary>Tài khoản đích (được cộng).</summary>
    public Account ToAccount { get; }

    public override TransactionKind Kind => TransactionKind.Transfer;

    public override Account MainAccount => FromAccount;

    public override Account DestinationAccount => ToAccount;

    public override string CounterpartyName => ToAccount.Name;

    public override IReadOnlyList<Account> AffectedAccounts => [FromAccount, ToAccount];

    public override void Apply()
    {
        // Rút trước: nếu nguồn không đủ tiền thì ngoại lệ ném ra ở đây và đích chưa bị đụng tới.
        FromAccount.Withdraw(Amount);
        ToAccount.Deposit(Amount);
    }

    public override void Revert()
    {
        ToAccount.Withdraw(Amount);
        FromAccount.Deposit(Amount);
    }
}
