// tests/LocalShot.Tests/TaskbarThemeTests.cs
using LocalShot.SystemIntegration;
using Color = System.Windows.Media.Color;

namespace LocalShot.Tests;

public class TaskbarThemeTests
{
    private static readonly byte[] Palette =
        Convert.FromHexString("D8E7E800ADBCBF007C8E920069797E0059676D00353F45001319200048686000");

    [Fact]
    public void ТемнаПанельЗКольоромЕлементівМаєЇїВідтінок() => Assert.Equal(
        new TaskbarTheme(IsDark: true, Color.FromRgb(0x35, 0x3F, 0x45)), TaskbarTheme.FromRegistry(0, 1, Palette));

    [Fact]
    public void БезКольоруЕлементівТемнаПанельНейтральна() =>
        Assert.Equal(new TaskbarTheme(IsDark: true, Accent: null), TaskbarTheme.FromRegistry(0, 0, Palette));

    [Fact]
    public void ПошкодженаПалітраНеЛамаєМеню() =>
        Assert.Equal(new TaskbarTheme(IsDark: true, Accent: null), TaskbarTheme.FromRegistry(0, 1, [1, 2, 3]));

    [Fact]
    public void СвітлаПанельНеФарбується() =>
        Assert.Equal(new TaskbarTheme(IsDark: false, Accent: null), TaskbarTheme.FromRegistry(1, 1, Palette));

    [Fact]
    public void БезЗначенняПанельСвітла() =>
        Assert.Equal(new TaskbarTheme(IsDark: false, Accent: null), TaskbarTheme.FromRegistry(null, null, null));
}
