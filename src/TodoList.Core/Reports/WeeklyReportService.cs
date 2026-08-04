using TodoList.Core.Tasks;

namespace TodoList.Core.Reports;

public static class WeeklyReportService
{
    public static WeeklyReport Create(IEnumerable<TodoTask> tasks, DateOnly startDate, DateOnly endDate)
    {
        var included = tasks
            .Where(task => task.Status is not TodoTaskStatus.Trash)
            .ToArray();

        var completed = included
            .Where(task => task.Status == TodoTaskStatus.Completed)
            .Select(task => task.Title)
            .ToArray();

        var pending = included
            .Where(task => task.Status == TodoTaskStatus.Pending)
            .Select(task => task.Title)
            .ToArray();

        var overdue = included
            .Where(task => task.Status == TodoTaskStatus.Overdue)
            .Select(task => task.Title)
            .ToArray();

        var completedCount = completed.Length;
        var completionRate = included.Length == 0 ? 0 : Math.Round(completedCount * 100d / included.Length, 1);

        return new WeeklyReport(
            startDate,
            endDate,
            included.Length,
            completedCount,
            pending.Length,
            overdue.Length,
            completionRate,
            completed,
            pending,
            overdue,
            BuildText(completed, pending, overdue));
    }

    private static string BuildText(IReadOnlyList<string> completed, IReadOnlyList<string> pending, IReadOnlyList<string> overdue)
    {
        var completedText = completed.Count == 0 ? "本周暂无完成事项" : string.Join("、", completed);
        var pendingText = pending.Count == 0 ? "暂无待推进事项" : string.Join("、", pending);
        var overdueText = overdue.Count == 0 ? "暂无过期风险" : string.Join("、", overdue);

        return $"本周完成：{completedText}；待推进：{pendingText}；风险：{overdueText}。";
    }
}
