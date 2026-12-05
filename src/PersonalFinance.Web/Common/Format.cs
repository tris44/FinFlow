using System.Globalization;
using PersonalFinance.Domain.Auditing;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Investments;

namespace PersonalFinance.Web.Common;

/// <summary>Đổi dữ liệu nghiệp vụ thành chữ tiếng Việt để hiển thị. Chỉ tầng giao diện dùng.</summary>
public static class Format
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

    /// <summary>Tên ngày kiểu sổ thu chi: "Hôm nay", "Hôm qua", hoặc "Thứ Ba, 01/12/2026".</summary>
    public static string DayHeading(DateOnly date, DateOnly today)
    {
        int ago = today.DayNumber - date.DayNumber;
        if (ago == 0)
        {
            return $"Hôm nay, {Date(date)}";
        }

        if (ago == 1)
        {
            return $"Hôm qua, {Date(date)}";
        }

        string weekday = date.DayOfWeek switch
        {
            DayOfWeek.Monday => "Thứ Hai",
            DayOfWeek.Tuesday => "Thứ Ba",
            DayOfWeek.Wednesday => "Thứ Tư",
            DayOfWeek.Thursday => "Thứ Năm",
            DayOfWeek.Friday => "Thứ Sáu",
            DayOfWeek.Saturday => "Thứ Bảy",
            _ => "Chủ nhật",
        };
        return $"{weekday}, {Date(date)}";
    }

    /// <summary>Số tiền rút gọn cho trục biểu đồ: 1,5 tr; 800 N; 2 tỷ.</summary>
    public static string Short(decimal amount)
    {
        decimal abs = Math.Abs(amount);
        return abs switch
        {
            >= 1_000_000_000m => (amount / 1_000_000_000m).ToString("0.#", Vietnamese) + " tỷ",
            >= 1_000_000m => (amount / 1_000_000m).ToString("0.#", Vietnamese) + " tr",
            >= 1_000m => (amount / 1_000m).ToString("0", Vietnamese) + " N",
            _ => amount.ToString("0", Vietnamese),
        };
    }

    /// <summary>Số lượng tài sản: tối đa 2 chữ số lẻ, không in số 0 thừa.</summary>
    public static string Quantity(decimal quantity)
    {
        return quantity.ToString("#,0.##", Vietnamese);
    }

    public static string Percent(decimal ratio)
    {
        return ratio.ToString("P1", Vietnamese);
    }

    public static string Of(AssetKind kind)
    {
        return kind switch
        {
            AssetKind.Stock => "Cổ phiếu",
            AssetKind.Fund => "Chứng chỉ quỹ",
            AssetKind.Gold => "Vàng",
            _ => kind.ToString(),
        };
    }

    public static string Of(TradeSide side)
    {
        return side == TradeSide.Buy ? "Mua" : "Bán";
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
            TransactionKind.AdjustUp => "Điều chỉnh tăng",
            TransactionKind.AdjustDown => "Điều chỉnh giảm",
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

    public static string Of(BillStatus status)
    {
        return status switch
        {
            BillStatus.Pending => "Chờ thanh toán",
            BillStatus.Overdue => "Quá hạn",
            BillStatus.Paid => "Đã thanh toán",
            BillStatus.Cancelled => "Đã hủy",
            _ => status.ToString(),
        };
    }

    public static string Of(BillFrequency frequency)
    {
        return frequency switch
        {
            BillFrequency.Monthly => "Hằng tháng",
            BillFrequency.Quarterly => "Hằng quý",
            BillFrequency.Yearly => "Hằng năm",
            _ => frequency.ToString(),
        };
    }

    public static string Of(AuditAction action)
    {
        return action switch
        {
            AuditAction.Add => "Thêm",
            AuditAction.Update => "Sửa",
            AuditAction.Remove => "Xoá",
            _ => action.ToString(),
        };
    }
}
