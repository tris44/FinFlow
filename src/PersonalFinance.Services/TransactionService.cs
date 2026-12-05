using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Domain.Security;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case "Ghi thu / chi / chuyển khoản" và xoá giao dịch.</summary>
public class TransactionService
{
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Transaction> _transactions;
    private readonly IRepository<Bill> _bills;
    private readonly BudgetMonitor _budgetMonitor;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserSession _session;

    public TransactionService(
        IRepository<Account> accounts,
        IRepository<Category> categories,
        IRepository<Transaction> transactions,
        IRepository<Bill> bills,
        BudgetMonitor budgetMonitor,
        IClock clock,
        IUnitOfWork unitOfWork,
        UserSession session)
    {
        _accounts = accounts;
        _categories = categories;
        _transactions = transactions;
        _bills = bills;
        _budgetMonitor = budgetMonitor;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _session = session;
    }

    /// <summary>Mọi giao dịch, mới nhất đứng trước.</summary>
    public IReadOnlyList<Transaction> GetAll()
    {
        return _transactions.GetAll().OrderByDescending(transaction => transaction.Date).ToList();
    }

    /// <summary>Tìm kiếm, lọc giao dịch theo nhiều tiêu chí; mới nhất đứng trước.</summary>
    public IReadOnlyList<Transaction> Search(TransactionFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.From is DateOnly from && filter.To is DateOnly to && from > to)
        {
            throw new DomainException("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        }

        return _transactions.GetAll()
            .Where(filter.Matches)
            .OrderByDescending(transaction => transaction.Date)
            .ToList();
    }

    public Transaction AddIncome(DateOnly date, decimal amount, Guid accountId, Guid categoryId, string? note = null)
    {
        _session.Require(Permission.ModifyData);
        _clock.EnsureNotInFuture(date, "Ngày giao dịch");
        Account account = _accounts.Require(accountId, "tài khoản");
        Category category = _categories.Require(categoryId, "danh mục");

        return Record(TransactionFactory.Create(
            TransactionKind.Income, Guid.NewGuid(), date, amount, account, category, note: note));
    }

    public Transaction AddExpense(DateOnly date, decimal amount, Guid accountId, Guid categoryId, string? note = null)
    {
        _session.Require(Permission.ModifyData);
        _clock.EnsureNotInFuture(date, "Ngày giao dịch");
        Account account = _accounts.Require(accountId, "tài khoản");
        Category category = _categories.Require(categoryId, "danh mục");

        return Record(TransactionFactory.Create(
            TransactionKind.Expense, Guid.NewGuid(), date, amount, account, category, note: note));
    }

    public Transaction AddTransfer(
        DateOnly date, decimal amount, Guid fromAccountId, Guid toAccountId, string? note = null)
    {
        _session.Require(Permission.ModifyData);
        _clock.EnsureNotInFuture(date, "Ngày giao dịch");
        Account from = _accounts.Require(fromAccountId, "tài khoản nguồn");
        Account to = _accounts.Require(toAccountId, "tài khoản đích");

        return Record(TransactionFactory.Create(
            TransactionKind.Transfer, Guid.NewGuid(), date, amount, from, toAccount: to, note: note));
    }

    /// <summary>
    /// Điều chỉnh số dư: người dùng nhập số dư thực tế, hệ thống ghi phần chênh lệch thành một
    /// <see cref="BalanceAdjustment"/>. Khoản này không có hạng mục và không tính vào tổng thu, tổng chi.
    /// </summary>
    public Transaction AdjustBalance(Guid accountId, decimal actualBalance, DateOnly date, string? note = null)
    {
        _session.Require(Permission.ModifyData);
        _clock.EnsureNotInFuture(date, "Ngày điều chỉnh");
        Account account = _accounts.Require(accountId, "tài khoản");

        decimal difference = actualBalance - account.Balance;
        if (difference == 0m)
        {
            throw new DomainException($"Số dư của '{account.Name}' đã khớp với số bạn nhập, không cần điều chỉnh.");
        }

        return Record(TransactionFactory.Create(
            difference > 0m ? TransactionKind.AdjustUp : TransactionKind.AdjustDown,
            Guid.NewGuid(), date, Math.Abs(difference), account,
            note: string.IsNullOrWhiteSpace(note) ? "Điều chỉnh cho khớp số dư thực tế" : note));
    }

    /// <summary>Xoá giao dịch: hoàn tác tác động lên số dư rồi mới xoá khỏi kho.</summary>
    public void Delete(Guid transactionId)
    {
        _session.Require(Permission.ModifyData);
        Transaction transaction = _transactions.Require(transactionId, "giao dịch");

        // Quy tắc: khoản chi sinh ra từ thanh toán hóa đơn không xoá riêng được, kẻo hóa đơn
        // báo "Đã thanh toán" mà không còn khoản chi nào.
        Bill? paidBill = _bills.GetAll().FirstOrDefault(bill => bill.PaymentTransactionId == transactionId);
        if (paidBill is not null)
        {
            throw new DomainException($"Giao dịch này là khoản thanh toán hóa đơn '{paidBill.Name}', không xoá được.");
        }

        transaction.Revert();

        // Xoá giao dịch và lưu số dư hoàn lại phải cùng thành công hoặc cùng không xảy ra.
        _unitOfWork.Execute(() =>
        {
            _transactions.Remove(transactionId);
            SaveAffectedAccounts(transaction);
        });
    }

    /// <summary>
    /// Các bước chung cho mọi loại giao dịch. Nhờ đa hình, phương thức này không cần biết
    /// đang xử lý khoản thu, khoản chi hay chuyển khoản.
    /// </summary>
    private Transaction Record(Transaction transaction)
    {
        // 1. Thực hiện: nếu vi phạm quy tắc (không đủ tiền...) thì ngoại lệ ném ra ở đây, chưa có gì được lưu.
        transaction.Apply();

        // 2. Lưu giao dịch và số dư mới trong CÙNG MỘT giao dịch CSDL:
        //    nếu lưu số dư hỏng giữa chừng thì giao dịch vừa thêm cũng bị huỷ (rollback).
        _unitOfWork.Execute(() =>
        {
            _transactions.Add(transaction);
            SaveAffectedAccounts(transaction);
        });

        // 3. Chỉ khi đã lưu thành công mới báo cho bộ theo dõi ngân sách.
        _budgetMonitor.CheckAfter(transaction);

        return transaction;
    }

    private void SaveAffectedAccounts(Transaction transaction)
    {
        foreach (Account account in transaction.AffectedAccounts)
        {
            _accounts.Update(account);
        }
    }
}
