namespace PersonalFinance.Domain.Entities;

/// <summary>
/// Điều chỉnh số dư: khi số dư trong sổ lệch với số dư thực tế (quên ghi, phí ngân hàng, tiền lẻ),
/// người dùng nhập số dư thực tế và hệ thống ghi phần chênh lệch thành một giao dịch loại này.
/// Không có hạng mục và không cộng vào tổng thu, tổng chi, nên báo cáo thu chi không bị sai lệch.
/// Thêm loại giao dịch này chỉ cần thêm một lớp con; <c>TransactionService</c> vẫn gọi
/// <see cref="Transaction.Apply"/> như mọi loại khác (đa hình).
/// </summary>
public class BalanceAdjustment : Transaction
{
    public BalanceAdjustment(Guid id, DateOnly date, decimal amount, Account account, bool increase, string? note = null)
        : base(id, date, amount, note)
    {
        ArgumentNullException.ThrowIfNull(account);
        Account = account;
        Increase = increase;
    }

    public Account Account { get; }

    /// <summary>true: số dư thực tế cao hơn trong sổ; false: thấp hơn.</summary>
    public bool Increase { get; }

    public override TransactionKind Kind => Increase ? TransactionKind.AdjustUp : TransactionKind.AdjustDown;

    public override Account MainAccount => Account;

    public override string CounterpartyName => "Điều chỉnh số dư";

    public override IReadOnlyList<Account> AffectedAccounts => [Account];

    public override void Apply()
    {
        if (Increase)
        {
            Account.Deposit(Amount);
        }
        else
        {
            Account.Withdraw(Amount);
        }
    }

    public override void Revert()
    {
        if (Increase)
        {
            Account.Withdraw(Amount);
        }
        else
        {
            Account.Deposit(Amount);
        }
    }
}
