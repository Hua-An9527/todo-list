using TodoList.Core.Categories;
using TodoList.Core.Tasks;
using TodoList.Data.Categories;
using TodoList.Data.Database;
using TodoList.Data.Tasks;

namespace TodoList.Data.Tests;

public sealed class SqliteCategoryRepositoryTests
{
    [Fact]
    public async Task Fresh_database_contains_ordered_default_categories()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteCategoryRepository(options);

        var categories = await repository.GetAllAsync();

        Assert.Equal(["工作", "个人", "学习"], categories.Select(category => category.Name).ToArray());
        Assert.Equal([1, 2, 3], categories.Select(category => category.SortOrder).ToArray());
    }

    [Fact]
    public async Task Save_updates_category_name_color_and_order()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteCategoryRepository(options);
        var now = new DateTime(2026, 8, 4, 10, 0, 0);
        var category = new Category(Guid.NewGuid(), "项目A", "#112233", 4, now, now);

        await repository.SaveAsync(category);
        await repository.SaveAsync(category with { Name = "项目B", Color = "#abcdef", SortOrder = 5, UpdatedAt = now.AddMinutes(1) });

        var loaded = Assert.Single((await repository.GetAllAsync()).Where(item => item.Id == category.Id));
        Assert.Equal("项目B", loaded.Name);
        Assert.Equal("#abcdef", loaded.Color);
        Assert.Equal(5, loaded.SortOrder);
    }

    [Fact]
    public async Task Delete_sets_related_tasks_to_uncategorized_and_returns_their_ids()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var categoryRepository = new SqliteCategoryRepository(options);
        var taskRepository = new SqliteTaskRepository(options);
        var category = new Category(Guid.NewGuid(), "临时分类", "#123456", 4, DateTime.UtcNow, DateTime.UtcNow);
        await categoryRepository.SaveAsync(category);
        var task = MinimalTask(category.Id);
        await taskRepository.SaveAsync(task);

        var affectedTaskIds = await categoryRepository.DeleteAsync(category.Id);

        Assert.Equal([task.Id], affectedTaskIds);
        Assert.Null(Assert.Single(await taskRepository.GetAllAsync()).CategoryId);
        Assert.DoesNotContain(await categoryRepository.GetAllAsync(), item => item.Id == category.Id);
    }

    private static TodoTask MinimalTask(Guid? categoryId)
    {
        var now = new DateTime(2026, 8, 4, 9, 0, 0);
        return new TodoTask(
            Guid.NewGuid(), Guid.NewGuid(), "任务", "", TaskPriority.P2, categoryId, [],
            TodoTaskType.OneTime, TodoTaskStatus.Pending, null, now, now.AddHours(8), null, 0,
            [], now, now, null, null);
    }
}
