using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class QuickTaskFactoryTests
{
    [Fact]
    public void Creates_quick_task_from_title_with_required_defaults()
    {
        var now = new DateTime(2026, 8, 2, 12, 40, 0);
        var categoryId = Guid.NewGuid();

        var task = QuickTaskFactory.Create("客户合同", now, categoryId);

        Assert.Equal("客户合同", task.Title);
        Assert.Equal(TaskPriority.P2, task.Priority);
        Assert.Equal(categoryId, task.CategoryId);
        Assert.Equal(TodoTaskType.OneTime, task.Type);
        Assert.Equal(TodoTaskStatus.Pending, task.Status);
        Assert.Equal(now, task.StartAt);
        Assert.Equal(now.Date.AddHours(17).AddMinutes(30), task.DueAt);
        Assert.Equal(0, task.EstimatedHours);
    }

    [Fact]
    public void Creates_uncategorized_quick_task_when_default_category_is_missing()
    {
        var task = QuickTaskFactory.Create("临时任务", new DateTime(2026, 8, 4, 9, 0, 0), null);

        Assert.Null(task.CategoryId);
    }
}
