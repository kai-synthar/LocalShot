// tests/LocalShot.Tests/TrayMenuTests.cs
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LocalShot.SystemIntegration;
using LocalShot.Tray;
using Color = System.Windows.Media.Color;
using MenuItem = System.Windows.Controls.MenuItem;

namespace LocalShot.Tests;

/// <summary>Меню розкладається в пам'яті й не показується, тому тест не забирає фокус.</summary>
public class TrayMenuTests
{
    private static readonly Color Accent = Color.FromRgb(0x35, 0x3F, 0x45);

    [Fact]
    public void ЗначкиОднаковіАРядкиКомпактні() => RunSta(() =>
    {
        var menu = CreateMenu(theme: null);

        var items = menu.Items.OfType<MenuItem>().ToList();
        Assert.Equal(4, items.Count);
        Assert.All(items, item => Assert.Equal(28, item.ActualHeight));

        // Напівжирний перший пункт не повинен передавати свою товщину значку.
        var icons = items.Select(item => Assert.IsType<TextBlock>(item.Icon)).ToList();
        Assert.All(icons, icon => Assert.Equal(FontWeights.Normal, icon.FontWeight));
        Assert.Single(icons.Select(icon => icon.FontSize).Distinct());
    });

    [Fact]
    public void МенюМаєТемуПанеліЗавдань() => RunSta(() =>
    {
        var light = CreateMenu(new TaskbarTheme(IsDark: false, Accent: null));
        SavePreview(light, "tray-menu-light.png");
        Assert.True(Brightness(light.Background) > 200);
        Assert.True(Brightness(light.Foreground) < 100);

        var dark = CreateMenu(new TaskbarTheme(IsDark: true, Accent: null));
        SavePreview(dark, "tray-menu-dark.png");
        Assert.True(Brightness(dark.Background) < 100);
        Assert.True(Brightness(dark.Foreground) > 200);

        var colored = CreateMenu(new TaskbarTheme(IsDark: true, Accent));
        SavePreview(colored, "tray-menu-accent.png");
        Assert.Equal(Accent, Assert.IsType<SolidColorBrush>(colored.Background).Color);

        // Після вимкнення кольору елементів у Windows меню має повернутися до нейтрального тла.
        colored.ApplyTheme(new TaskbarTheme(IsDark: true, Accent: null));
        Assert.Equal(Brightness(dark.Background), Brightness(colored.Background));
    });

    private static TrayMenu CreateMenu(TaskbarTheme? theme)
    {
        var menu = new TrayMenu(() => { }, () => { }, () => { }, () => { });
        menu.ApplyTheme(theme);
        menu.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        menu.Arrange(new Rect(menu.DesiredSize));
        menu.UpdateLayout();
        return menu;
    }

    private static int Brightness(System.Windows.Media.Brush brush)
    {
        var color = Assert.IsType<SolidColorBrush>(brush).Color;
        return (color.R + color.G + color.B) / 3;
    }

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        // Елементи WPF потребують STA, а xUnit запускає тести в MTA-потоках.
        var thread = new Thread(() => failure = Record.Exception(action));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    // Масштаб 1:1, щоб було видно саме ту растеризацію значків, яку бачить користувач.
    private static void SavePreview(TrayMenu menu, string name)
    {
        if (Environment.GetEnvironmentVariable("LOCALSHOT_PREVIEW_DIR") is not { Length: > 0 } folder)
        {
            return;
        }

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(menu.ActualWidth), (int)Math.Ceiling(menu.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(menu);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(folder, name));
        encoder.Save(file);
    }
}
