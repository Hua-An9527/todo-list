namespace TodoList.Core.Tasks;

public static class RecurrenceService
{
    public static TodoTask? CreateNextOccurrence(TodoTask source)
    {
        var offset = GetOffset(source.Type);
        if (offset is null)
        {
            return null;
        }

        var (nextStart, nextDue, nextReminder) = offset.Value;
        return source with
        {
            Id = Guid.NewGuid(),
            StartAt = nextStart(source.StartAt),
            DueAt = nextDue(source.DueAt),
            ReminderAt = source.ReminderAt is null ? null : nextReminder(source.ReminderAt.Value),
            Status = TodoTaskStatus.Pending,
            StatusBeforeTrash = null,
            CompletedAt = null,
            DeletedAt = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Subtasks = source.Subtasks.Select(subtask => subtask.ResetForNewOccurrence()).ToArray()
        };
    }

    private static (Func<DateTime, DateTime> start, Func<DateTime, DateTime> due, Func<DateTime, DateTime> reminder)? GetOffset(
        TodoTaskType type)
    {
        return type switch
        {
            TodoTaskType.Daily => (date => date.AddDays(1), date => date.AddDays(1), date => date.AddDays(1)),
            TodoTaskType.Weekly => (date => date.AddDays(7), date => date.AddDays(7), date => date.AddDays(7)),
            TodoTaskType.Monthly => (date => date.AddMonths(1), date => date.AddMonths(1), date => date.AddMonths(1)),
            _ => null
        };
    }
}
