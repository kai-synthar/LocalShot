// src/LocalShot/Rendering/AnnotationRenderer.cs
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using LocalShot.Core.Annotations;

namespace LocalShot.Rendering;

/// <summary>
/// Малює об'єкти на знімку. Той самий код обслуговує і попередній перегляд, і фінальне зображення,
/// тому збережений файл завжди збігається з тим, що було на екрані.
/// </summary>
internal static class AnnotationRenderer
{
    /// <summary>
    /// Перебудовує <paramref name="area"/> у <paramref name="target"/>: чистий знімок, а поверх нього об'єкти.
    /// Обидва зображення мають однаковий розмір і систему координат.
    /// </summary>
    public static void Compose(Bitmap source, Bitmap target, Rectangle area, AnnotationDocument document, Annotation? live)
    {
        area.Intersect(new Rectangle(Point.Empty, target.Size));
        if (area.IsEmpty)
        {
            return;
        }

        using (var g = Graphics.FromImage(target))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(source, area, area, GraphicsUnit.Pixel);
        }

        foreach (var annotation in document.InRenderOrder(area, live))
        {
            if (annotation is HighlighterAnnotation highlighter)
            {
                DrawHighlighter(target, highlighter, area);
                continue;
            }

            using var g = Graphics.FromImage(target);
            g.SetClip(area);
            Draw(g, annotation);
        }
    }

    /// <summary>
    /// Чи темне тло навколо точки. Від цього залежить режим змішування маркера.
    /// </summary>
    public static unsafe bool IsDark(Bitmap source, Point center)
    {
        var area = Rectangle.Intersect(
            new Rectangle(center.X - 24, center.Y - 12, 48, 24), new Rectangle(Point.Empty, source.Size));
        if (area.IsEmpty)
        {
            return false;
        }

        long sum = 0;
        var data = source.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        for (int y = 0; y < area.Height; y++)
        {
            byte* p = (byte*)data.Scan0 + (long)y * data.Stride;
            for (int x = 0; x < area.Width; x++, p += 4)
            {
                sum += (p[0] * 114 + p[1] * 587 + p[2] * 299) / 1000;
            }
        }

        source.UnlockBits(data);
        return sum / (area.Width * area.Height) < 96;
    }

    public static Size MeasureText(string text, Font font)
    {
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var format = CreateTextFormat();
        return Size.Ceiling(g.MeasureString(text, font, PointF.Empty, format));
    }

    private static void Draw(Graphics g, Annotation annotation)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        switch (annotation)
        {
            case PencilAnnotation pencil:
                DrawStroke(g, pencil.Points, pencil.Color, pencil.Thickness, LineCap.Round);
                break;
            case ShapeAnnotation shape:
                DrawShape(g, shape);
                break;
            case TextAnnotation text:
                DrawText(g, text);
                break;
        }
    }

    private static void DrawStroke(Graphics g, IReadOnlyList<Point> points, Color color, int thickness, LineCap cap)
    {
        // Центр пікселя має координату +0.5, бо PixelOffsetMode.Half рахує від кута пікселя.
        var path = points.Select(Center).ToArray();
        if (path.Length == 1)
        {
            // Одиночний клік має лишити крапку, а GDI+ лінію нульової довжини не малює.
            using var brush = new SolidBrush(color);
            float r = thickness / 2f;
            var box = new RectangleF(path[0].X - r, path[0].Y - r, thickness, thickness);
            if (cap == LineCap.Round)
            {
                g.FillEllipse(brush, box);
            }
            else
            {
                g.FillRectangle(brush, box);
            }

            return;
        }

        using var pen = new Pen(color, thickness) { StartCap = cap, EndCap = cap, LineJoin = LineJoin.Round };
        g.DrawLines(pen, path);
    }

    private static void DrawShape(Graphics g, ShapeAnnotation shape)
    {
        PointF start = Center(shape.Start), end = Center(shape.End);
        using var pen = new Pen(shape.Color, shape.Thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        var box = RectangleF.FromLTRB(
            Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
        switch (shape.Kind)
        {
            case ToolKind.Line:
                g.DrawLine(pen, start, end);
                break;
            case ToolKind.Arrow:
                DrawArrow(g, pen, start, end, shape.Thickness);
                break;
            case ToolKind.Rectangle:
                // Прямі кути без згладжування: сторони рівно в піксельній сітці.
                pen.LineJoin = LineJoin.Miter;
                g.SmoothingMode = SmoothingMode.None;
                g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
                break;
            case ToolKind.Ellipse:
                g.DrawEllipse(pen, box);
                break;
        }
    }

    private static void DrawArrow(Graphics g, Pen pen, PointF start, PointF end, int thickness)
    {
        float dx = end.X - start.X, dy = end.Y - start.Y;
        float length = MathF.Sqrt(dx * dx + dy * dy);
        if (length < 1)
        {
            return;
        }

        // На короткій стрілці вістря зменшується, щоб не бути довшим за неї.
        float head = Math.Min(ShapeAnnotation.ArrowHeadLength(thickness), length);
        float half = head * 0.4f;
        float ux = dx / length, uy = dy / length;
        var neck = new PointF(end.X - ux * head, end.Y - uy * head);

        // Лінія закінчується всередині вістря, інакше її округлий кінець виступив би за гостре.
        pen.EndCap = LineCap.Flat;
        g.DrawLine(pen, start, new PointF(end.X - ux * head * 0.8f, end.Y - uy * head * 0.8f));
        using var brush = new SolidBrush(pen.Color);
        g.FillPolygon(brush,
        [
            end,
            new PointF(neck.X - uy * half, neck.Y + ux * half),
            new PointF(neck.X + uy * half, neck.Y - ux * half),
        ]);
    }

    private static void DrawText(Graphics g, TextAnnotation text)
    {
        // Без ClearType: кольорова бахрома добре виглядає лише на тому моніторі, де зроблено знімок.
        g.PixelOffsetMode = PixelOffsetMode.Default;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        using var font = FontFactory.Create(text.Font, text.FontPixelSize);
        using var brush = new SolidBrush(text.Color);
        using var format = CreateTextFormat();
        g.DrawString(text.Text, font, brush, text.Location, format);
    }

    /// <summary>
    /// GDI+ не вміє Multiply, тому мазок малюється в окрему маску, а пікселі змішуються вручну.
    /// Маска на весь мазок одразу: місця, де він перетинає сам себе, не темнішають.
    /// </summary>
    private static unsafe void DrawHighlighter(Bitmap target, HighlighterAnnotation stroke, Rectangle area)
    {
        var region = Rectangle.Intersect(stroke.Bounds, area);
        if (region.IsEmpty)
        {
            return;
        }

        // Нейтральне тло маски: білий для Multiply, чорний для Screen. Краї мазка плавно переходять у нього.
        var (background, ink) = stroke.OnDarkBackground
            ? (Color.Black, Color.FromArgb(stroke.Color.R * 45 / 100, stroke.Color.G * 45 / 100, stroke.Color.B * 45 / 100))
            : (Color.White, Color.FromArgb(255, stroke.Color));

        using var mask = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(mask))
        {
            g.Clear(background);
            g.TranslateTransform(-region.X, -region.Y);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            DrawStroke(g, stroke.Points, ink, stroke.Thickness, LineCap.Square);
        }

        var maskData = mask.LockBits(new(Point.Empty, mask.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
        var targetData = target.LockBits(region, ImageLockMode.ReadWrite, PixelFormat.Format32bppRgb);
        for (int y = 0; y < region.Height; y++)
        {
            byte* m = (byte*)maskData.Scan0 + (long)y * maskData.Stride;
            byte* t = (byte*)targetData.Scan0 + (long)y * targetData.Stride;
            for (int i = 0; i < region.Width * 4; i++)
            {
                t[i] = stroke.OnDarkBackground
                    ? (byte)(255 - (255 - t[i]) * (255 - m[i]) / 255)
                    : (byte)(t[i] * m[i] / 255);
            }
        }

        target.UnlockBits(targetData);
        mask.UnlockBits(maskData);
    }

    private static PointF Center(Point p) => new(p.X + 0.5f, p.Y + 0.5f);

    private static StringFormat CreateTextFormat()
    {
        var format = new StringFormat(StringFormat.GenericTypographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip;
        return format;
    }
}
