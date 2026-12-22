// src/LocalShot.Core/Storage/ScreenshotFileName.cs
using System.Globalization;
using LocalShot.Core.Settings;

namespace LocalShot.Core.Storage;

/// <summary>Імена файлів знімків: LocalShot_2026-12-22_21-01-35.png.</summary>
public static class ScreenshotFileName
{
    public static string Extension(ImageFileFormat format) => format == ImageFileFormat.Jpg ? ".jpg" : ".png";

    public static string Create(DateTime time, ImageFileFormat format) =>
        $"LocalShot_{time.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}{Extension(format)}";

    /// <summary>Вільний шлях у теці. Другий знімок за ту саму секунду отримує суфікс _2, а не затирає перший.</summary>
    public static string CreateUniquePath(string folder, DateTime time, ImageFileFormat format)
    {
        string path = Path.Combine(folder, Create(time, format));
        string stem = Path.GetFileNameWithoutExtension(path);
        for (int i = 2; File.Exists(path); i++)
        {
            path = Path.Combine(folder, $"{stem}_{i}{Extension(format)}");
        }

        return path;
    }
}
