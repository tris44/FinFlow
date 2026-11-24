using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Tests.Fakes;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Bills;

/// <summary>Use case "Thanh toán hóa đơn": khoản chi, số dư, trạng thái và kỳ sau phải khớp nhau.</summary>
public class BillServiceTests
{
    private static readonly DateOnly Today = ServiceTestContext.Today;

    private readonly ServiceTestContext _context = new();
    private readonly Account _bank;
    private readonly Category _housing;

    public BillServiceTests()
    {
        _bank = _context.AccountService.Create(AccountKind.Bank, "Lương", 1_000_000m, bankName: "VCB");
        _housing = _context.CategoryService.Create("Nhà ở", CategoryKind.Expense);
    }

    private Bill CreateBill(decimal amount = 300_000m, DateOnly? due = null)
    {
        return _context.BillService.Create("Tiền điện", amount, _housing.Id, _bank.Id, due ?? Today, BillFrequency.Monthly);
    }

    [Fact]
    public void Pay_RecordsExpense_UpdatesBalance_MarksPaid_AndCreatesNextPeriod()
    {
        Bill bill = CreateBill();

        Transaction payment = _context.BillService.Pay(bill.Id, Today);

        Assert.Equal(700_000m, _bank.Balance);
        Assert.Equal(300_000m, payment.ExpenseAmount);
        Assert.Equal(_housing.Id, payment.Category?.Id);
        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Equal(payment.Id, bill.PaymentTransactionId);

        Bill next = Assert.Single(_context.Bills.GetAll(), b => b.Status == BillStatus.Pending);
        Assert.Equal(Today.AddMonths(1), next.DueDate);
    }

    [Fact]
    public void Pay_NotEnoughMoney_ChangesNothing()
    {
        Bill bill = CreateBill(amount: 5_000_000m);

        Assert.Throws<DomainException>(() => _context.BillService.Pay(bill.Id, Today));

        Assert.Equal(1_000_000m, _bank.Balance);
        Assert.Equal(BillStatus.Pending, bill.Status);
        Assert.Single(_context.Bills.GetAll());
        Assert.Empty(_context.Transactions.GetAll());
    }

    [Fact]
    public void Pay_Twice_SecondTimeIsRejected_AndMoneyIsTakenOnce()
    {
        Bill bill = CreateBill();
        _context.BillService.Pay(bill.Id, Today);

        Assert.Throws<DomainException>(() => _context.BillService.Pay(bill.Id, Today));

        Assert.Equal(700_000m, _bank.Balance);
        Assert.Single(_context.Transactions.GetAll());
    }

    [Fact]
    public void Pay_CancelledBill_IsRejected()
    {
        Bill bill = CreateBill();
        _context.BillService.Cancel(bill.Id);

        Assert.Throws<DomainException>(() => _context.BillService.Pay(bill.Id, Today));
        Assert.Equal(1_000_000m, _bank.Balance);
    }

    [Fact]
    public void Pay_FutureDate_IsRejected()
    {
        Bill bill = CreateBill();

        Assert.Throws<DomainException>(() => _context.BillService.Pay(bill.Id, Today.AddDays(1)));
    }

    [Fact]
    public void Pay_FromAnotherAccount_UsesThatAccount()
    {
        Account wallet = _context.AccountService.Create(AccountKind.Cash, "Ví", 500_000m);
        Bill bill = CreateBill();

        _context.BillService.Pay(bill.Id, Today, wallet.Id);

        Assert.Equal(200_000m, wallet.Balance);
        Assert.Equal(1_000_000m, _bank.Balance);
    }

    [Fact]
    public void GetAll_MarksPastDueBillsAsOverdue_AndListsThemFirst()
    {
        Bill future = CreateBill(due: Today.AddDays(10));
        Bill late = CreateBill(due: Today.AddDays(-3));

        IReadOnlyList<Bill> bills = _context.BillService.GetAll();

        Assert.Equal(late.Id, bills[0].Id);
        Assert.Equal(BillStatus.Overdue, bills[0].Status);
        Assert.Equal(BillStatus.Pending, future.Status);
        Assert.Equal(1, _context.BillService.CountOverdue());
    }

    [Fact]
    public void Delete_PaidBill_IsRejected()
    {
        Bill bill = CreateBill();
        _context.BillService.Pay(bill.Id, Today);

        Assert.Throws<DomainException>(() => _context.BillService.Delete(bill.Id));
    }

    [Fact]
    public void DeletePaymentTransaction_IsRejected_SoBillStaysConsistent()
    {
        Bill bill = CreateBill();
        Transaction payment = _context.BillService.Pay(bill.Id, Today);

        Assert.Throws<DomainException>(() => _context.TransactionService.Delete(payment.Id));
        Assert.Equal(700_000m, _bank.Balance);
    }

    [Fact]
    public void DeleteAccountOrCategory_UsedByBill_IsRejected()
    {
        CreateBill();

        Assert.Throws<DomainException>(() => _context.AccountService.Delete(_bank.Id));
        Assert.Throws<DomainException>(() => _context.CategoryService.Delete(_housing.Id));
    }

    [Fact]
    public void Pay_DatabaseFailsMidway_NothingIsSaved()
    {
        // Unit of Work giả lập CSDL hỏng khi lưu: cả 4 thay đổi phải cùng không được lưu.
        var context = new ServiceTestContext(new FailingUnitOfWork());
        Account bank = context.AccountService.Create(AccountKind.Bank, "Lương", 1_000_000m, bankName: "VCB");
        Category housing = context.CategoryService.Create("Nhà ở", CategoryKind.Expense);
        Bill bill = context.BillService.Create("Điện", 300_000m, housing.Id, bank.Id, Today, BillFrequency.Monthly);

        Assert.Throws<RepositoryException>(() => context.BillService.Pay(bill.Id, Today));

        Assert.Empty(context.Transactions.GetAll());
        Assert.Single(context.Bills.GetAll());
    }
}
