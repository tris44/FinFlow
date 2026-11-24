using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services.Alerts;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>Use case "Hóa đơn định kỳ": lập, thanh toán, hủy, xoá hóa đơn.</summary>
public class BillService
{
    private readonly IRepository<Bill> _bills;
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Category> _categories;
    private readonly IRepository<Transaction> _transactions;
    private readonly BudgetMonitor _budgetMonitor;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserSession _session;

    public BillService(
        IRepository<Bill> bills,
        IRepository<Account> accounts,
        IRepository<Category> categories,
        IRepository<Transaction> transactions,
        BudgetMonitor budgetMonitor,
        IClock clock,
        IUnitOfWork unitOfWork,
        UserSession session)
    {
        _bills = bills;
        _accounts = accounts;
        _categories = categories;
        _transactions = transactions;
        _budgetMonitor = budgetMonitor;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _session = session;
    }

    /// <summary>
    /// Mọi hóa đơn: quá hạn đứng đầu, rồi chờ thanh toán, rồi đã xong; trong mỗi nhóm xếp theo hạn.
    /// Trước khi trả về, cập nhật hóa đơn nào vừa quá hạn.
    /// </summary>
    public IReadOnlyList<Bill> GetAll()
    {
        IReadOnlyList<Bill> bills = _bills.GetAll();
        SaveNewlyOverdue(bills);

        return bills
            .OrderBy(bill => bill.Status switch
            {
                BillStatus.Overdue => 0,
                BillStatus.Pending => 1,
                BillStatus.Paid => 2,
                _ => 3,
            })
            .ThenBy(bill => bill.DueDate)
            .ToList();
    }

    /// <summary>Số hóa đơn đang quá hạn (hiện trên thanh trạng thái màn hình chính).</summary>
    public int CountOverdue()
    {
        return GetAll().Count(bill => bill.Status == BillStatus.Overdue);
    }

    public Bill Create(
        string name, decimal amount, Guid categoryId, Guid accountId, DateOnly dueDate, BillFrequency frequency)
    {
        _session.Require(Permission.ModifyData);
        Category category = _categories.Require(categoryId, "danh mục");
        Account account = _accounts.Require(accountId, "tài khoản");

        var bill = new Bill(Guid.NewGuid(), name, amount, category, account, dueDate, frequency);
        bill.RefreshOverdue(_clock.Today);
        _bills.Add(bill);
        return bill;
    }

    /// <summary>
    /// Thanh toán một hóa đơn. Bốn thay đổi cùng thành công hoặc cùng không xảy ra (một Unit of Work):
    /// thêm khoản chi, cập nhật số dư tài khoản, chuyển hóa đơn sang Đã thanh toán, tạo hóa đơn kỳ sau.
    /// </summary>
    /// <param name="accountId">Tài khoản dùng để trả; bỏ trống thì dùng tài khoản mặc định của hóa đơn.</param>
    public Transaction Pay(Guid billId, DateOnly paidOn, Guid? accountId = null)
    {
        _session.Require(Permission.ModifyData);
        _clock.EnsureNotInFuture(paidOn, "Ngày thanh toán");
        Bill bill = _bills.Require(billId, "hóa đơn");
        bill.RefreshOverdue(_clock.Today);

        // 1. Hỏi trạng thái trước: đã trả hoặc đã hủy thì dừng ở đây, chưa đụng tới tiền.
        bill.EnsureCanPay();

        Account account = _accounts.Require(accountId ?? bill.Account.Id, "tài khoản");
        Category category = _categories.Require(bill.Category.Id, "danh mục");
        Transaction payment = TransactionFactory.Create(
            TransactionKind.Expense,
            Guid.NewGuid(),
            paidOn,
            bill.Amount,
            account,
            category,
            note: $"Thanh toán hóa đơn: {bill.Name} (hạn {bill.DueDate:dd/MM/yyyy})");

        // 2. Trừ tiền: không đủ số dư thì ngoại lệ ném ra ở đây, hóa đơn vẫn giữ trạng thái cũ.
        payment.Apply();

        // 3. Chuyển trạng thái và sinh kỳ sau (chỉ trong bộ nhớ).
        bill.MarkPaid(paidOn, payment.Id);
        Bill next = bill.CreateNext(Guid.NewGuid());
        next.RefreshOverdue(_clock.Today);

        // 4. Lưu cả bốn thay đổi trong cùng một giao dịch CSDL.
        _unitOfWork.Execute(() =>
        {
            _transactions.Add(payment);
            _accounts.Update(account);
            _bills.Update(bill);
            _bills.Add(next);
        });

        // 5. Khoản chi mới có thể làm vượt ngân sách: báo cho Observer.
        _budgetMonitor.CheckAfter(payment);

        return payment;
    }

    /// <summary>Hủy hóa đơn: ngừng theo dõi, không tạo kỳ sau.</summary>
    public void Cancel(Guid billId)
    {
        _session.Require(Permission.ModifyData);
        Bill bill = _bills.Require(billId, "hóa đơn");
        bill.RefreshOverdue(_clock.Today);
        bill.Cancel();
        _bills.Update(bill);
    }

    /// <summary>Quy tắc: hóa đơn đã thanh toán là lịch sử gắn với một khoản chi, không được xoá.</summary>
    public void Delete(Guid billId)
    {
        _session.Require(Permission.ModifyData);
        Bill bill = _bills.Require(billId, "hóa đơn");

        if (bill.Status == BillStatus.Paid)
        {
            throw new DomainException($"Không thể xoá hóa đơn '{bill.Name}' vì đã thanh toán.");
        }

        _bills.Remove(billId);
    }

    /// <summary>
    /// Chuyển Chờ → Quá hạn là do thời gian, không phải do người dùng sửa dữ liệu,
    /// nên không kiểm tra quyền: người chỉ xem cũng thấy đúng trạng thái.
    /// </summary>
    private void SaveNewlyOverdue(IReadOnlyList<Bill> bills)
    {
        List<Bill> changed = bills.Where(bill => bill.RefreshOverdue(_clock.Today)).ToList();
        if (changed.Count == 0)
        {
            return;
        }

        _unitOfWork.Execute(() =>
        {
            foreach (Bill bill in changed)
            {
                _bills.Update(bill);
            }
        });
    }
}
