using System.Globalization;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Goals;

/// <summary>
/// Mục tiêu tiết kiệm: để dành một khoản tiền cho việc sắp tới (quỹ khẩn cấp, mua laptop, du lịch).
/// Số đã để dành được theo dõi riêng, không trừ vào tài khoản, giống cách phân bổ tiền cho mục tiêu
/// của các ứng dụng đã khảo sát: tiền vẫn nằm trong tài khoản, chỉ được "đánh dấu" là dành cho mục tiêu.
/// </summary>
public class SavingsGoal : IEntity
{
    private static readonly CultureInfo VietnameseNumbers = CultureInfo.GetCultureInfo("vi-VN");

    public SavingsGoal(Guid id, string name, decimal targetAmount, DateOnly? targetDate, decimal savedAmount, DateOnly createdOn)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã mục tiêu không hợp lệ.");
        }

        if (savedAmount < 0m)
        {
            throw new DomainException("Số tiền đã để dành không được âm.");
        }

        Id = id;
        Name = EnsureValidName(name);
        TargetAmount = EnsureValidTarget(targetAmount);
        TargetDate = targetDate;
        SavedAmount = savedAmount;
        CreatedOn = createdOn;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public decimal TargetAmount { get; private set; }

    /// <summary>Hạn hoàn thành; null nghĩa là không đặt hạn.</summary>
    public DateOnly? TargetDate { get; private set; }

    /// <summary>Số tiền đã để dành. Bên ngoài chỉ đọc; muốn đổi phải qua <see cref="Contribute"/>/<see cref="Withdraw"/>.</summary>
    public decimal SavedAmount { get; private set; }

    public DateOnly CreatedOn { get; }

    public decimal RemainingAmount => Math.Max(0m, TargetAmount - SavedAmount);

    /// <summary>Tiến độ từ 0 đến 1 (đủ hoặc vượt mục tiêu thì là 1).</summary>
    public decimal Progress => Math.Min(1m, SavedAmount / TargetAmount);

    public bool IsReached => SavedAmount >= TargetAmount;

    public GoalStatus StatusOn(DateOnly today)
    {
        if (IsReached)
        {
            return GoalStatus.Reached;
        }

        return TargetDate is { } due && due < today ? GoalStatus.Overdue : GoalStatus.InProgress;
    }

    /// <summary>
    /// Cần để dành bao nhiêu mỗi tháng để kịp hạn: phần còn thiếu chia cho số tháng còn lại
    /// (tính cả tháng hiện tại, ít nhất 1 tháng). Không đặt hạn hoặc đã đủ thì trả về null.
    /// </summary>
    public decimal? MonthlyNeeded(DateOnly today)
    {
        if (IsReached || TargetDate is not { } due)
        {
            return null;
        }

        int months = ((due.Year - today.Year) * 12) + due.Month - today.Month + 1;
        return decimal.Round(RemainingAmount / Math.Max(1, months), 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Góp thêm tiền vào mục tiêu.</summary>
    public void Contribute(decimal amount)
    {
        EnsurePositive(amount);
        SavedAmount += amount;
    }

    /// <summary>Rút bớt tiền khỏi mục tiêu. Quy tắc: không rút quá số đã để dành.</summary>
    public void Withdraw(decimal amount)
    {
        EnsurePositive(amount);
        if (amount > SavedAmount)
        {
            throw new DomainException(string.Create(
                VietnameseNumbers, $"Mục tiêu '{Name}' mới để dành {SavedAmount:N0}, không rút được {amount:N0}."));
        }

        SavedAmount -= amount;
    }

    public void Update(string name, decimal targetAmount, DateOnly? targetDate)
    {
        Name = EnsureValidName(name);
        TargetAmount = EnsureValidTarget(targetAmount);
        TargetDate = targetDate;
    }

    private static string EnsureValidName(string name)
    {
        string value = (name ?? string.Empty).Trim();
        if (value.Length == 0 || value.Length > 100)
        {
            throw new DomainException("Tên mục tiêu dài 1–100 ký tự.");
        }

        return value;
    }

    private static decimal EnsureValidTarget(decimal targetAmount)
    {
        if (targetAmount <= 0m)
        {
            throw new DomainException("Số tiền cần để dành phải lớn hơn 0.");
        }

        return targetAmount;
    }

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new DomainException("Số tiền phải lớn hơn 0.");
        }
    }
}
