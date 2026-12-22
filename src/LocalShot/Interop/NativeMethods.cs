// src/LocalShot/Interop/NativeMethods.cs
using System.Runtime.InteropServices;

namespace LocalShot.Interop;

/// <summary>Оголошення Win32. Мережевих API тут немає і бути не повинно: див. PrivacyTests.</summary>
internal static class NativeMethods
{
    public const int WM_DPICHANGED = 0x02E0;
    public const int WM_HOTKEY = 0x0312;
    public const int WM_SYSKEYDOWN = 0x0104;
    public const int WM_SYSKEYUP = 0x0105;
    public const int VK_MENU = 0x12;
    public const int MOD_NOREPEAT = 0x4000;
    public const int GWL_STYLE = -16;
    public const int WS_CAPTION = 0x00C00000;

    /// <summary>QUERY_USER_NOTIFICATION_STATE: працює ексклюзивний повноекранний режим Direct3D.</summary>
    public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;

        public readonly Rectangle ToRectangle() => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    public static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr window, out RECT rect);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    public static extern int GetWindowLong(IntPtr window, int index);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetClassName(IntPtr window, [Out] char[] name, int capacity);

    [DllImport("shell32.dll")]
    public static extern int SHQueryUserNotificationState(out int state);

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromPoint(Point point, int flags);

    [DllImport("shcore.dll")]
    public static extern int GetDpiForMonitor(IntPtr monitor, int type, out int dpiX, out int dpiY);

    /// <summary>Чекає, доки Windows покаже наступний кадр робочого столу.</summary>
    [DllImport("dwmapi.dll")]
    public static extern int DwmFlush();

    /// <summary>Ефективний DPI монітора, на якому лежить точка. Панелі масштабуються саме за ним.</summary>
    public static int DpiAt(Point point) =>
        GetDpiForMonitor(MonitorFromPoint(point, 2 /* MONITOR_DEFAULTTONEAREST */), 0, out int dpi, out _) == 0
            ? dpi
            : 96;
}
