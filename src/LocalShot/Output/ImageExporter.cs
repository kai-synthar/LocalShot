// src/LocalShot/Output/ImageExporter.cs
using System.Drawing.Imaging;
using LocalShot.Core.Settings;
using LocalShot.Core.Storage;

namespace LocalShot.Output;

/// <summary>Єдине місце, де знімок залишає пам'ять програми: файл або буфер обміну.</summary>
internal static class ImageExporter
{
    public static void Save(Bitmap image, string path, ImageFileFormat format, int jpegQuality)
    {
        if (format == ImageFileFormat.Png)
        {
            image.Save(path, ImageFormat.Png);
            return;
        }

        var encoder = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, (long)jpegQuality);
        image.Save(path, encoder, parameters);
    }

    /// <summary>Зберігає без діалогу в теку з налаштувань і повертає шлях.</summary>
    public static string SaveToFolder(Bitmap image, AppSettings settings)
    {
        Directory.CreateDirectory(settings.SaveFolder);
        string path = ScreenshotFileName.CreateUniquePath(
            settings.SaveFolder, settings.FileNameTemplate, DateTime.Now, image.Size, settings.Format);
        Save(image, path, settings.Format, settings.JpegQuality);
        return path;
    }

    /// <summary>
    /// Буфер може бути зайнятий іншою програмою, тому є повтори.
    /// copy: true лишає знімок доступним і після виходу з LocalShot.
    /// </summary>
    public static void CopyToClipboard(Bitmap image)
    {
        var data = new DataObject();
        data.SetData(DataFormats.Bitmap, autoConvert: true, image);
        Clipboard.SetDataObject(data, copy: true, retryTimes: 10, retryDelay: 50);
    }
}
