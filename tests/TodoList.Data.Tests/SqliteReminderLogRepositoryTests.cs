using TodoList.Data.Database;
using TodoList.Data.Reminders;

namespace TodoList.Data.Tests;

public sealed class SqliteReminderLogRepositoryTests
{
    [Fact]
    public async Task Save_and_read_reminder_log_round_trips_task_id()
    {
        var options = new DatabaseOptions(TestDatabasePath.Create());
        await DatabaseInitializer.InitializeAsync(options);
        var repository = new SqliteReminderLogRepository(options);
        var taskId = Guid.NewGuid();

        Assert.False(await repository.HasReminderLogAsync(taskId));

        await repository.SaveReminderLogAsync(taskId, new DateTime(2026, 8, 2, 10, 0, 0));

        Assert.True(await repository.HasReminderLogAsync(taskId));
    }
}
