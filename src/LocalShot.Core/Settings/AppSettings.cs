// src/LocalShot.Core/Settings/AppSettings.cs
using System.Drawing;
using LocalShot.Core.Annotations;
using LocalShot.Core.Storage;

namespace LocalShot.Core.Settings;

public enum ImageFileFormat
{
    Png,
    Jpg,
}

/// <summary>
/// Налаштування, що зберігаються між сесіями. Автозапуску тут немає навмисно:
/// єдине джерело істини для нього — ключ Run у реєстрі.
/// </summary>
public sealed record AppSettings
{
    public const int MinThickness = 1;
    public const int MaxThickness = 100;

    public HotkeyGesture Hotkey { get; init; } = HotkeyGesture.Default;

    /// <summary>Поверх повноекранної програми не показувати overlay, а одразу зняти весь монітор.</summary>
    public bool QuietModeInFullscreen { get; init; } = true;

    /// <summary>Дія «Копіювати» також пише файл у <see cref="SaveFolder"/> без діалогу.</summary>
    public bool AutoSaveOnCopy { get; init; } = true;

    public string SaveFolder { get; init; } = DefaultSaveFolder;

    /// <summary>Шаблон назви файлу; поля описує <see cref="ScreenshotFileName.Tokens"/>.</summary>
    public string FileNameTemplate { get; init; } = ScreenshotFileName.DefaultTemplate;

    public ImageFileFormat Format { get; init; } = ImageFileFormat.Png;

    public int JpegQuality { get; init; } = 92;

    public Color DrawColor { get; init; } = Color.FromArgb(229, 57, 53);

    public Color HighlighterColor { get; init; } = Color.FromArgb(255, 235, 59);

    public int DrawThickness { get; init; } = 3;

    public int HighlighterThickness { get; init; } = 20;

    public FontSpec TextFont { get; init; } = FontSpec.Default;

    public static string DefaultSaveFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");

    /// <summary>Файл можна змінити вручну, тому недопустимі значення замінюються, а не ламають запуск.</summary>
    public AppSettings Normalized() => this with
    {
        Hotkey = Hotkey is { IsValid: true } ? Hotkey : HotkeyGesture.Default,
        SaveFolder = string.IsNullOrWhiteSpace(SaveFolder) ? DefaultSaveFolder : SaveFolder,
        FileNameTemplate = string.IsNullOrWhiteSpace(FileNameTemplate)
            ? ScreenshotFileName.DefaultTemplate
            : FileNameTemplate.Trim(),
        Format = Enum.IsDefined(Format) ? Format : ImageFileFormat.Png,
        JpegQuality = Math.Clamp(JpegQuality, 1, 100),
        DrawThickness = Math.Clamp(DrawThickness, MinThickness, MaxThickness),
        HighlighterThickness = Math.Clamp(HighlighterThickness, MinThickness, MaxThickness),
        TextFont = TextFont is null || string.IsNullOrWhiteSpace(TextFont.Family)
            ? FontSpec.Default
            : TextFont with { SizePoints = Math.Clamp(TextFont.SizePoints, FontSpec.MinSize, FontSpec.MaxSize) },
    };
}
