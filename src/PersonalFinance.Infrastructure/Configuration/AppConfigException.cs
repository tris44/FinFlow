using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Infrastructure.Configuration;

/// <summary>Ném ra khi file cấu hình sai định dạng hoặc chứa giá trị không hợp lệ.</summary>
public sealed class AppConfigException : AppException
{
    public AppConfigException(string message)
        : base(message)
    {
    }

    public AppConfigException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
