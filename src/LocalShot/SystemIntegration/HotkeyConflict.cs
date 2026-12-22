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

    /// <summary>Чи відкриває Windows за клавішею PrtScn власне «Захоплення фрагмента екрана».</summary>
    public static bool WithWindowsCapture(HotkeyGesture gesture)
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Keyboard");
        return IsTakenByWindows(
            gesture, key?.GetValue("PrintScreenKeyForSnippingEnabled") as int?, Environment.OSVersion.Version.Build);
    }

    /// <summary>
    /// Поки користувач не чіпав перемикач, значення в реєстрі немає, а нові збірки Windows 11 вважають його ввімкненим.
    /// Наявність програми «Ножиці» нічого не доводить: захоплення працює і без неї, як частина самої Windows.
    /// </summary>
    internal static bool IsTakenByWindows(HotkeyGesture gesture, int? registryValue, int windowsBuild) =>
        gesture == HotkeyGesture.Default && (registryValue is { } value ? value != 0 : windowsBuild >= 22621);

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
        string name = HotkeyText.Describe(gesture);
        string owner = FindKnownProgram() is { } program ? $"Імовірно, це {program}: програма зараз запущена.\n\n" : "";
        return Ask(
            $"Клавішу {name} зайняла інша програма",
            owner + $"Закрийте ту програму, і LocalShot сам займе {name} за кілька секунд. "
                + "Або виберіть для LocalShot іншу клавішу.\n\n"
                + "Знімок також можна зробити подвійним клацанням по значку LocalShot у треї.",
            "Вибрати іншу клавішу");
    }

    /// <summary>Повертає true, якщо користувач хоче відкрити параметри Windows.</summary>
    public static bool ExplainWindowsCapture() => Ask(
        "PrtScn відкриває захоплення екрана Windows",
        "Поки це ввімкнено, замість LocalShot з'являється смужка Windows із кнопками.\n\n"
            + "Натисніть «Відкрити параметри Windows»: відкриється сторінка «Клавіатура». "
            + "Вимкніть на ній перемикач, у назві якого є Print Screen.",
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
}
