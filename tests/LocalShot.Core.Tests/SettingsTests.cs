// tests/LocalShot.Core.Tests/SettingsTests.cs
using System.Drawing;
using LocalShot.Core.Annotations;
using LocalShot.Core.Settings;
using LocalShot.Core.Storage;

namespace LocalShot.Core.Tests;

public sealed class SettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("LocalShotTests").FullName;

    private string FilePath => Path.Combine(_folder, "nested", "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ЗбереженняЙЧитанняПовертаютьТеСаме()
    {
        var settings = new AppSettings
        {
            Hotkey = new(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x53),
            DrawColor = Color.FromArgb(1, 2, 3),
            Format = ImageFileFormat.Jpg,
            TextFont = new FontSpec("Consolas", 48.5f, Bold: true),
            SaveFolder = _folder,
        };
        var store = new SettingsStore(FilePath);
        store.Save(settings);
        Assert.Equal(settings, store.Load());
        Assert.Contains("#010203", File.ReadAllText(FilePath));
    }

    [Fact]
    public void ВідсутнійФайлДаєТиповіЗначення() => Assert.Equal(new AppSettings(), new SettingsStore(FilePath).Load());

    [Theory]
    [InlineData("{ не json")]
    [InlineData("{\"DrawColor\":\"red\"}")]
    public void ПошкодженийФайлНеЛамаєЗапускІЗберігаєтьсяПоруч(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);
        Assert.Equal(new AppSettings(), new SettingsStore(FilePath).Load());
        Assert.Equal(content, File.ReadAllText(FilePath + ".bad"));
    }

    [Fact]
    public void НедопустиміЗначенняВиправляються()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath,
            """{"DrawThickness":-5,"JpegQuality":900,"SaveFolder":"","TextFont":null,"Hotkey":{"Modifiers":"None","VirtualKey":65}}""");
        var s = new SettingsStore(FilePath).Load();
        Assert.Equal(1, s.DrawThickness);
        Assert.Equal(100, s.JpegQuality);
        Assert.Equal(AppSettings.DefaultSaveFolder, s.SaveFolder);
        Assert.Equal(FontSpec.Default, s.TextFont);
        Assert.Equal(HotkeyGesture.Default, s.Hotkey);
    }

    [Theory]
    [InlineData(HotkeyModifiers.None, 0x2C, true)]
    [InlineData(HotkeyModifiers.None, 0x78, true)]
    [InlineData(HotkeyModifiers.None, 0x41, false)]
    [InlineData(HotkeyModifiers.Shift, 0x41, false)]
    [InlineData(HotkeyModifiers.Control, 0x41, true)]
    public void ХоткейНеМожеВідібратиЗвичайнуКлавішу(HotkeyModifiers modifiers, int key, bool valid) =>
        Assert.Equal(valid, new HotkeyGesture(modifiers, key).IsValid);

    [Fact]
    public void ЗнімкиЗаОднуСекундуНеЗатираютьОдинОдного()
    {
        var time = new DateTime(2026, 12, 22, 21, 1, 35);
        string first = ScreenshotFileName.CreateUniquePath(_folder, null, time, new(10, 20), ImageFileFormat.Png);
        Assert.Equal("LocalShot_2026-12-22_21-01-35.png", Path.GetFileName(first));
        File.WriteAllText(first, "");
        Assert.Equal("LocalShot_2026-12-22_21-01-35_2.png",
            Path.GetFileName(ScreenshotFileName.CreateUniquePath(_folder, null, time, new(10, 20), ImageFileFormat.Png)));
    }

    [Theory]
    [InlineData("Знімок {рік}.{місяць}.{день} {ширина}x{висота}", "Знімок 2026.12.22 1920x1080")]
    [InlineData("{дата} {час}", "2026-12-22 21-01-35")]
    [InlineData("a/b:c?", "a_b_c_")]
    [InlineData("{невідоме}", "{невідоме}")]
    [InlineData("  ...  ", "LocalShot_2026-12-22_21-01-35")]
    [InlineData("назва. ", "назва")]
    [InlineData("con", "_con")]
    [InlineData("nul.txt", "_nul.txt")]
    public void ШаблонДаєДопустимуНазву(string template, string expected) => Assert.Equal(
        expected, ScreenshotFileName.CreateStem(template, new(2026, 12, 22, 21, 1, 35), new(1920, 1080)));

    [Fact]
    public void УсіПоляЗПоясненьПідставляються() => Assert.All(
        ScreenshotFileName.Tokens,
        t => Assert.DoesNotContain("{", ScreenshotFileName.CreateStem(t.Token, DateTime.Now, new(1, 2))));
}
