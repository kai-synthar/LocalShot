// tests/LocalShot.Tests/SettingsFormTests.cs
using LocalShot.Core.Annotations;
using LocalShot.Core.Settings;
using LocalShot.Settings;

namespace LocalShot.Tests;

/// <summary>Вікно створюється, але не показується, тому тест не забирає фокус.</summary>
public class SettingsFormTests
{
    [Fact]
    public void ЗбереженняБезЗмінНеЗмінюєНалаштувань() => RunSta(() =>
    {
        var settings = new AppSettings
        {
            Hotkey = new(HotkeyModifiers.Control, 0x78),
            QuietModeInFullscreen = false,
            AutoSaveOnCopy = false,
            SaveFolder = @"C:\Знімки",
            Format = ImageFileFormat.Jpg,
            JpegQuality = 77,
            DrawThickness = 9,
            HighlighterThickness = 33,
            TextFont = new FontSpec("Arial", 30, Bold: true),
        };
        using var form = new SettingsForm(settings, autostart: true);
        Assert.Equal(settings, form.Result);
        Assert.True(form.AutostartRequested);
    });

    // Контроли WinForms потребують STA, а xUnit запускає тести в MTA-потоках.
    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                failure = e;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw new InvalidOperationException("Помилка у STA-потоці.", failure);
        }
    }
}
