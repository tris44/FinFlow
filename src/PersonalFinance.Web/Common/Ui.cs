using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;
using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Các mảnh giao diện nhỏ dùng lại nhiều lần: biểu tượng, màu số tiền, biểu tượng theo danh mục.
/// Chỉ phục vụ hiển thị, không chứa quy tắc nghiệp vụ.
/// </summary>
public static class Ui
{
    /// <summary>
    /// Vẽ một biểu tượng từ tệp /img/icons.svg (gom sẵn các biểu tượng nét mảnh Lucide cần dùng).
    /// Ví dụ: @Ui.Icon("dashboard").
    /// </summary>
    public static IHtmlContent Icon(string name, string? css = null)
    {
        string cls = css is null ? "ic" : $"ic {css}";
        return new HtmlString(
            $"<svg class=\"{cls}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/img/icons.svg?v=5#{WebUtility.HtmlEncode(name)}\"></use></svg>");
    }

    /// <summary>Số tiền tách phần số và đơn vị, để phần đơn vị in nhỏ hơn ở các ô số liệu lớn.</summary>
    public static IHtmlContent Hero(decimal amount)
    {
        string number = amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
        return new HtmlString($"{WebUtility.HtmlEncode(number)}<span class=\"unit\">{WebUtility.HtmlEncode(Format.CurrencyCode)}</span>");
    }

    public static string KindCss(TransactionKind kind)
    {
        return kind switch
        {
            TransactionKind.Income => "income",
            TransactionKind.Expense => "expense",
            TransactionKind.AdjustUp or TransactionKind.AdjustDown => "adjust",
            _ => "transfer",
        };
    }

    public static string AmountCss(TransactionKind kind)
    {
        return kind switch
        {
            TransactionKind.Income => "text-income",
            TransactionKind.Expense => "text-expense",
            TransactionKind.AdjustUp or TransactionKind.AdjustDown => "text-secondary",
            _ => "text-transfer",
        };
    }

    public static string Sign(TransactionKind kind)
    {
        return kind switch
        {
            TransactionKind.Income => "+",
            TransactionKind.Expense or TransactionKind.AdjustDown => "−",
            TransactionKind.AdjustUp => "+",
            _ => string.Empty,
        };
    }

    /// <summary>Biểu tượng cho một giao dịch: chuyển khoản dùng mũi tên hai chiều, còn lại theo tên danh mục.</summary>
    public static string TransactionIcon(Transaction transaction)
    {
        return transaction.Kind switch
        {
            TransactionKind.Transfer => "sync_alt",
            TransactionKind.AdjustUp or TransactionKind.AdjustDown => "tune",
            _ => CategoryIcon(transaction.Category?.Name),
        };
    }

    /// <summary>Đoán biểu tượng theo tên danh mục (chỉ để trang trí; danh mục lạ dùng biểu tượng nhãn).</summary>
    public static string CategoryIcon(string? categoryName)
    {
        string name = (categoryName ?? string.Empty).ToLowerInvariant();
        (string Key, string Icon)[] map =
        [
            // Từ khoá cụ thể đứng trước từ khoá chung: "Tiền điện" (hạng mục Nhà ở) phải ra tia sét, không ra ngôi nhà.
            ("điện", "bolt"), ("nước", "water_drop"), ("internet", "wifi"), ("mạng", "wifi"), ("bảo hiểm", "verified_user"),
            ("ăn", "restaurant"), ("uống", "restaurant"), ("chợ", "restaurant"),
            ("đi lại", "directions_car"), ("xăng", "directions_car"), ("xe", "directions_car"),
            ("nhà", "home"),
            ("mua sắm", "shopping_bag"), ("giải trí", "sports_esports"), ("học", "school"),
            ("lương", "work"), ("thưởng", "redeem"), ("tiết kiệm", "savings"), ("đầu tư", "trending_up"),
            ("khác", "more_horiz"),
        ];
        foreach ((string key, string icon) in map)
        {
            if (name.Contains(key, StringComparison.Ordinal))
            {
                return icon;
            }
        }

        return "sell";
    }

    public static string AccountIcon(AccountKind kind)
    {
        return kind switch
        {
            AccountKind.Cash => "payments",
            AccountKind.Bank => "account_balance",
            AccountKind.Credit => "credit_card",
            AccountKind.EWallet => "wallet",
            _ => "account_balance_wallet",
        };
    }

    /// <summary>Lớp CSS của nhãn vai trò: chủ sổ, thành viên, người xem.</summary>
    public static string RoleCss(PersonalFinance.Domain.Security.UserRole role)
    {
        return role switch
        {
            PersonalFinance.Domain.Security.UserRole.Owner => "owner",
            PersonalFinance.Domain.Security.UserRole.Member => "member",
            _ => "viewer",
        };
    }

    /// <summary>Hai chữ cái đầu của tên (tên hiển thị hoặc tên đăng nhập), dùng làm ảnh đại diện.</summary>
    public static string Initials(string username)
    {
        string[] words = username.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length >= 2)
        {
            return string.Concat(words[0][0], words[^1][0]).ToUpperInvariant();
        }

        string trimmed = username.Trim();
        return trimmed.Length <= 2 ? trimmed.ToUpperInvariant() : trimmed[..2].ToUpperInvariant();
    }
}
