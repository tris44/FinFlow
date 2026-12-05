using System.Globalization;
using PersonalFinance.Domain.Bills;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Rules;

namespace PersonalFinance.Services.Auditing;

/// <summary>Cách mô tả ngắn từng loại đối tượng khi ghi nhật ký.</summary>
public static class AuditDescriptions
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string Account(Account account)
    {
        return $"{account.Name}, số dư {Money(account.Balance)}";
    }

    public static string Category(Category category)
    {
        return $"{category.Name} ({(category.Kind == CategoryKind.Income ? "thu" : "chi")})";
    }

    public static string Transaction(Transaction transaction)
    {
        string kind = transaction.Kind switch
        {
            TransactionKind.Income => "Thu",
            TransactionKind.Expense => "Chi",
            TransactionKind.AdjustUp => "Điều chỉnh tăng",
            TransactionKind.AdjustDown => "Điều chỉnh giảm",
            _ => "Chuyển khoản",
        };
        return $"{kind} {Money(transaction.Amount)} ngày {transaction.Date:dd/MM/yyyy}, {transaction.MainAccount.Name}";
    }

    public static string Budget(Budget budget)
    {
        return $"{budget.Category.Name} tháng {budget.Month}/{budget.Year}, hạn mức {Money(budget.Limit)}";
    }

    public static string Holding(Holding holding)
    {
        return $"{holding.Asset.Symbol}, số lượng {holding.Quantity.ToString("N4", Vietnamese)}";
    }

    public static string Trade(Trade trade)
    {
        string side = trade.Side == TradeSide.Buy ? "Mua" : "Bán";
        return $"{side} {trade.Quantity.ToString("N4", Vietnamese)} {trade.Holding.Asset.Symbol} giá {Money(trade.UnitPrice)}";
    }

    public static string Bill(Bill bill)
    {
        string status = bill.Status switch
        {
            BillStatus.Pending => "chờ thanh toán",
            BillStatus.Overdue => "quá hạn",
            BillStatus.Paid => "đã thanh toán",
            _ => "đã hủy",
        };
        return $"{bill.Name} hạn {bill.DueDate:dd/MM/yyyy}, {status}";
    }

    public static string Goal(SavingsGoal goal)
    {
        return $"{goal.Name}, đã để dành {Money(goal.SavedAmount)}/{Money(goal.TargetAmount)}";
    }

    public static string Rule(CategoryRule rule)
    {
        return $"\"{rule.Keyword}\" → {rule.Category.Name}";
    }

    public static string Money(decimal amount)
    {
        return amount.ToString("N0", Vietnamese);
    }
}
