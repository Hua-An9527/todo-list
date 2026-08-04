using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

internal static class TaskFactory
{
    public static TodoTask Create(
        string title = "test task",
        string description = "task description",
        TaskPriority priority = TaskPriority.P2,
        Guid? categoryId = null,
        IReadOnlyList<string>? tags = null,
        TodoTaskType type = TodoTaskType.OneTime,
        TodoTaskStatus status = TodoTaskStatus.Pending,
        DateTime? startAt = null,
        DateTime? dueAt = null,
        DateTime? reminderAt = null,
        double estimatedHours = 1,
        IReadOnlyList<SubtaskItem>? subtasks = null,
        DateTime? completedAt = null)
    {
        return new TodoTask(
            Id: Guid.NewGuid(),
            SeriesId: Guid.NewGuid(),
            Title: title,
            Description: description,
            Priority: priority,
            CategoryId: categoryId,
            Tags: tags ?? [],
            Type: type,
            Status: status,
            StatusBeforeTrash: null,
            StartAt: startAt ?? new DateTime(2026, 8, 2, 9, 0, 0),
            DueAt: dueAt ?? new DateTime(2026, 8, 2, 17, 30, 0),
            ReminderAt: reminderAt,
            EstimatedHours: estimatedHours,
            Subtasks: subtasks ?? [],
            CreatedAt: new DateTime(2026, 8, 2, 8, 0, 0),
            UpdatedAt: new DateTime(2026, 8, 2, 8, 0, 0),
            CompletedAt: completedAt,
            DeletedAt: status == TodoTaskStatus.Trash ? new DateTime(2026, 8, 2, 18, 0, 0) : null);
    }
}
