using TodoList.Core.Tasks;

namespace TodoList.Core.Reminders;

public static class ReminderService
{
    public static IReadOnlyList<TodoTask> GetDueReminderTasks(
        IEnumerable<TodoTask> tasks,
        DateTime now,
        IEnumerable<Guid> remindedTaskIds)
    {
        var reminded = remindedTaskIds.ToHashSet();
        return tasks
            .Where(task => task.ReminderAt is not null)
            .Where(task => task.ReminderAt!.Value <= now)
            .Where(task => task.Status is TodoTaskStatus.Pending or TodoTaskStatus.Overdue)
            .Where(task => !task.IsTrash)
            .Where(task => !reminded.Contains(task.Id))
            .OrderBy(task => task.ReminderAt)
            .ThenBy(task => task.DueAt)
            .ToArray();
    }
}
