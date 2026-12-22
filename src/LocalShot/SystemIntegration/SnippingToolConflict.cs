// src/LocalShot/SystemIntegration/SnippingToolConflict.cs
using System.Diagnostics;
using LocalShot.Core.Settings;
using Microsoft.Win32;

namespace LocalShot.SystemIntegration;

/// <summary>
/// Windows 11 сама віддає PrtScn програмі Snipping Tool. LocalShot лише читає цей параметр
/// і відкриває потрібну сторінку: змінювати системні налаштування має користувач.
/// </summary>
internal static class SnippingToolConflict
{
    public static bool Exists(HotkeyGesture gesture)
    {
        if (gesture != HotkeyGesture.Default)
        {
            return false;
        }

        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Keyboard");
        return key?.GetValue("PrintScreenKeyForSnippingEnabled") is int value
            ? value != 0
            : Environment.OSVersion.Version.Build >= 22621; // Без явного значення нові збірки Windows 11 вмикають перехоплення.
    }

    public static void OpenWindowsSettings()
    {
        using var process = Process.Start(new ProcessStartInfo("ms-settings:easeofaccess-keyboard") { UseShellExecute = true });
    }
}
