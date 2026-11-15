using System.Globalization;
using PersonalFinance.Domain.Entities;

namespace PersonalFinance.WinForms.Common;

/// <summary>Đổi dữ liệu nghiệp vụ thành chữ tiếng Việt để hiển thị. Chỉ tầng giao diện dùng.</summary>
internal static class DisplayText
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string CurrencyCode { get; set; } = "VND";

    public static string Money(decimal amount)
    {
        return $"{amount.ToString("N0", Vietnamese)} {CurrencyCode}";
    }

    public static string Date(DateOnly date)
    {
        return date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    public static string Of(AccountKind kind)
    {
        return kind switch
        {
            AccountKind.Cash => "Tiền mặt",
            AccountKind.Bank => "Ngân hàng",
            AccountKind.Credit => "Thẻ tín dụng",
            AccountKind.EWallet => "Ví điện tử",
            _ => kind.ToString(),
        };
    }

    public static string Of(CategoryKind kind)
    {
        return kind == CategoryKind.Income ? "Thu" : "Chi";
    }

    public static string Of(TransactionKind kind)
    {
        return kind switch
        {
            TransactionKind.Income => "Thu",
            TransactionKind.Expense => "Chi",
            TransactionKind.Transfer => "Chuyển khoản",
            _ => kind.ToString(),
        };
    }

    public static string Of(BudgetStatus status)
    {
        return status switch
        {
            BudgetStatus.Ok => "Trong hạn mức",
            BudgetStatus.Warning => "Sắp hết",
            BudgetStatus.Exceeded => "Đã vượt",
            _ => status.ToString(),
        };
    }
}
