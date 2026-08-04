using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using TodoList.Core.Tasks;

namespace TodoList_App.Services;

public sealed class ToastNotificationService : IDisposable
{
    private readonly Action<string, string>? _fallbackNotification;
    private bool _registered;

    public ToastNotificationService(Action<string, string>? fallbackNotification = null)
    {
        _fallbackNotification = fallbackNotification;
    }

    public void Initialize(Action<Guid>? openTask = null)
    {
        try
        {
            AppNotificationManager.Default.NotificationInvoked += (_, args) =>
            {
                if (args.Arguments.TryGetValue("taskId", out var taskIdText) &&
                    Guid.TryParse(taskIdText, out var taskId))
                {
                    openTask?.Invoke(taskId);
                }
            };
            AppNotificationManager.Default.Register();
            _registered = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _registered = false;
        }
    }

    public bool TryShowTaskReminder(TodoTask task)
    {
        if (!_registered)
        {
            _fallbackNotification?.Invoke("任务提醒", $"{task.Title}\n截止时间 {task.DueAt:yyyy/MM/dd HH:mm}");
            return _fallbackNotification is not null;
        }

        try
        {
            var notification = new AppNotificationBuilder()
                .AddArgument("action", "openTask")
                .AddArgument("taskId", task.Id.ToString())
                .AddText("任务提醒")
                .AddText(task.Title)
                .AddText($"截止时间 {task.DueAt:yyyy/MM/dd HH:mm}")
                .BuildNotification();
            notification.Tag = task.Id.ToString();
            notification.Group = "task-reminders";
            notification.Expiration = DateTimeOffset.Now.AddHours(6);
            notification.ExpiresOnReboot = true;
            AppNotificationManager.Default.Show(notification);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _fallbackNotification?.Invoke("任务提醒", $"{task.Title}\n截止时间 {task.DueAt:yyyy/MM/dd HH:mm}");
            return _fallbackNotification is not null;
        }
    }

    public void Dispose()
    {
        if (!_registered)
        {
            return;
        }

        AppNotificationManager.Default.Unregister();
        _registered = false;
    }
}
