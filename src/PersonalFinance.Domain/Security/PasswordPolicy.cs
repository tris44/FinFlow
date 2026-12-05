using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Security;

/// <summary>Quy tắc mật khẩu: 8–100 ký tự, có ít nhất một chữ cái và một chữ số.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;

    public const int MaxLength = 100;

    public static void Validate(string? password)
    {
        string value = password ?? string.Empty;
        if (value.Length < MinLength || value.Length > MaxLength)
        {
            throw new DomainException($"Mật khẩu dài {MinLength}–{MaxLength} ký tự.");
        }

        if (!value.Any(char.IsLetter) || !value.Any(char.IsDigit))
        {
            throw new DomainException("Mật khẩu phải có cả chữ cái và chữ số.");
        }
    }
}
