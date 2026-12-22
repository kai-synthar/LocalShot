// src/LocalShot.Core/Annotations/Annotation.cs
using System.Drawing;

namespace LocalShot.Core.Annotations;

/// <summary>
/// Незмінний об'єкт малюнка. Координати задані в пікселях знімка віртуального екрана, а не рамки,
/// тому зміна рамки після малювання не зсуває вже намальоване.
/// </summary>
public abstract record Annotation(Color Color)
{
    /// <summary>Область, яку треба перемалювати, з запасом на товщину та згладжування.</summary>
    public abstract Rectangle Bounds { get; }

    protected static Rectangle BoundsOf(IEnumerable<Point> points, int padding)
    {
        int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
        foreach (var p in points)
        {
            left = Math.Min(left, p.X);
            top = Math.Min(top, p.Y);
            right = Math.Max(right, p.X);
            bottom = Math.Max(bottom, p.Y);
        }

        return left == int.MaxValue
            ? Rectangle.Empty
            : Rectangle.FromLTRB(left - padding, top - padding, right + padding + 1, bottom + padding + 1);
    }
}

/// <summary>Вільний штрих олівцем.</summary>
public sealed record PencilAnnotation(Color Color, int Thickness, IReadOnlyList<Point> Points) : Annotation(Color)
{
    public override Rectangle Bounds => BoundsOf(Points, Thickness / 2 + 2);
}

/// <summary>
/// Мазок маркера. <paramref name="OnDarkBackground"/> визначається один раз на початку мазка:
/// на світлому тлі працює змішування Multiply, а на темному воно непомітне, тому там потрібен Screen.
/// </summary>
public sealed record HighlighterAnnotation(
    Color Color, int Thickness, IReadOnlyList<Point> Points, bool OnDarkBackground) : Annotation(Color)
{
    // Квадратні кінці мазка під кутом виступають до 0.71 товщини від крайньої точки.
    public override Rectangle Bounds => BoundsOf(Points, Thickness * 3 / 4 + 2);
}

/// <summary>Фігура, яку задають дві точки: лінія, стрілка, прямокутник або еліпс.</summary>
public sealed record ShapeAnnotation(
    ToolKind Kind, Color Color, int Thickness, Point Start, Point End) : Annotation(Color)
{
    // Вістря стрілки ширше за саму лінію, тому запас рахується від його розміру.
    public override Rectangle Bounds => BoundsOf(
        [Start, End],
        Kind == ToolKind.Arrow ? (int)MathF.Ceiling(ArrowHeadLength(Thickness)) + 2 : Thickness / 2 + 2);

    public static float ArrowHeadLength(int thickness) => 8f + thickness * 3f;
}

/// <summary>
/// Текстовий підпис. <paramref name="Size"/> вимірює UI-шар, бо Core не має доступу до метрик шрифтів.
/// </summary>
public sealed record TextAnnotation(
    Color Color, string Text, Point Location, Size Size, FontSpec Font, float FontPixelSize) : Annotation(Color)
{
    public override Rectangle Bounds => Rectangle.Inflate(new Rectangle(Location, Size), 2, 2);
}
