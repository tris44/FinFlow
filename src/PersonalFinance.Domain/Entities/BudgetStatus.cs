namespace PersonalFinance.Domain.Entities;

/// <summary>Tình trạng của một ngân sách so với số đã chi.</summary>
public enum BudgetStatus
{
    /// <summary>Còn dưới ngưỡng cảnh báo.</summary>
    Ok,

    /// <summary>Đã chạm ngưỡng cảnh báo nhưng chưa vượt hạn mức.</summary>
    Warning,

    /// <summary>Đã chi vượt hạn mức.</summary>
    Exceeded,
}
