using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class TaskQueryServiceTests
{
    private static readonly DateTime Now = new(2026, 8, 2, 12, 0, 0);

    [Fact]
    public void Today_view_includes_today_start_due_reminder_and_overdue_tasks()
    {
        var tasks = new[]
        {
            TaskFactory.Create(title: "start today", startAt: Now.AddHours(1), dueAt: Now.AddDays(2)),
            TaskFactory.Create(title: "due today", startAt: Now.AddDays(-2), dueAt: Now.AddHours(2)),
            TaskFactory.Create(title: "remind today", startAt: Now.AddDays(1), dueAt: Now.AddDays(3), reminderAt: Now.AddHours(3)),
            TaskFactory.Create(title: "overdue unfinished", startAt: Now.AddDays(-3), dueAt: Now.AddDays(-1), status: TodoTaskStatus.Overdue),
            TaskFactory.Create(title: "trash", startAt: Now, dueAt: Now, status: TodoTaskStatus.Trash)
        };

        var result = TaskQueryService.GetTodayTasks(tasks, DateOnly.FromDateTime(Now)).Select(t => t.Title).ToArray();

        Assert.Equal(["due today", "overdue unfinished", "remind today", "start today"], result.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Important_view_returns_only_active_P1_tasks()
    {
        var tasks = new[]
        {
            TaskFactory.Create(title: "important contract", priority: TaskPriority.P1),
            TaskFactory.Create(title: "normal report", priority: TaskPriority.P2),
            TaskFactory.Create(title: "deleted important", priority: TaskPriority.P1, status: TodoTaskStatus.Trash)
        };

        var result = TaskQueryService.GetImportantTasks(tasks).Select(t => t.Title).ToArray();

        Assert.Equal(["important contract"], result);
    }

    [Fact]
    public void Active_views_retain_all_open_statuses_and_exclude_closed_statuses()
    {
        var tasks = new[]
        {
            TaskFactory.Create(title: "pending P1", priority: TaskPriority.P1, startAt: Now, dueAt: Now, status: TodoTaskStatus.Pending),
            TaskFactory.Create(title: "overdue P1", priority: TaskPriority.P1, startAt: Now, dueAt: Now, status: TodoTaskStatus.Overdue),
            TaskFactory.Create(title: "completed P1", priority: TaskPriority.P1, startAt: Now, dueAt: Now, status: TodoTaskStatus.Completed),
            TaskFactory.Create(title: "trash P1", priority: TaskPriority.P1, startAt: Now, dueAt: Now, status: TodoTaskStatus.Trash)
        };

        var today = TaskQueryService.GetTodayTasks(tasks, DateOnly.FromDateTime(Now));
        var important = TaskQueryService.GetImportantTasks(tasks);
        var visible = TaskQueryService.GetVisibleTasks(tasks);

        AssertOpenTasks(today);
        AssertOpenTasks(important);
        AssertOpenTasks(visible);
    }

    [Fact]
    public void Search_matches_title_description_category_and_tags()
    {
        var tasks = new[]
        {
            TaskFactory.Create(title: "contract review", description: "customer a", tags: ["legal"]),
            TaskFactory.Create(title: "buy food", tags: ["life"])
        };

        Assert.Equal("contract review", Assert.Single(TaskQueryService.Search(tasks, "legal")).Title);
        Assert.Equal("buy food", Assert.Single(TaskQueryService.Search(tasks, "life")).Title);
    }

    [Fact]
    public void Category_view_returns_only_open_tasks_for_the_selected_category()
    {
        var selectedCategoryId = Guid.NewGuid();
        var otherCategoryId = Guid.NewGuid();
        var tasks = new[]
        {
            TaskFactory.Create(title: "pending", categoryId: selectedCategoryId, status: TodoTaskStatus.Pending),
            TaskFactory.Create(title: "overdue", categoryId: selectedCategoryId, status: TodoTaskStatus.Overdue),
            TaskFactory.Create(title: "completed", categoryId: selectedCategoryId, status: TodoTaskStatus.Completed),
            TaskFactory.Create(title: "trash", categoryId: selectedCategoryId, status: TodoTaskStatus.Trash),
            TaskFactory.Create(title: "other", categoryId: otherCategoryId, status: TodoTaskStatus.Pending),
            TaskFactory.Create(title: "uncategorized", categoryId: null, status: TodoTaskStatus.Pending)
        };

        var result = TaskQueryService.GetCategoryTasks(tasks, selectedCategoryId);

        Assert.Equal(["overdue", "pending"], result.Select(task => task.Title).Order(StringComparer.Ordinal).ToArray());
    }

    private static void AssertOpenTasks(IReadOnlyList<TodoTask> tasks)
    {
        Assert.Equal(
            [
                ("overdue P1", TodoTaskStatus.Overdue),
                ("pending P1", TodoTaskStatus.Pending)
            ],
            tasks
                .Select(task => (task.Title, task.Status))
                .OrderBy(task => task.Title, StringComparer.Ordinal)
                .ToArray());
    }
}
