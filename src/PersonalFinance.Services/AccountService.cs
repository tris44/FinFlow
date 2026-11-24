using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case "Quản lý tài khoản": tạo, đổi tên, xoá, liệt kê.</summary>
public class AccountService
{
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Trade> _trades;
    private readonly IRepository<Bill> _bills;
    private readonly UserSession _session;

    public AccountService(
        IRepository<Account> accounts,
        IRepository<Transaction> transactions,
        IRepository<Trade> trades,
        IRepository<Bill> bills,
        UserSession session)
    {
        _accounts = accounts;
        _transactions = transactions;
        _trades = trades;
        _bills = bills;
        _session = session;
    }

    public IReadOnlyList<Account> GetAll()
    {
        return _accounts.GetAll();
    }

    public Account Create(
        AccountKind kind, string name, decimal openingBalance, string? bankName = null, decimal? creditLimit = null)
    {
        _session.Require(Permission.ModifyData);
        Account account = AccountFactory.Create(kind, Guid.NewGuid(), name, openingBalance, bankName, creditLimit);
        _accounts.Add(account);
        return account;
    }

    public void Rename(Guid accountId, string newName)
    {
        _session.Require(Permission.ModifyData);
        Account account = _accounts.Require(accountId, "tài khoản");
        account.Rename(newName);
        _accounts.Update(account);
    }

    /// <summary>Quy tắc: không xoá tài khoản đã có giao dịch, lệnh đầu tư hoặc hóa đơn, để lịch sử không bị mất gốc.</summary>
    public void Delete(Guid accountId)
    {
        _session.Require(Permission.ModifyData);
        Account account = _accounts.Require(accountId, "tài khoản");

        foreach (Transaction transaction in _transactions.GetAll())
        {
            foreach (Account affected in transaction.AffectedAccounts)
            {
                if (affected.Id == accountId)
                {
                    throw new DomainException($"Không thể xoá tài khoản '{account.Name}' vì đã có giao dịch.");
                }
            }
        }

        foreach (Trade trade in _trades.GetAll())
        {
            if (trade.Account.Id == accountId)
            {
                throw new DomainException($"Không thể xoá tài khoản '{account.Name}' vì đã có lệnh đầu tư.");
            }
        }

        foreach (Bill bill in _bills.GetAll())
        {
            if (bill.Account.Id == accountId)
            {
                throw new DomainException($"Không thể xoá tài khoản '{account.Name}' vì đang có hóa đơn định kỳ.");
            }
        }

        _accounts.Remove(accountId);
    }
}
