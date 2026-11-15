namespace PersonalFinance.Domain.Entities;

/// <summary>Ví điện tử (MoMo, ZaloPay). Số dư không bao giờ âm.</summary>
public class EWalletAccount : Account
{
    public EWalletAccount(Guid id, string name, decimal balance)
        : base(id, name, balance)
    {
        EnsureNotNegative(balance);
    }

    public override AccountKind Kind => AccountKind.EWallet;
}
