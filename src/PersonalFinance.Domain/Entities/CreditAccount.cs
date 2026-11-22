using System.Globalization;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>
/// Thẻ tín dụng. Số dư âm nghĩa là đang nợ; được phép nợ tối đa bằng hạn mức.
/// </summary>
public class CreditAccount : Account
{
    public CreditAccount(Guid id, string name, decimal balance, decimal creditLimit)
        : base(id, name, balance)
    {
        if (creditLimit <= 0m)
        {
            throw new DomainException("Hạn mức tín dụng phải lớn hơn 0.");
        }

        if (balance < -creditLimit)
        {
            throw new DomainException("Số nợ ban đầu không được vượt hạn mức tín dụng.");
        }

        CreditLimit = creditLimit;
    }

    /// <summary>Số tiền tối đa được phép nợ.</summary>
    public decimal CreditLimit { get; }

    /// <summary>Số tiền đang nợ (0 nếu không nợ).</summary>
    public decimal Debt => Balance < 0m ? -Balance : 0m;

    public override AccountKind Kind => AccountKind.Credit;

    public override string DetailText =>
        $"Hạn mức {CreditLimit.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}";

    /// <summary>Ghi đè: thẻ tín dụng được chi tới số dư cộng hạn mức.</summary>
    public override decimal AvailableToSpend => Balance + CreditLimit;
}
