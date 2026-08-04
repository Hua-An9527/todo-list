using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace TodoList_App.Services;

public sealed class TrayIconService : IDisposable
{
    private const int IconId = 1;
    private const int CallbackMessage = 0x8000 + 42;
    private const int GwlWndProc = -4;
    private const int WmLButtonDblClk = 0x0203;
    private const int WmRButtonUp = 0x0205;
    private const int NimAdd = 0x00000000;
    private const int NimModify = 0x00000001;
    private const int NimDelete = 0x00000002;
    private const int NifMessage = 0x00000001;
    private const int NifIcon = 0x00000002;
    private const int NifTip = 0x00000004;
    private const int NifInfo = 0x00000010;
    private const int NiifInfo = 0x00000001;
    private const int MfString = 0x00000000;
    private const int MfSeparator = 0x00000800;
    private const int TpmRightButton = 0x0002;
    private const int TpmReturnCmd = 0x0100;
    private const int ImageIcon = 1;
    private const int LrLoadFromFile = 0x0010;

    private readonly IntPtr _windowHandle;
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly Action _showMainWindow;
    private readonly Action _quickCreateTask;
    private readonly Action _toggleWidgets;
    private readonly Action _exitApplication;
    private readonly WndProc _newWndProc;
    private readonly IntPtr _oldWndProc;
    private readonly IntPtr _iconHandle;
    private readonly bool _ownsIcon;
    private bool _disposed;

    public TrayIconService(
        Window window,
        Action showMainWindow,
        Action quickCreateTask,
        Action toggleWidgets,
        Action exitApplication)
    {
        _windowHandle = WindowNative.GetWindowHandle(window);
        _dispatcherQueue = window.DispatcherQueue;
        _showMainWindow = showMainWindow;
        _quickCreateTask = quickCreateTask;
        _toggleWidgets = toggleWidgets;
        _exitApplication = exitApplication;
        _newWndProc = WindowProcedure;
        _oldWndProc = SetWindowLongPtr(_windowHandle, GwlWndProc, Marshal.GetFunctionPointerForDelegate(_newWndProc));
        (_iconHandle, _ownsIcon) = LoadTrayIcon();
        AddIcon();
    }

    public void ShowMinimizedTip()
    {
        ShowNotification("Todo List", "已最小化到托盘，双击托盘图标可恢复窗口。");
    }

    public void ShowNotification(string title, string message)
    {
        var data = NotifyIconData.Create(_windowHandle, _iconHandle, CallbackMessage, "Todo List");
        data.UFlags = NifInfo;
        data.SzInfoTitle = title;
        data.SzInfo = message;
        data.DwInfoFlags = NiifInfo;
        ShellNotifyIcon(NimModify, ref data);
    }

    private IntPtr WindowProcedure(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == CallbackMessage)
        {
            var mouseMessage = lParam.ToInt32();
            if (mouseMessage == WmLButtonDblClk)
            {
                Enqueue(_showMainWindow);
                return IntPtr.Zero;
            }

            if (mouseMessage == WmRButtonUp)
            {
                ShowContextMenu();
                return IntPtr.Zero;
            }
        }

        return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        AppendMenu(menu, MfString, 1001, "打开主窗口");
        AppendMenu(menu, MfString, 1002, "快速新建任务");
        AppendMenu(menu, MfString, 1003, "显示/隐藏小组件");
        AppendMenu(menu, MfSeparator, 0, null);
        AppendMenu(menu, MfString, 1004, "退出");
        GetCursorPos(out var point);
        SetForegroundWindow(_windowHandle);
        var command = TrackPopupMenu(menu, TpmRightButton | TpmReturnCmd, point.X, point.Y, 0, _windowHandle, IntPtr.Zero);
        DestroyMenu(menu);

        switch (command)
        {
            case 1001:
                Enqueue(_showMainWindow);
                break;
            case 1002:
                Enqueue(_quickCreateTask);
                break;
            case 1003:
                Enqueue(_toggleWidgets);
                break;
            case 1004:
                Enqueue(_exitApplication);
                break;
        }
    }

    private void AddIcon()
    {
        var data = NotifyIconData.Create(_windowHandle, _iconHandle, CallbackMessage, "Todo List");
        ShellNotifyIcon(NimAdd, ref data);
    }

    private void RemoveIcon()
    {
        var data = NotifyIconData.Create(_windowHandle, IntPtr.Zero, CallbackMessage, "Todo List");
        ShellNotifyIcon(NimDelete, ref data);
    }

    private void Enqueue(Action action)
    {
        _dispatcherQueue.TryEnqueue(() => action());
    }

    private static (IntPtr handle, bool ownsHandle) LoadTrayIcon()
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (File.Exists(iconPath))
        {
            var handle = LoadImage(IntPtr.Zero, iconPath, ImageIcon, 0, 0, LrLoadFromFile);
            if (handle != IntPtr.Zero)
            {
                return (handle, true);
            }
        }

        return (LoadIcon(IntPtr.Zero, new IntPtr(32512)), false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        RemoveIcon();
        SetWindowLongPtr(_windowHandle, GwlWndProc, _oldWndProc);
        if (_ownsIcon && _iconHandle != IntPtr.Zero)
        {
            DestroyIcon(_iconHandle);
        }

        _disposed = true;
    }

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int CbSize;
        public IntPtr HWnd;
        public int UId;
        public int UFlags;
        public int UCallbackMessage;
        public IntPtr HIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string SzTip;

        public int DwState;
        public int DwStateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string SzInfo;

        public int UTimeoutOrVersion;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string SzInfoTitle;

        public int DwInfoFlags;
        public Guid GuidItem;
        public IntPtr HBalloonIcon;

        public static NotifyIconData Create(IntPtr windowHandle, IntPtr iconHandle, int callbackMessage, string tip)
        {
            return new NotifyIconData
            {
                CbSize = Marshal.SizeOf<NotifyIconData>(),
                HWnd = windowHandle,
                UId = IconId,
                UFlags = NifMessage | NifIcon | NifTip,
                UCallbackMessage = callbackMessage,
                HIcon = iconHandle,
                SzTip = tip,
                SzInfo = string.Empty,
                SzInfoTitle = string.Empty
            };
        }
    }

    [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
    private static extern bool ShellNotifyIcon(int dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr hInst, string name, int type, int cx, int cy, int fuLoad);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, int uFlags, int uIdNewItem, string? lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenu(IntPtr hMenu, int uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);
}
