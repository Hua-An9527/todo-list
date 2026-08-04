using Microsoft.UI.Xaml;
using TodoList.Core.Reminders;
using TodoList.Data.Reminders;

namespace TodoList_App.Services;

public sealed class ReminderPollingService
{
    private readonly SqliteReminderLogRepository _reminderLogRepository;
    private readonly ToastNotificationService _toastNotificationService;
    private readonly DispatcherTimer _timer;
    private bool _isChecking;

    public ReminderPollingService(
        SqliteReminderLogRepository reminderLogRepository,
        ToastNotificationService toastNotificationService,
        TimeSpan interval)
    {
        _reminderLogRepository = reminderLogRepository;
        _toastNotificationService = toastNotificationService;
        _timer = new DispatcherTimer { Interval = interval };
        _timer.Tick += async (_, _) => await CheckAsync();
    }

    public void Start()
    {
        _timer.Start();
        _ = CheckAsync();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private async Task CheckAsync()
    {
        if (_isChecking)
        {
            return;
        }

        _isChecking = true;
        try
        {
            var now = DateTime.Now;
            await AppData.RefreshOverdueTasksAsync(now);
            var tasks = AppData.Tasks.ToArray();
            var loggedTaskIds = await _reminderLogRepository.GetLoggedTaskIdsAsync();
            var dueTasks = ReminderService.GetDueReminderTasks(tasks, now, loggedTaskIds);
            foreach (var task in dueTasks)
            {
                if (_toastNotificationService.TryShowTaskReminder(task))
                {
                    await _reminderLogRepository.SaveReminderLogAsync(task.Id, now);
                }
            }
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex);
        }
        finally
        {
            _isChecking = false;
        }
    }
}
