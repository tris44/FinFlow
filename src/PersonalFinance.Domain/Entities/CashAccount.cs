namespace PersonalFinance.Domain.Entities;

/// <summary>Tài khoản tiền mặt (ví, két). Số dư không bao giờ âm.</summary>
public class CashAccount : Account
{
    public CashAccount(Guid id, string name, decimal balance)
        : base(id, name, balance)
    {
        EnsureNotNegative(balance);
    }

    public override AccountKind Kind => AccountKind.Cash;
}
