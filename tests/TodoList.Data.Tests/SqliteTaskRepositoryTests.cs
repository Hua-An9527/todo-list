using TodoList.Core.Tasks;
using TodoList.Data.Categories;
using TodoList.Data.Database;
using TodoList.Data.Tasks;

namespace TodoList.Data.Tests;

public sealed class SqliteTaskRepositoryTests
{
    [Fact]
    public async Task Save_and_load_round_trips_task_subtasks_and_tags()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteTaskRepository(options);
        var categoryId = (await new SqliteCategoryRepository(options).GetAllAsync()).Single(category => category.Name == "工作").Id;
        var task = new TodoTask(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "完成合同评审",
            "提交法务确认",
            TaskPriority.P1,
            categoryId,
            ["合同", "客户A"],
            TodoTaskType.Weekly,
            TodoTaskStatus.Pending,
            null,
            new DateTime(2026, 8, 2, 9, 0, 0),
            new DateTime(2026, 8, 2, 17, 30, 0),
            new DateTime(2026, 8, 2, 16, 30, 0),
            2,
            [new SubtaskItem(Guid.NewGuid(), "核对金额", false, 1)],
            new DateTime(2026, 8, 2, 8, 0, 0),
            new DateTime(2026, 8, 2, 8, 0, 0),
            null,
            null);

        await repository.SaveAsync(task);

        var loaded = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(task.Title, loaded.Title);
        Assert.Equal(TaskPriority.P1, loaded.Priority);
        Assert.Equal(categoryId, loaded.CategoryId);
        Assert.Equal(["合同", "客户A"], loaded.Tags);
        Assert.Equal("核对金额", Assert.Single(loaded.Subtasks).Text);
    }

    [Fact]
    public async Task Save_and_load_round_trips_null_category()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteTaskRepository(options);

        await repository.SaveAsync(MinimalTask(TodoTaskStatus.Pending));

        Assert.Null(Assert.Single(await repository.GetAllAsync()).CategoryId);
    }

    [Fact]
    public async Task Move_to_trash_persists_trash_status_and_previous_status()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteTaskRepository(options);
        var task = MinimalTask(TodoTaskStatus.Pending);
        await repository.SaveAsync(task);

        await repository.MoveToTrashAsync(task.Id, new DateTime(2026, 8, 2, 18, 0, 0));

        var loaded = Assert.Single(await repository.GetAllAsync());
        Assert.Equal(TodoTaskStatus.Trash, loaded.Status);
        Assert.Equal(TodoTaskStatus.Pending, loaded.StatusBeforeTrash);
        Assert.Equal(new DateTime(2026, 8, 2, 18, 0, 0), loaded.DeletedAt);
    }

    private static TodoTask MinimalTask(TodoTaskStatus status)
    {
        return new TodoTask(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "任务",
            "",
            TaskPriority.P2,
            null,
            [],
            TodoTaskType.OneTime,
            status,
            null,
            new DateTime(2026, 8, 2, 9, 0, 0),
            new DateTime(2026, 8, 2, 17, 30, 0),
            null,
            0,
            [],
            DateTime.UtcNow,
            DateTime.UtcNow,
            null,
            null);
    }
}
