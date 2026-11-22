using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Repositories;

/// <summary>
/// Kho báo lỗi bằng ngoại lệ này khi không đọc/ghi được dữ liệu (file hỏng, không có quyền ghi...).
/// Đặt ở Domain để tầng giao diện bắt được mà không cần biết tới Infrastructure.
/// </summary>
public class RepositoryException : AppException
{
    public RepositoryException(string message)
        : base(message)
    {
    }

    public RepositoryException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
