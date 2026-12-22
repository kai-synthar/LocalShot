// tests/LocalShot.Tests/RenderingTests.cs
using System.Drawing.Imaging;
using LocalShot.Core.Annotations;
using LocalShot.Core.Settings;
using LocalShot.Output;
using LocalShot.Overlay;
using LocalShot.Rendering;

namespace LocalShot.Tests;

/// <summary>Малювання в пам'яті: жодне вікно не показується, буфер обміну й екран не використовуються.</summary>
public class RenderingTests
{
    private static readonly Color Yellow = Color.FromArgb(255, 235, 59);

    [Fact]
    public void Маркер_НаСвітломуТліНеБлякнеТекст()
    {
        using var source = Filled(Color.White);
        source.SetPixel(50, 50, Color.Black);
        using var result = Compose(source, new HighlighterAnnotation(Yellow, 20, [new(20, 50), new(80, 50)], false));
        Assert.Equal(Yellow.ToArgb(), result.GetPixel(40, 50).ToArgb());
        Assert.Equal(Color.Black.ToArgb(), result.GetPixel(50, 50).ToArgb());
        Assert.Equal(Color.White.ToArgb(), result.GetPixel(40, 80).ToArgb());
    }

    [Fact]
    public void Маркер_НаТемномуТліВидноІБілийТекстЛишаєтьсяБілим()
    {
        using var source = Filled(Color.FromArgb(20, 20, 20));
        source.SetPixel(50, 50, Color.White);
        Assert.True(AnnotationRenderer.IsDark(source, new(50, 50)));
        using var result = Compose(source, new HighlighterAnnotation(Yellow, 20, [new(20, 50), new(80, 50)], true));
        Assert.True(result.GetPixel(40, 50).R > 100);
        Assert.Equal(Color.White.ToArgb(), result.GetPixel(50, 50).ToArgb());
    }

    [Fact]
    public void Скасування_ПовертаєЗнімокПіксельУПіксель()
    {
        using var source = Filled(Color.CornflowerBlue);
        Annotation[] all =
        [
            new PencilAnnotation(Color.Red, 9, [new(10, 10), new(60, 70), new(90, 20)]),
            new HighlighterAnnotation(Yellow, 30, [new(20, 20), new(70, 80)], false),
            new ShapeAnnotation(ToolKind.Arrow, Color.Red, 8, new(20, 80), new(75, 25)),
            new ShapeAnnotation(ToolKind.Rectangle, Color.Red, 7, new(20, 20), new(70, 60)),
            new ShapeAnnotation(ToolKind.Ellipse, Color.Red, 7, new(20, 20), new(70, 60)),
            Text("Їжак", new(10, 40)),
        ];
        foreach (var annotation in all)
        {
            // Перевіряє й Bounds: якби фігура виходила за них, після Undo лишився б слід.
            var document = new AnnotationDocument();
            document.Add(annotation);
            using var target = (Bitmap)source.Clone();
            AnnotationRenderer.Compose(source, target, new(0, 0, 100, 100), document, null);
            Assert.False(Same(source, target), annotation.GetType().Name);
            document.Undo();
            AnnotationRenderer.Compose(source, target, annotation.Bounds, document, null);
            Assert.True(Same(source, target), annotation.ToString());
        }
    }

    [Theory]
    [InlineData(ImageFileFormat.Png, new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData(ImageFileFormat.Jpg, new byte[] { 0xFF, 0xD8, 0xFF })]
    public void Збереження_СтворюєТекуЙФайлПотрібногоФормату(ImageFileFormat format, byte[] signature)
    {
        string root = Directory.CreateTempSubdirectory("LocalShotTests").FullName;
        try
        {
            using var image = Filled(Color.Teal);
            string path = ImageExporter.SaveToFolder(
                image, new AppSettings { SaveFolder = Path.Combine(root, "нова тека"), Format = format });
            Assert.Equal(signature, File.ReadAllBytes(path)[..signature.Length]);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Overlay_РезультатМаєЛишеВмістРамки()
    {
        var screen = new Rectangle(0, 0, 1000, 700);
        using var form = new OverlayForm(DemoScreen(screen.Size), screen, new AppSettings(), _ => { });
        form.SetSelection(new(200, 120, 500, 300));
        form.AddAnnotation(new HighlighterAnnotation(Yellow, 22, [new(230, 171), new(520, 171)], false));
        form.AddAnnotation(new ShapeAnnotation(ToolKind.Arrow, Color.Red, 4, new(600, 380), new(470, 260)));
        form.AddAnnotation(new ShapeAnnotation(ToolKind.Rectangle, Color.Red, 3, new(230, 220), new(450, 270)));
        form.AddAnnotation(Text("Перевірка тексту", new(240, 320)));
        form.SelectTool(ToolKind.Arrow);

        using var result = form.CreateResult();
        Assert.Equal(new Size(500, 300), result.Size);
        Assert.Equal(Color.White.ToArgb(), result.GetPixel(499, 25).ToArgb()); // Порожнє місце між рядками.

        using var preview = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(preview))
        {
            form.PaintTo(g, screen);
        }

        // За цією змінною тест лишає зображення для огляду вигляду людиною.
        if (Environment.GetEnvironmentVariable("LOCALSHOT_PREVIEW_DIR") is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
            preview.Save(Path.Combine(folder, "overlay.png"), ImageFormat.Png);
            result.Save(Path.Combine(folder, "result.png"), ImageFormat.Png);
        }
    }

    private static TextAnnotation Text(string text, Point location)
    {
        var spec = new FontSpec("Segoe UI", 18);
        float pixels = spec.ToPixels(96);
        using var font = FontFactory.Create(spec, pixels);
        var size = AnnotationRenderer.MeasureText(text, font);
        return new(Color.Red, text, location, size + new Size((int)(pixels / 2), 0), spec, pixels);
    }

    private static Bitmap DemoScreen(Size size)
    {
        var bitmap = Filled(Color.White, size);
        using var g = Graphics.FromImage(bitmap);
        using var font = new Font("Segoe UI", 20, GraphicsUnit.Pixel);
        for (int y = 10; y < size.Height; y += 50)
        {
            g.DrawString("Приклад тексту на екрані для перевірки LocalShot, рядок " + y, font, Brushes.Black, 60, y);
        }

        return bitmap;
    }

    private static Bitmap Filled(Color color, Size? size = null)
    {
        var s = size ?? new Size(100, 100);
        var bitmap = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppRgb);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(color);
        return bitmap;
    }

    private static Bitmap Compose(Bitmap source, Annotation annotation)
    {
        var document = new AnnotationDocument();
        document.Add(annotation);
        var target = (Bitmap)source.Clone();
        AnnotationRenderer.Compose(source, target, new(Point.Empty, source.Size), document, null);
        return target;
    }

    private static bool Same(Bitmap a, Bitmap b)
    {
        for (int y = 0; y < a.Height; y++)
        {
            for (int x = 0; x < a.Width; x++)
            {
                if (a.GetPixel(x, y) != b.GetPixel(x, y))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
