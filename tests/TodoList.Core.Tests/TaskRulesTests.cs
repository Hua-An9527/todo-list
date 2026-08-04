using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class TaskRulesTests
{
    [Fact]
    public void P1_task_is_important()
    {
        var task = TaskFactory.Create(priority: TaskPriority.P1);

        Assert.True(task.IsImportant);
    }

    [Fact]
    public void Completing_all_subtasks_does_not_complete_parent_task()
    {
        var task = TaskFactory.Create(
            status: TodoTaskStatus.Pending,
            subtasks:
            [
                new SubtaskItem(Guid.NewGuid(), "check amount", true, 1),
                new SubtaskItem(Guid.NewGuid(), "send to legal", true, 2)
            ]);

        Assert.False(task.IsCompleted);
        Assert.Equal(TodoTaskStatus.Pending, task.Status);
    }

    [Fact]
    public void Reopening_completed_task_restores_pending_and_clears_completion_time()
    {
        var completedAt = new DateTime(2026, 8, 2, 12, 0, 0);
        var reopenedAt = completedAt.AddHours(1);
        var task = TaskFactory.Create(status: TodoTaskStatus.Completed).Complete(completedAt);

        var reopened = task.Reopen(reopenedAt);

        Assert.Equal(TodoTaskStatus.Pending, reopened.Status);
        Assert.Null(reopened.CompletedAt);
        Assert.Equal(reopenedAt, reopened.UpdatedAt);
    }

    [Fact]
    public void Deleting_task_moves_it_to_trash_and_remembers_previous_status()
    {
        var task = TaskFactory.Create(status: TodoTaskStatus.Pending);

        var deleted = task.MoveToTrash();

        Assert.Equal(TodoTaskStatus.Trash, deleted.Status);
        Assert.Equal(TodoTaskStatus.Pending, deleted.StatusBeforeTrash);
        Assert.NotNull(deleted.DeletedAt);
    }

    [Fact]
    public void Pending_task_becomes_overdue_after_its_deadline()
    {
        var now = new DateTime(2026, 8, 2, 12, 0, 0);
        var task = TaskFactory.Create(status: TodoTaskStatus.Pending, dueAt: now.AddTicks(-1));

        var normalized = task.NormalizeDeadline(now);

        Assert.Equal(TodoTaskStatus.Overdue, normalized.Status);
        Assert.Equal(now, normalized.UpdatedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Overdue_task_returns_to_pending_when_deadline_is_not_past(int dueOffsetTicks)
    {
        var now = new DateTime(2026, 8, 2, 12, 0, 0);
        var task = TaskFactory.Create(status: TodoTaskStatus.Overdue, dueAt: now.AddTicks(dueOffsetTicks));

        var normalized = task.NormalizeDeadline(now);

        Assert.Equal(TodoTaskStatus.Pending, normalized.Status);
        Assert.Equal(now, normalized.UpdatedAt);
    }

    [Theory]
    [InlineData(TodoTaskStatus.Completed)]
    [InlineData(TodoTaskStatus.Trash)]
    public void Deadline_normalization_does_not_change_closed_tasks(TodoTaskStatus status)
    {
        var now = new DateTime(2026, 8, 2, 12, 0, 0);
        var task = TaskFactory.Create(status: status, dueAt: now.AddDays(-1));

        var normalized = task.NormalizeDeadline(now);

        Assert.Same(task, normalized);
    }
}
