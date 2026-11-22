using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Khoản chi: tiền ra khỏi một tài khoản.</summary>
public class ExpenseTransaction : Transaction
{
    public ExpenseTransaction(
        Guid id, DateOnly date, decimal amount, Account account, Category category, string? note = null)
        : base(id, date, amount, note)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(category);

        if (category.Kind != CategoryKind.Expense)
        {
            throw new DomainException($"Danh mục '{category.Name}' không phải danh mục chi.");
        }

        Account = account;
        Category = category;
    }

    /// <summary>Tài khoản bị trừ tiền.</summary>
    public Account Account { get; }

    public override Category Category { get; }

    public override TransactionKind Kind => TransactionKind.Expense;

    public override Account MainAccount => Account;

    public override string CounterpartyName => Category.Name;

    public override decimal ExpenseAmount => Amount;

    public override IReadOnlyList<Account> AffectedAccounts => [Account];

    public override void Apply()
    {
        // Không tự kiểm tra số dư ở đây: giao việc đó cho Account.Withdraw.
        Account.Withdraw(Amount);
    }

    public override void Revert()
    {
        Account.Deposit(Amount);
    }
}
