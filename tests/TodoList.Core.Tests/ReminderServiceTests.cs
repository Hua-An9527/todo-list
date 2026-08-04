using TodoList.Core.Reminders;
using TodoList.Core.Tasks;

namespace TodoList.Core.Tests;

public sealed class ReminderServiceTests
{
    [Fact]
    public void Get_due_reminders_returns_unfinished_due_tasks_that_have_not_been_logged()
    {
        var now = new DateTime(2026, 8, 2, 10, 0, 0);
        var due = TaskFactory.Create(title: "due", status: TodoTaskStatus.Pending, reminderAt: now.AddMinutes(-1));
        var future = TaskFactory.Create(title: "future", reminderAt: now.AddMinutes(1));
        var completed = TaskFactory.Create(title: "completed", status: TodoTaskStatus.Completed, reminderAt: now.AddMinutes(-2), completedAt: now);
        var trash = TaskFactory.Create(title: "trash", status: TodoTaskStatus.Trash, reminderAt: now.AddMinutes(-4));
        var alreadyLogged = TaskFactory.Create(title: "logged", reminderAt: now.AddMinutes(-5));

        var result = ReminderService.GetDueReminderTasks(
            [due, future, completed, trash, alreadyLogged],
            now,
            [alreadyLogged.Id]);

        var task = Assert.Single(result);
        Assert.Equal(due.Id, task.Id);
    }

    [Fact]
    public void Get_due_reminders_orders_by_reminder_time()
    {
        var now = new DateTime(2026, 8, 2, 10, 0, 0);
        var later = TaskFactory.Create(title: "later", reminderAt: now.AddMinutes(-1));
        var earlier = TaskFactory.Create(title: "earlier", reminderAt: now.AddMinutes(-10));

        var result = ReminderService.GetDueReminderTasks([later, earlier], now, []);

        Assert.Equal([earlier.Id, later.Id], result.Select(task => task.Id));
    }
}
