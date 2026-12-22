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
            var p = PanelLayout.Arrange(selection, monitor, S(40, 300), S(120, 40), S(420, 40), 6);

            Assert.All([p.Tools, p.Actions, p.Options], r => Assert.True(monitor.Contains(r), $"{selection}: {r}"));
            Assert.False(p.Tools.IntersectsWith(p.Actions), $"{selection}: {p}");
            Assert.False(p.Tools.IntersectsWith(p.Options), $"{selection}: {p}");
            Assert.False(p.Actions.IntersectsWith(p.Options), $"{selection}: {p}");
        }
    }

    [Fact]
    public void Arrange_ЗаДостатньогоМісцяПанеліПозаРамкою()
    {
        var s = new Rectangle(500, 400, 600, 300);
        var p = PanelLayout.Arrange(s, Screen, new(40, 300), new(120, 40), new(420, 40), 6);
        Assert.Equal(s.Right + 6, p.Tools.Left);
        Assert.Equal(s.Bottom + 6, p.Actions.Top);
        Assert.Equal(p.Actions.Bottom + 6, p.Options.Top);
    }
}
