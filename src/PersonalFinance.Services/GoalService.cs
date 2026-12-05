using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services;

/// <summary>
/// Use case về mục tiêu tiết kiệm: lập, sửa, xoá, góp thêm, rút bớt.
/// Quy tắc nằm trong <see cref="SavingsGoal"/>; lớp này kiểm tra quyền, hạn hoàn thành và tên trùng.
/// </summary>
public class GoalService
{
    private readonly IRepository<SavingsGoal> _goals;
    private readonly IClock _clock;
    private readonly UserSession _session;

    public GoalService(IRepository<SavingsGoal> goals, IClock clock, UserSession session)
    {
        _goals = goals;
        _clock = clock;
        _session = session;
    }

    /// <summary>Đang thực hiện và quá hạn lên trước, đã đạt xuống cuối; trong mỗi nhóm hạn gần lên trước.</summary>
    public IReadOnlyList<SavingsGoal> GetAll()
    {
        DateOnly today = _clock.Today;
        return _goals.GetAll()
            .OrderBy(goal => goal.StatusOn(today) == GoalStatus.Reached)
            .ThenBy(goal => goal.TargetDate ?? DateOnly.MaxValue)
            .ThenBy(goal => goal.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public SavingsGoal Create(string name, decimal targetAmount, DateOnly? targetDate, decimal initialAmount = 0m)
    {
        _session.Require(Permission.ModifyData);
        EnsureDateNotPast(targetDate);
        EnsureUniqueName(name, null);

        var goal = new SavingsGoal(Guid.NewGuid(), name, targetAmount, targetDate, 0m, _clock.Today);
        if (initialAmount > 0m)
        {
            goal.Contribute(initialAmount);
        }
        else if (initialAmount < 0m)
        {
            throw new DomainException("Số tiền đã có sẵn không được âm.");
        }

        _goals.Add(goal);
        return goal;
    }

    public void Update(Guid goalId, string name, decimal targetAmount, DateOnly? targetDate)
    {
        _session.Require(Permission.ModifyData);
        SavingsGoal goal = _goals.Require(goalId, "mục tiêu");
        if (targetDate != goal.TargetDate)
        {
            EnsureDateNotPast(targetDate);
        }

        EnsureUniqueName(name, goalId);
        goal.Update(name, targetAmount, targetDate);
        _goals.Update(goal);
    }

    public void Contribute(Guid goalId, decimal amount)
    {
        _session.Require(Permission.ModifyData);
        SavingsGoal goal = _goals.Require(goalId, "mục tiêu");
        goal.Contribute(amount);
        _goals.Update(goal);
    }

    public void Withdraw(Guid goalId, decimal amount)
    {
        _session.Require(Permission.ModifyData);
        SavingsGoal goal = _goals.Require(goalId, "mục tiêu");
        goal.Withdraw(amount);
        _goals.Update(goal);
    }

    public void Delete(Guid goalId)
    {
        _session.Require(Permission.ModifyData);
        _goals.Require(goalId, "mục tiêu");
        _goals.Remove(goalId);
    }

    private void EnsureDateNotPast(DateOnly? targetDate)
    {
        if (targetDate is { } date && date < _clock.Today)
        {
            throw new DomainException("Hạn hoàn thành phải từ hôm nay trở đi.");
        }
    }

    private void EnsureUniqueName(string name, Guid? exceptId)
    {
        string value = (name ?? string.Empty).Trim();
        bool taken = _goals.GetAll().Any(goal =>
            goal.Id != exceptId && string.Equals(goal.Name, value, StringComparison.CurrentCultureIgnoreCase));
        if (taken)
        {
            throw new DomainException($"Đã có mục tiêu tên '{value}'.");
        }
    }
}
