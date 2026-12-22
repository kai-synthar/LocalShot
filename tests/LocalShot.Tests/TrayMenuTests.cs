// tests/LocalShot.Tests/TrayMenuTests.cs
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LocalShot.Tray;
using MenuItem = System.Windows.Controls.MenuItem;

namespace LocalShot.Tests;

/// <summary>Меню розкладається в пам'яті й не показується, тому тест не забирає фокус.</summary>
public class TrayMenuTests
{
    [Fact]
    public void ЗначкиОднаковіАРядкиКомпактні()
    {
        Exception? failure = null;
        // Елементи WPF потребують STA, а xUnit запускає тести в MTA-потоках.
        var thread = new Thread(() => failure = Record.Exception(Check));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    private static void Check()
    {
        var menu = new TrayMenu(() => { }, () => { }, () => { }, () => { });
        menu.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        menu.Arrange(new Rect(menu.DesiredSize));
        menu.UpdateLayout();

        var items = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(4, items.Count);
        Assert.All(items, item => Assert.Equal(28, item.ActualHeight));

        // Напівжирний перший пункт не повинен передавати свою товщину значку.
        var icons = items.Select(item => Assert.IsType<TextBlock>(item.Icon)).ToList();
        Assert.All(icons, icon => Assert.Equal(FontWeights.Normal, icon.FontWeight));
        Assert.Single(icons.Select(icon => icon.FontSize).Distinct());

        if (Environment.GetEnvironmentVariable("LOCALSHOT_PREVIEW_DIR") is { Length: > 0 } folder)
        {
            SavePreview(menu, Path.Combine(folder, "tray-menu.png"));
        }
    }

    // Масштаб 1:1, щоб було видно саме ту растеризацію значків, яку бачить користувач.
    private static void SavePreview(TrayMenu menu, string path)
    {
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(menu.ActualWidth), (int)Math.Ceiling(menu.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(menu);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
