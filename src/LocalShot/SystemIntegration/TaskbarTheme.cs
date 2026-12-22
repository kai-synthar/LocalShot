// src/LocalShot/SystemIntegration/TaskbarTheme.cs
using Microsoft.Win32;
using Color = System.Windows.Media.Color;

namespace LocalShot.SystemIntegration;

/// <summary>
/// Вигляд панелі завдань і системних меню. У Windows це окремий параметр («режим Windows»), який може не збігатися
/// з темою програм («режим програм»): ThemeMode="System" у WPF зважає лише на другий.
/// </summary>
/// <param name="IsDark">Чи темна панель завдань.</param>
/// <param name="Accent">Колір панелі, якщо в Windows увімкнено колір елементів для неї; інакше null.</param>
internal readonly record struct TaskbarTheme(bool IsDark, Color? Accent)
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";

    // AccentPalette містить вісім відтінків RGBx від світлого до темного; панель завдань має шостий.
    private const int TaskbarShadeOffset = 5 * 4;

    public static TaskbarTheme Read()
    {
        using var personalize = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        using var accent = Registry.CurrentUser.OpenSubKey(AccentKey);
        return FromRegistry(
            personalize?.GetValue("SystemUsesLightTheme") as int?,
            personalize?.GetValue("ColorPrevalence") as int?,
            accent?.GetValue("AccentPalette") as byte[]);
    }

    /// <summary>Відсутнє значення означає типову для Windows 11 світлу панель без кольору елементів.</summary>
    internal static TaskbarTheme FromRegistry(int? systemUsesLightTheme, int? colorPrevalence, byte[]? palette)
    {
        // Світлу панель Windows не фарбує, навіть якщо ColorPrevalence лишився ввімкненим.
        if (systemUsesLightTheme is not 0)
        {
            return new(IsDark: false, Accent: null);
        }

        // Формат палітри не задокументовано, тому за надто короткого значення меню лишається нейтрально темним.
        bool colored = colorPrevalence is > 0 && palette?.Length >= TaskbarShadeOffset + 4;
        return new(IsDark: true, colored
            ? Color.FromRgb(palette![TaskbarShadeOffset], palette[TaskbarShadeOffset + 1], palette[TaskbarShadeOffset + 2])
            : null);
    }
}
