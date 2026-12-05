namespace PersonalFinance.Domain.Goals;

public enum GoalStatus
{
    /// <summary>Chưa đủ tiền, còn trong hạn (hoặc không đặt hạn).</summary>
    InProgress,

    /// <summary>Đã để dành đủ số tiền cần.</summary>
    Reached,

    /// <summary>Đã qua hạn mà chưa đủ tiền.</summary>
    Overdue,
}
