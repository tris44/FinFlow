using PersonalFinance.Domain.Bills.States;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Bills;

/// <summary>
/// Hóa đơn định kỳ cho một kỳ, ví dụ "Tiền điện tháng 11". Trả xong kỳ này thì sinh hóa đơn kỳ sau.
/// Trạng thái được giao cho đối tượng <see cref="BillState"/> (mẫu State).
/// </summary>
public class Bill : IEntity
{
    public const int MaxNameLength = 100;

    private BillState _state;

    /// <summary>Tạo hóa đơn mới: luôn bắt đầu ở trạng thái Chờ thanh toán.</summary>
    public Bill(
        Guid id, string name, decimal amount, Category category, Account account, DateOnly dueDate, BillFrequency frequency)
        : this(id, name, amount, category, account, dueDate, frequency, BillStatus.Pending, null, null)
    {
    }

    /// <summary>Dựng lại hóa đơn đã lưu (kho dữ liệu dùng), kèm trạng thái và thông tin thanh toán.</summary>
    public Bill(
        Guid id,
        string name,
        decimal amount,
        Category category,
        Account account,
        DateOnly dueDate,
        BillFrequency frequency,
        BillStatus status,
        DateOnly? paidDate,
        Guid? paymentTransactionId)
    {
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(account);

        if (id == Guid.Empty)
        {
            throw new DomainException("Mã hóa đơn không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tên hóa đơn không được để trống.");
        }

        if (name.Trim().Length > MaxNameLength)
        {
            throw new DomainException($"Tên hóa đơn tối đa {MaxNameLength} ký tự.");
        }

        if (amount <= 0m)
        {
            throw new DomainException("Số tiền hóa đơn phải lớn hơn 0.");
        }

        if (category.Kind != CategoryKind.Expense)
        {
            throw new DomainException("Hóa đơn phải thuộc một danh mục chi.");
        }

        if (!Enum.IsDefined(frequency))
        {
            throw new DomainException("Chu kỳ hóa đơn không hợp lệ.");
        }

        // Dữ liệu thanh toán phải khớp trạng thái: chỉ hóa đơn Đã thanh toán mới có ngày trả.
        bool isPaid = status == BillStatus.Paid;
        if (isPaid != paidDate.HasValue || (!isPaid && paymentTransactionId.HasValue))
        {
            throw new DomainException("Thông tin thanh toán không khớp với trạng thái hóa đơn.");
        }

        Id = id;
        Name = name.Trim();
        Amount = amount;
        Category = category;
        Account = account;
        DueDate = dueDate;
        Frequency = frequency;
        PaidDate = paidDate;
        PaymentTransactionId = paymentTransactionId;
        _state = BillState.From(status);
    }

    public Guid Id { get; }

    public string Name { get; }

    public decimal Amount { get; }

    /// <summary>Danh mục chi ghi nhận khi trả, ví dụ "Nhà ở".</summary>
    public Category Category { get; }

    /// <summary>Tài khoản mặc định dùng để trả.</summary>
    public Account Account { get; }

    public DateOnly DueDate { get; }

    public BillFrequency Frequency { get; }

    public BillStatus Status => _state.Status;

    public DateOnly? PaidDate { get; private set; }

    /// <summary>Khoản chi đã sinh ra khi thanh toán (liên kết sang bảng giao dịch).</summary>
    public Guid? PaymentTransactionId { get; private set; }

    public bool CanPay => _state.CanPay;

    public bool CanCancel => _state.CanCancel;

    /// <summary>Ngày đến hạn của kỳ sau. AddMonths tự xử lý cuối tháng (31/01 + 1 tháng = 28 hoặc 29/02).</summary>
    public DateOnly NextDueDate => DueDate.AddMonths(Frequency switch
    {
        BillFrequency.Monthly => 1,
        BillFrequency.Quarterly => 3,
        _ => 12,
    });

    /// <summary>Cho thời gian trôi tới hôm nay; trả về true nếu trạng thái vừa thay đổi (Chờ → Quá hạn).</summary>
    public bool RefreshOverdue(DateOnly today)
    {
        BillState next = _state.CheckOverdue(DueDate, today);
        bool changed = !ReferenceEquals(next, _state);
        _state = next;
        return changed;
    }

    /// <summary>Kiểm tra trước khi trừ tiền: trạng thái hiện tại không cho trả thì ném lỗi, chưa thay đổi gì.</summary>
    public void EnsureCanPay()
    {
        _state.Pay();
    }

    /// <summary>Ghi nhận đã trả. Trạng thái tự quyết định có được chuyển không.</summary>
    public void MarkPaid(DateOnly paidOn, Guid paymentTransactionId)
    {
        if (paymentTransactionId == Guid.Empty)
        {
            throw new DomainException("Thiếu giao dịch thanh toán.");
        }

        _state = _state.Pay();
        PaidDate = paidOn;
        PaymentTransactionId = paymentTransactionId;
    }

    public void Cancel()
    {
        _state = _state.Cancel();
    }

    /// <summary>Sinh hóa đơn kỳ sau: cùng tên, số tiền, danh mục, tài khoản; hạn dời theo chu kỳ.</summary>
    public Bill CreateNext(Guid id)
    {
        return new Bill(id, Name, Amount, Category, Account, NextDueDate, Frequency);
    }
}
