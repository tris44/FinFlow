using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Factories;

/// <summary>
/// Nơi duy nhất quyết định "loại nào thì tạo lớp nào" cho tài khoản.
/// Dùng khi người dùng tạo tài khoản mới và khi đọc lại tài khoản từ file.
/// </summary>
public static class AccountFactory
{
    public static Account Create(
        AccountKind kind,
        Guid id,
        string name,
        decimal balance,
        string? bankName = null,
        decimal? creditLimit = null)
    {
        switch (kind)
        {
            case AccountKind.Cash:
                return new CashAccount(id, name, balance);

            case AccountKind.Bank:
                return new BankAccount(id, name, balance, bankName ?? string.Empty);

           
            case AccountKind.Credit:
                return new CreditAccount(id, name, balance, creditLimit ?? 0m);

            case AccountKind.EWallet:
                return new EWalletAccount(id, name, balance);

       
            default:
                throw new DomainException($"Loại tài khoản '{kind}' không được hỗ trợ.");
        }
    }
}
