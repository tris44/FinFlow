namespace PersonalFinance.Domain.Exceptions;

/// <summary>
/// Ném ra khi một thao tác vi phạm quy tắc nghiệp vụ (ví dụ: rút quá số tiền được phép chi).
/// Tầng giao diện bắt ngoại lệ này và hiện thông báo cho người dùng.
/// </summary>
public class DomainException : AppException
{
    public DomainException(string message)
        : base(message)
    {
    }
}
