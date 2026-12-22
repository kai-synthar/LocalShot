// src/LocalShot/SystemIntegration/HotkeyConflict.cs
using System.Diagnostics;
using LocalShot.Core.Settings;
using LocalShot.Input;
using Microsoft.Win32;

namespace LocalShot.SystemIntegration;

/// <summary>
/// Пояснює, чому хоткей не працює. Інші програми й параметри Windows LocalShot не змінює:
/// він лише називає ймовірну причину та відкриває потрібну сторінку.
/// </summary>
internal static class HotkeyConflict
{
    // Windows не повідомляє, хто зайняв клавішу, тому перевіряються лише поширені скріншотери.
    private static readonly (string Process, string Name)[] KnownPrograms =
    [
        ("skrinshoter", "«Скриншотер»"),
        ("Lightshot", "Lightshot"),
        ("ShareX", "ShareX"),
        ("Greenshot", "Greenshot"),
    ];

    /// <summary>
    /// Чи віддає Windows клавішу PrtScn «Ножицям». Без явного параметра нові збірки Windows 11 роблять це
    /// типово, але лише коли «Ножиці» встановлені: їх можна видалити, і тоді конфлікту немає.
    /// </summary>
    public static bool WithSnippingTool(HotkeyGesture gesture)
    {
        if (gesture != HotkeyGesture.Default || !IsSnippingToolInstalled())
        {
            return false;
        }

        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Keyboard");
        return key?.GetValue("PrintScreenKeyForSnippingEnabled") is int value
            ? value != 0
            : Environment.OSVersion.Version.Build >= 22621;
    }

    public static void OpenWindowsSettings()
    {
        using var process = Process.Start(new ProcessStartInfo("ms-settings:easeofaccess-keyboard") { UseShellExecute = true });
    }

    /// <summary>
    /// Діалог, а не сповіщення: сповіщення зникає за секунди, і програма здається зламаною.
    /// Повертає true, якщо користувач хоче вибрати іншу клавішу.
    /// </summary>
    public static bool ExplainOccupied(HotkeyGesture gesture)
    {
        string name = HotkeyBox.Describe(gesture);
        string owner = FindKnownProgram() is { } program ? $"Імовірно, це {program}: програма зараз запущена.\n\n" : "";
        return Ask(
            $"Клавішу {name} зайняла інша програма",
            owner + $"Закрийте ту програму, і LocalShot сам займе {name} за кілька секунд. "
                + "Або виберіть для LocalShot іншу клавішу.\n\n"
                + "Знімок також можна зробити подвійним клацанням по значку LocalShot у треї.",
            "Вибрати іншу клавішу");
    }

    /// <summary>Повертає true, якщо користувач хоче відкрити параметри Windows.</summary>
    public static bool ExplainSnippingTool() => Ask(
        "PrtScn відкриває «Ножиці» Windows",
        "Щоб клавіша працювала в LocalShot, вимкніть у параметрах клавіатури Windows "
            + "відкриття захоплення екрана клавішею Print Screen.",
        "Відкрити параметри Windows");

    private static bool Ask(string heading, string text, string action)
    {
        var actionButton = new TaskDialogButton(action);
        var page = new TaskDialogPage
        {
            Caption = "LocalShot",
            Heading = heading,
            Text = text,
            Icon = TaskDialogIcon.Warning,
            Buttons = { actionButton, TaskDialogButton.Close },
        };
        return TaskDialog.ShowDialog(page) == actionButton;
    }

    private static string? FindKnownProgram()
    {
        foreach (var (process, name) in KnownPrograms)
        {
            var found = Process.GetProcessesByName(process);
            foreach (var item in found)
            {
                item.Dispose();
            }

            if (found.Length > 0)
            {
                return name;
            }
        }

        return null;
    }

    // Псевдонім запуску з'являється й зникає разом із пакетом «Ножиць» поточного користувача.
    private static bool IsSnippingToolInstalled() => File.Exists(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Microsoft\WindowsApps\SnippingTool.exe"));
}
