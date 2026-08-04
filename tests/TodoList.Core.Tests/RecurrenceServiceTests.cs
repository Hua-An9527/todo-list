using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class RecurrenceServiceTests
{
    [Fact]
    public void Daily_recurring_task_creates_next_day_occurrence()
    {
        var task = TaskFactory.Create(
            type: TodoTaskType.Daily,
            startAt: new DateTime(2026, 8, 2, 9, 0, 0),
            dueAt: new DateTime(2026, 8, 2, 17, 30, 0),
            reminderAt: new DateTime(2026, 8, 2, 17, 0, 0));

        var next = RecurrenceService.CreateNextOccurrence(task);

        Assert.NotNull(next);
        Assert.Equal(new DateTime(2026, 8, 3, 9, 0, 0), next!.StartAt);
        Assert.Equal(new DateTime(2026, 8, 3, 17, 30, 0), next.DueAt);
        Assert.Equal(new DateTime(2026, 8, 3, 17, 0, 0), next.ReminderAt);
        Assert.Equal(task.SeriesId, next.SeriesId);
        Assert.All(next.Subtasks, subtask => Assert.False(subtask.IsDone));
    }

    [Theory]
    [InlineData(TodoTaskType.Weekly, "2026-08-09T09:00:00")]
    [InlineData(TodoTaskType.Monthly, "2026-09-02T09:00:00")]
    public void Weekly_and_monthly_recurring_tasks_create_next_period(TodoTaskType type, string expectedStart)
    {
        var task = TaskFactory.Create(type: type, startAt: new DateTime(2026, 8, 2, 9, 0, 0));

        var next = RecurrenceService.CreateNextOccurrence(task);

        Assert.NotNull(next);
        Assert.Equal(DateTime.Parse(expectedStart), next!.StartAt);
    }

    [Fact]
    public void One_time_task_does_not_create_next_occurrence()
    {
        var task = TaskFactory.Create(type: TodoTaskType.OneTime);

        Assert.Null(RecurrenceService.CreateNextOccurrence(task));
    }
}
