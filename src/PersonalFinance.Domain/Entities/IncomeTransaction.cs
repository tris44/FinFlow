using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Khoản thu: tiền vào một tài khoản.</summary>
public class IncomeTransaction : Transaction
{
    public IncomeTransaction(
        Guid id, DateOnly date, decimal amount, Account account, Category category, string? note = null)
        : base(id, date, amount, note)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(category);

        if (category.Kind != CategoryKind.Income)
        {
            throw new DomainException($"Danh mục '{category.Name}' không phải danh mục thu.");
        }

        Account = account;
        Category = category;
    }

    /// <summary>Tài khoản nhận tiền.</summary>
    public Account Account { get; }

    public override Category Category { get; }

    public override TransactionKind Kind => TransactionKind.Income;

    public override Account MainAccount => Account;

    public override string CounterpartyName => Category.Name;

    public override decimal IncomeAmount => Amount;

    public override IReadOnlyList<Account> AffectedAccounts => [Account];

    public override void Apply()
    {
        Account.Deposit(Amount);
    }

    public override void Revert()
    {
        Account.Withdraw(Amount);
    }
}
