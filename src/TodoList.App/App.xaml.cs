using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using TodoList.Data.Storage;
using TodoList_App.Services;
using TodoList_App.Widgets;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace TodoList_App;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : Application
{
    private Window? _window;
    private TrayIconService? _trayIconService;
    private WidgetWindowManager? _widgetWindowManager;
    private ToastNotificationService? _toastNotificationService;
    private ReminderPollingService? _reminderPollingService;

    internal static bool IsExitRequested { get; private set; }
    
    /// <summary>
    /// Initializes the singleton application object.  This is the first line of authored code
    /// executed, and as such is the logical equivalent of main() or WinMain().
    /// </summary>
    public App()
    {
        InitializeComponent();
        UnhandledException += App_UnhandledException;
    }

    /// <summary>
    /// Invoked when the application is launched.
    /// </summary>
    /// <param name="args">Details about the launch request and process.</param>
    protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        try
        {
            await AppData.InitializeAsync();
            _widgetWindowManager = new WidgetWindowManager();
            _window = new MainWindow(() => _trayIconService?.ShowMinimizedTip());
            _trayIconService = new TrayIconService(
                _window,
                ShowMainWindow,
                QuickCreateTaskFromTray,
                ToggleWidgets,
                ExitApplication);
            _toastNotificationService = new ToastNotificationService(
                (title, message) => _trayIconService?.ShowNotification(title, message));
            _toastNotificationService.Initialize(_ => ShowMainWindow());
            _reminderPollingService = new ReminderPollingService(
                AppData.ReminderLogRepository,
                _toastNotificationService,
                TimeSpan.FromSeconds(30));
            _reminderPollingService.Start();
            _window.Activate();
        }
        catch (Exception ex)
        {
            WriteCrashLog(ex);
            throw;
        }
    }

    private static void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception);
    }

    internal static void WriteCrashLog(Exception exception)
    {
        var paths = AppStoragePaths.ForCurrentUser();
        paths.EnsureCreated();
        File.WriteAllText(paths.CrashLogPath, exception.ToString());
    }

    private void ShowMainWindow()
    {
        if (_window is MainWindow mainWindow)
        {
            mainWindow.ShowFromTray();
        }
    }

    private async void QuickCreateTaskFromTray()
    {
        try
        {
            await AppData.CreateQuickTaskAsync();
            ShowMainWindow();
        }
        catch (Exception ex)
        {
            WriteCrashLog(ex);
        }
    }

    private void ToggleWidgets()
    {
        _widgetWindowManager?.Toggle();
    }

    private void ExitApplication()
    {
        IsExitRequested = true;
        _reminderPollingService?.Stop();
        _toastNotificationService?.Dispose();
        _trayIconService?.Dispose();
        _widgetWindowManager?.CloseAll();
        _window?.Close();
        Exit();
    }
}
