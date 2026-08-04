namespace TodoList.Core.Tasks;

public static class TaskQueryService
{
    public static IReadOnlyList<TodoTask> GetTodayTasks(IEnumerable<TodoTask> tasks, DateOnly today)
    {
        return tasks
            .Where(task => task.IsOpen)
            .Where(task =>
                DateOnly.FromDateTime(task.StartAt) == today ||
                DateOnly.FromDateTime(task.DueAt) == today ||
                (task.ReminderAt is not null && DateOnly.FromDateTime(task.ReminderAt.Value) == today) ||
                task.Status == TodoTaskStatus.Overdue)
            .OrderBy(task => task.DueAt)
            .ThenBy(task => task.Priority)
            .ToArray();
    }

    public static IReadOnlyList<TodoTask> GetImportantTasks(IEnumerable<TodoTask> tasks)
    {
        return tasks
            .Where(task => task.IsOpen && task.IsImportant)
            .OrderBy(task => task.DueAt)
            .ToArray();
    }

    public static IReadOnlyList<TodoTask> GetVisibleTasks(IEnumerable<TodoTask> tasks)
    {
        return tasks
            .Where(task => task.IsOpen)
            .OrderBy(task => task.DueAt)
            .ToArray();
    }

    public static IReadOnlyList<TodoTask> GetCategoryTasks(IEnumerable<TodoTask> tasks, Guid categoryId)
    {
        return tasks
            .Where(task => task.IsOpen && task.CategoryId == categoryId)
            .OrderBy(task => task.DueAt)
            .ToArray();
    }

    public static IReadOnlyList<TodoTask> Search(IEnumerable<TodoTask> tasks, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return GetVisibleTasks(tasks);
        }

        return tasks
            .Where(task => !task.IsTrash)
            .Where(task => Matches(task, query.Trim()))
            .OrderBy(task => task.DueAt)
            .ToArray();
    }

    private static bool Matches(TodoTask task, string query)
    {
        return Contains(task.Title, query) ||
               Contains(task.Description, query) ||
               task.Tags.Any(tag => Contains(tag, query));
    }

    private static bool Contains(string value, string query)
    {
        return value.Contains(query, StringComparison.OrdinalIgnoreCase);
    }
}
