// tests/LocalShot.Core.Tests/GeometryTests.cs
using System.Drawing;
using LocalShot.Core.Geometry;

namespace LocalShot.Core.Tests;

public class GeometryTests
{
    private static readonly Rectangle Screen = new(0, 0, 1920, 1080);

    [Theory]
    [InlineData(100, 8, 100, 0)]
    [InlineData(-100, 8, -100, 0)]
    [InlineData(5, 90, 0, 90)]
    [InlineData(5, -90, 0, -90)]
    [InlineData(100, 90, 95, 95)]
    [InlineData(-100, 90, -95, 95)]
    [InlineData(0, 0, 0, 0)]
    public void Snap_ОбираєНайближчийНапрям(int x, int y, int expectedX, int expectedY) =>
        Assert.Equal(new Point(expectedX + 10, expectedY + 20), AngleSnap.Snap(new(10, 20), new(x + 10, y + 20)));

    [Fact]
    public void FromPoints_НеЗалежитьВідНапрямуІОбрізаєтьсяЕкраном()
    {
        Assert.Equal(new Rectangle(10, 20, 91, 81), SelectionGeometry.FromPoints(new(100, 100), new(10, 20), Screen));
        Assert.Equal(new Rectangle(0, 0, 11, 11), SelectionGeometry.FromPoints(new(-50, -50), new(10, 10), Screen));
    }

    [Fact]
    public void HitTest_ЗнаходитьУсіВісімРучок()
    {
        var s = new Rectangle(100, 100, 200, 100);
        foreach (var handle in SelectionGeometry.AllHandles)
        {
            Assert.Equal(handle, SelectionGeometry.HitTest(s, SelectionGeometry.HandleCenter(s, handle), 5));
        }

        Assert.Equal(SelectionHandle.None, SelectionGeometry.HitTest(s, new(150, 130), 5));
    }

    [Fact]
    public void Resize_СторонуМожнаПротягнутиЧерезПротилежну()
    {
        var s = new Rectangle(100, 100, 50, 50);
        Assert.Equal(new Rectangle(149, 100, 52, 50),
            SelectionGeometry.Resize(s, SelectionHandle.Left, new(100, 0), Screen));
        Assert.Equal(new Rectangle(100, 100, 60, 50),
            SelectionGeometry.Resize(s, SelectionHandle.Right, new(10, 99), Screen));
    }

    [Fact]
    public void Move_ЛишаєРамкуНаЕкрані() => Assert.Equal(
        new Rectangle(1820, 0, 100, 100),
        SelectionGeometry.Move(new(500, 500, 100, 100), new(9999, -9999), Screen));

    [Theory]
    [InlineData(0, 0, 1920, 1080, 1.0)]
    [InlineData(-2560, -300, 2560, 1440, 1.5)] // Монітор ліворуч і вище основного.
    [InlineData(1920, 0, 3840, 2160, 2.0)]
    [InlineData(0, 0, 1366, 768, 1.0)]
    public void Arrange_ПанеліЗавждиНаМоніторіЙНеПерекриваються(int x, int y, int w, int h, double scale)
    {
        var monitor = new Rectangle(x, y, w, h);
        Size S(int a, int b) => new((int)(a * scale), (int)(b * scale));
        var random = new Random(42);
        for (int i = 0; i < 1500; i++)
        {
            var selection = i == 0 ? monitor : SelectionGeometry.FromPoints(
                new(x + random.Next(w), y + random.Next(h)), new(x + random.Next(w), y + random.Next(h)), monitor);
            var p = PanelLayout.Arrange(selection, monitor, S(38, 262), S(424, 38), 6);

            Assert.All([p.Tools, p.Bar], r => Assert.True(monitor.Contains(r), $"{selection}: {r}"));
            Assert.False(p.Tools.IntersectsWith(p.Bar), $"{selection}: {p}");
        }
    }

    [Theory]
    [InlineData(100, 100, 600, 400, 706, 506, false)] // Більше місця праворуч і знизу.
    [InlineData(1200, 600, 600, 400, 1156, 556, true)] // Більше місця ліворуч і зверху.
    public void Arrange_ПанеліВпритулЗБокуДеБільшеМісця(
        int x, int y, int w, int h, int toolsX, int barY, bool onLeft)
    {
        var p = PanelLayout.Arrange(new(x, y, w, h), Screen, new(38, 262), new(424, 38), 6);
        Assert.Equal((toolsX, barY, onLeft), (p.Tools.X, p.Bar.Y, p.ToolsOnLeft));
    }

    [Fact]
    public void Arrange_НаВесьЕкранОбидвіПанеліВСерединіБіляОдногоКута()
    {
        var p = PanelLayout.Arrange(Screen, Screen, new(38, 262), new(424, 38), 6);
        Assert.Equal(new Rectangle(1920 - 6 - 38, 1080 - 6 - 262, 38, 262), p.Tools);
        Assert.Equal(new Point(p.Tools.Left - 6, p.Tools.Bottom), new Point(p.Bar.Right, p.Bar.Bottom));
    }
}
