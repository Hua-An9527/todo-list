namespace TodoList.Core.Tasks;

public static class QuickTaskFactory
{
    public static TodoTask Create(string title, DateTime now, Guid? categoryId)
    {
        return new TodoTask(
            Guid.NewGuid(),
            Guid.NewGuid(),
            string.IsNullOrWhiteSpace(title) ? $"快速任务 {now:HH:mm}" : title.Trim(),
            "",
            TaskPriority.P2,
            categoryId,
            [],
            TodoTaskType.OneTime,
            TodoTaskStatus.Pending,
            null,
            now,
            now.Date.AddHours(17).AddMinutes(30),
            now.Date.AddHours(17),
            0,
            [],
            now,
            now,
            null,
            null);
    }
}
