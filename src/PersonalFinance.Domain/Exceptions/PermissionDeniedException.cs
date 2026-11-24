namespace PersonalFinance.Domain.Exceptions;

/// <summary>Ném ra khi người dùng hiện tại không có quyền thực hiện thao tác (hoặc chưa đăng nhập).</summary>
public class PermissionDeniedException : AppException
{
    public PermissionDeniedException(string message)
        : base(message)
    {
    }
}
