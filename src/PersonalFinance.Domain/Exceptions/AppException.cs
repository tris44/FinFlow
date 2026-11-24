namespace PersonalFinance.Domain.Exceptions;

/// <summary>
/// Gốc của mọi ngoại lệ do chương trình chủ động ném ra. Tầng giao diện chỉ cần bắt lớp này
/// để hiện thông báo; ngoại lệ không thuộc cây này là lỗi ngoài dự kiến.
/// Cây ngoại lệ:
///   AppException
///   ├── DomainException            vi phạm quy tắc nghiệp vụ
///   │   └── EntityNotFoundException  không tìm thấy đối tượng theo mã
///   ├── PermissionDeniedException  không có quyền / chưa đăng nhập
///   ├── RepositoryException        không đọc/ghi được dữ liệu
///   └── AppConfigException         file cấu hình sai (tầng Infrastructure)
/// </summary>
public abstract class AppException : Exception
{
    protected AppException(string message)
        : base(message)
    {
    }

    protected AppException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
