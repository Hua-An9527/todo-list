namespace TodoList_App.Widgets;

public sealed class WidgetWindowManager
{
    private DesktopWidgetWindow? _tasksWindow;
    private DesktopWidgetWindow? _noteWindow;
    private bool _visible;

    public void Toggle()
    {
        if (_visible)
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    public void Show()
    {
        _tasksWindow ??= new DesktopWidgetWindow(WidgetKind.TodayTasks);
        _noteWindow ??= new DesktopWidgetWindow(WidgetKind.Note);
        _tasksWindow.ShowWidget();
        _noteWindow.ShowWidget();
        _visible = true;
    }

    public void Hide()
    {
        _tasksWindow?.HideWidget();
        _noteWindow?.HideWidget();
        _visible = false;
    }

    public void CloseAll()
    {
        _tasksWindow?.CloseWidget();
        _noteWindow?.CloseWidget();
        _tasksWindow = null;
        _noteWindow = null;
        _visible = false;
    }
}
