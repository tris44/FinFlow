using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Goals;
using PersonalFinance.Tests.Services;

namespace PersonalFinance.Tests.Goals;

public class SavingsGoalTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);

    private static SavingsGoal Goal(decimal target, decimal saved, DateOnly? due = null)
    {
        return new SavingsGoal(Guid.NewGuid(), "Quỹ khẩn cấp", target, due, saved, new DateOnly(2026, 1, 1));
    }

    [Fact]
    public void Progress_And_Remaining_FollowSavedAmount()
    {
        SavingsGoal goal = Goal(10_000_000m, 2_500_000m);

        Assert.Equal(0.25m, goal.Progress);
        Assert.Equal(7_500_000m, goal.RemainingAmount);
        Assert.False(goal.IsReached);
    }

    [Fact]
    public void SavingMoreThanTarget_CapsProgressAtOne_AndIsReached()
    {
        SavingsGoal goal = Goal(1_000_000m, 1_200_000m);

        Assert.Equal(1m, goal.Progress);
        Assert.Equal(0m, goal.RemainingAmount);
        Assert.Equal(GoalStatus.Reached, goal.StatusOn(Today));
    }

    [Fact]
    public void MonthlyNeeded_SplitsRemainingOverMonthsLeft_IncludingThisMonth()
    {
        // Còn thiếu 6 triệu, hạn 31/01/2027: tháng 11, 12, 1 → 3 tháng → 2 triệu/tháng.
        SavingsGoal goal = Goal(10_000_000m, 4_000_000m, new DateOnly(2027, 1, 31));

        Assert.Equal(2_000_000m, goal.MonthlyNeeded(Today));
    }

    [Fact]
    public void MonthlyNeeded_IsNull_WithoutDeadline_OrWhenReached()
    {
        Assert.Null(Goal(10_000_000m, 0m).MonthlyNeeded(Today));
        Assert.Null(Goal(10_000_000m, 10_000_000m, new DateOnly(2027, 1, 31)).MonthlyNeeded(Today));
    }

    [Fact]
    public void PastDeadline_NotReached_IsOverdue()
    {
        SavingsGoal goal = Goal(12_000_000m, 4_000_000m, new DateOnly(2026, 10, 31));

        Assert.Equal(GoalStatus.Overdue, goal.StatusOn(Today));
    }

    [Fact]
    public void Withdraw_MoreThanSaved_IsRejected_AndKeepsAmount()
    {
        SavingsGoal goal = Goal(10_000_000m, 3_000_000m);

        Assert.Throws<DomainException>(() => goal.Withdraw(3_000_001m));
        Assert.Equal(3_000_000m, goal.SavedAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ZeroOrNegativeAmounts_AreRejected(int amount)
    {
        SavingsGoal goal = Goal(10_000_000m, 3_000_000m);

        Assert.Throws<DomainException>(() => goal.Contribute(amount));
        Assert.Throws<DomainException>(() => goal.Withdraw(amount));
        Assert.Throws<DomainException>(() => Goal(amount, 0m));
    }

    [Fact]
    public void GoalService_PastDeadline_And_DuplicateName_AreRejected()
    {
        var context = new ServiceTestContext();
        context.GoalService.Create("Du lịch", 5_000_000m, ServiceTestContext.Today.AddMonths(2));

        Assert.Throws<DomainException>(() =>
            context.GoalService.Create("Mua xe", 5_000_000m, ServiceTestContext.Today.AddDays(-1)));
        Assert.Throws<DomainException>(() => context.GoalService.Create("du lịch", 1_000_000m, null));
        Assert.Single(context.Goals.GetAll());
    }

    [Fact]
    public void GoalService_ContributeAndWithdraw_AreSaved()
    {
        var context = new ServiceTestContext();
        SavingsGoal goal = context.GoalService.Create("Laptop", 20_000_000m, null, initialAmount: 5_000_000m);

        context.GoalService.Contribute(goal.Id, 3_000_000m);
        context.GoalService.Withdraw(goal.Id, 1_000_000m);

        Assert.Equal(7_000_000m, context.Goals.FindById(goal.Id)!.SavedAmount);
    }

    [Fact]
    public void GoalService_Viewer_CannotChangeGoals()
    {
        var context = new ServiceTestContext();
        SavingsGoal goal = context.GoalService.Create("Laptop", 20_000_000m, null);
        context.Session.SignIn(ServiceTestContext.Viewer);

        Assert.Throws<PersonalFinance.Domain.Exceptions.PermissionDeniedException>(() => context.GoalService.Contribute(goal.Id, 1_000m));
        Assert.Equal(0m, context.Goals.FindById(goal.Id)!.SavedAmount);
    }
}
