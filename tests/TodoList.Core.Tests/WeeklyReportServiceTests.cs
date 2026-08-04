using TodoList.Core.Reports;
using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class WeeklyReportServiceTests
{
    [Fact]
    public void Weekly_report_excludes_trash_tasks()
    {
        var tasks = new[]
        {
            TaskFactory.Create(title: "completed contract", status: TodoTaskStatus.Completed, completedAt: new DateTime(2026, 8, 1, 17, 0, 0)),
            TaskFactory.Create(title: "weekly report", status: TodoTaskStatus.Pending),
            TaskFactory.Create(title: "budget note", status: TodoTaskStatus.Overdue),
            TaskFactory.Create(title: "deleted task", status: TodoTaskStatus.Trash)
        };

        var report = WeeklyReportService.Create(tasks, new DateOnly(2026, 7, 27), new DateOnly(2026, 8, 2));

        Assert.Equal(3, report.TotalTasks);
        Assert.Equal(1, report.CompletedTasks);
        Assert.Equal(1, report.PendingTasks);
        Assert.Equal(1, report.OverdueTasks);
        Assert.Contains("completed contract", report.GeneratedText);
        Assert.Contains("budget note", report.GeneratedText);
        Assert.DoesNotContain("deleted task", report.GeneratedText);
    }
}
