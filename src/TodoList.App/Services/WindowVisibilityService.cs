using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace TodoList_App.Services;

public static class WindowVisibilityService
{
    private const int SwHide = 0;
    private const int SwShow = 5;

    public static void Hide(Window window)
    {
        ShowWindow(WindowNative.GetWindowHandle(window), SwHide);
    }

    public static void Show(Window window)
    {
        var handle = WindowNative.GetWindowHandle(window);
        ShowWindow(handle, SwShow);
        SetForegroundWindow(handle);
        window.Activate();
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}
