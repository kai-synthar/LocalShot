// src/LocalShot/Capture/FullscreenDetector.cs
using LocalShot.Interop;

namespace LocalShot.Capture;

/// <summary>Визначає, чи на передньому плані повноекранна гра або програма.</summary>
internal static class FullscreenDetector
{
    /// <summary>Монітор із повноекранною програмою або null, якщо такої немає.</summary>
    public static Screen? FindFullscreenMonitor()
    {
        var window = NativeMethods.GetForegroundWindow();
        if (window == 0 || window == NativeMethods.GetShellWindow() || IsDesktop(window))
        {
            return null;
        }

        var screen = Screen.FromHandle(window);
        if (NativeMethods.SHQueryUserNotificationState(out int state) == 0
            && state == NativeMethods.QUNS_RUNNING_D3D_FULL_SCREEN)
        {
            return screen;
        }

        // Режим «вікно без рамки»: вікно точно накриває монітор і не має заголовка.
        // Перевірка заголовка відсіює звичайні розгорнуті вікна, коли панель завдань ховається автоматично.
        bool covers = NativeMethods.GetWindowRect(window, out var rect) && rect.ToRectangle().Contains(screen.Bounds);
        bool hasCaption = (NativeMethods.GetWindowLong(window, NativeMethods.GWL_STYLE) & NativeMethods.WS_CAPTION)
            == NativeMethods.WS_CAPTION;
        return covers && !hasCaption ? screen : null;
    }

    // Стільниця теж накриває весь монітор без заголовка; зі слайд-шоу шпалер її вікном стає WorkerW.
    private static bool IsDesktop(IntPtr window)
    {
        var buffer = new char[64];
        int length = NativeMethods.GetClassName(window, buffer, buffer.Length);
        return new string(buffer, 0, length) is "Progman" or "WorkerW";
    }
}
