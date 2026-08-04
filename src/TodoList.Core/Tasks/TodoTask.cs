namespace TodoList.Core.Tasks;

public sealed record TodoTask(
    Guid Id,
    Guid SeriesId,
    string Title,
    string Description,
    TaskPriority Priority,
    Guid? CategoryId,
    IReadOnlyList<string> Tags,
    TodoTaskType Type,
    TodoTaskStatus Status,
    TodoTaskStatus? StatusBeforeTrash,
    DateTime StartAt,
    DateTime DueAt,
    DateTime? ReminderAt,
    double EstimatedHours,
    IReadOnlyList<SubtaskItem> Subtasks,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    DateTime? CompletedAt,
    DateTime? DeletedAt)
{
    public bool IsImportant => Priority == TaskPriority.P1;

    public bool IsCompleted => Status == TodoTaskStatus.Completed;

    public bool IsTrash => Status == TodoTaskStatus.Trash;

    public bool IsActive => Status is not TodoTaskStatus.Trash;

    public bool IsOpen => Status is TodoTaskStatus.Pending or TodoTaskStatus.Overdue;

    public TodoTask Complete(DateTime completedAt)
    {
        return this with
        {
            Status = TodoTaskStatus.Completed,
            CompletedAt = completedAt,
            UpdatedAt = completedAt
        };
    }

    public TodoTask Reopen(DateTime reopenedAt)
    {
        return this with
        {
            Status = TodoTaskStatus.Pending,
            CompletedAt = null,
            UpdatedAt = reopenedAt
        };
    }

    public TodoTask NormalizeDeadline(DateTime now)
    {
        if (Status is TodoTaskStatus.Completed or TodoTaskStatus.Trash)
        {
            return this;
        }

        var nextStatus = DueAt < now ? TodoTaskStatus.Overdue : TodoTaskStatus.Pending;
        return Status == nextStatus
            ? this
            : this with
            {
                Status = nextStatus,
                UpdatedAt = now
            };
    }

    public TodoTask MoveToTrash(DateTime? deletedAt = null)
    {
        var timestamp = deletedAt ?? DateTime.UtcNow;
        return this with
        {
            StatusBeforeTrash = Status,
            Status = TodoTaskStatus.Trash,
            DeletedAt = timestamp,
            UpdatedAt = timestamp
        };
    }
}
