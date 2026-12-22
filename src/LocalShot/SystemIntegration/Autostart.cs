// src/LocalShot/SystemIntegration/Autostart.cs
using Microsoft.Win32;

namespace LocalShot.SystemIntegration;

/// <summary>Автозапуск поточного користувача через ключ Run. Права адміністратора не потрібні.</summary>
internal static class Autostart
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "LocalShot";

    // Лапки обов'язкові: без них шлях із пробілом Windows прочитає як програму з аргументами.
    private static string Command => $"\"{Environment.ProcessPath}\"";

    /// <summary>Запис на інший шлях (програму перенесли) вважається вимкненим автозапуском.</summary>
    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return string.Equals(key?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (enabled)
        {
            key.SetValue(ValueName, Command);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
