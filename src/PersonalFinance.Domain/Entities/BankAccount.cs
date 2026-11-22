using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Tài khoản thanh toán tại ngân hàng. Số dư không bao giờ âm.</summary>
public class BankAccount : Account
{
    public BankAccount(Guid id, string name, decimal balance, string bankName)
        : base(id, name, balance)
    {
        EnsureNotNegative(balance);

        if (string.IsNullOrWhiteSpace(bankName))
        {
            throw new DomainException("Tên ngân hàng không được để trống.");
        }

        BankName = bankName.Trim();
    }

    /// <summary>Tên ngân hàng mở tài khoản, ví dụ "Vietcombank".</summary>
    public string BankName { get; }

    public override AccountKind Kind => AccountKind.Bank;

    public override string DetailText => BankName;
}
