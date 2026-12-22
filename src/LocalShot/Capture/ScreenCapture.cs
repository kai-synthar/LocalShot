// src/LocalShot/Capture/ScreenCapture.cs
using System.Drawing.Imaging;

namespace LocalShot.Capture;

/// <summary>Захоплення екрана. Обмеження GDI: на HDR-моніторі кольори можуть бути викривлені.</summary>
internal static class ScreenCapture
{
    /// <summary>Знімок області віртуального екрана через GDI. Координати можуть бути від'ємними.</summary>
    public static Bitmap CaptureArea(Rectangle area)
    {
        var bitmap = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
        try
        {
            using var g = Graphics.FromImage(bitmap);
            g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Знімок монітора з повноекранною програмою. Спершу Desktop Duplication: GDI для ігор
    /// часто повертає чорний кадр. Якщо DXGI недоступний (наприклад, у віддаленому сеансі), лишається GDI.
    /// </summary>
    public static Bitmap CaptureMonitor(Screen screen) =>
        DesktopDuplication.TryCapture(screen.DeviceName) ?? CaptureArea(screen.Bounds);
}
