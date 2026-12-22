// src/LocalShot.Core/Geometry/SelectionGeometry.cs
using System.Drawing;

namespace LocalShot.Core.Geometry;

/// <summary>Ручка рамки. Прапорці сторін дають змогу обробляти кути й середини сторін однаково.</summary>
[Flags]
public enum SelectionHandle
{
    None = 0,
    Left = 1,
    Top = 2,
    Right = 4,
    Bottom = 8,
}

/// <summary>Геометрія рамки виділення: побудова, вісім ручок, зміна розміру та переміщення.</summary>
public static class SelectionGeometry
{
    public static readonly IReadOnlyList<SelectionHandle> AllHandles =
    [
        SelectionHandle.Left | SelectionHandle.Top,
        SelectionHandle.Right | SelectionHandle.Top,
        SelectionHandle.Right | SelectionHandle.Bottom,
        SelectionHandle.Left | SelectionHandle.Bottom,
        SelectionHandle.Top,
        SelectionHandle.Right,
        SelectionHandle.Bottom,
        SelectionHandle.Left,
    ];

    /// <summary>Прямокутник між двома точками включно з обома крайніми пікселями.</summary>
    public static Rectangle FromPoints(Point a, Point b, Rectangle bounds) => Rectangle.Intersect(
        Rectangle.FromLTRB(
            Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X) + 1, Math.Max(a.Y, b.Y) + 1),
        bounds);

    public static Point HandleCenter(Rectangle selection, SelectionHandle handle) => new(
        handle.HasFlag(SelectionHandle.Left) ? selection.Left
            : handle.HasFlag(SelectionHandle.Right) ? selection.Right - 1
            : selection.Left + selection.Width / 2,
        handle.HasFlag(SelectionHandle.Top) ? selection.Top
            : handle.HasFlag(SelectionHandle.Bottom) ? selection.Bottom - 1
            : selection.Top + selection.Height / 2);

    /// <summary>Кути перевіряються першими: на малій рамці вони корисніші за середини сторін.</summary>
    public static SelectionHandle HitTest(Rectangle selection, Point point, int radius)
    {
        foreach (var handle in AllHandles)
        {
            var c = HandleCenter(selection, handle);
            if (Math.Abs(point.X - c.X) <= radius && Math.Abs(point.Y - c.Y) <= radius)
            {
                return handle;
            }
        }

        return SelectionHandle.None;
    }

    /// <summary>
    /// Нова рамка після перетягування ручки. Рахується від рамки на початку перетягування,
    /// тому сторону можна протягнути через протилежну без накопичення похибки.
    /// </summary>
    public static Rectangle Resize(Rectangle original, SelectionHandle handle, Size delta, Rectangle bounds)
    {
        int left = original.Left, top = original.Top, right = original.Right - 1, bottom = original.Bottom - 1;
        if (handle.HasFlag(SelectionHandle.Left)) left += delta.Width;
        if (handle.HasFlag(SelectionHandle.Right)) right += delta.Width;
        if (handle.HasFlag(SelectionHandle.Top)) top += delta.Height;
        if (handle.HasFlag(SelectionHandle.Bottom)) bottom += delta.Height;

        left = Math.Clamp(left, bounds.Left, bounds.Right - 1);
        right = Math.Clamp(right, bounds.Left, bounds.Right - 1);
        top = Math.Clamp(top, bounds.Top, bounds.Bottom - 1);
        bottom = Math.Clamp(bottom, bounds.Top, bounds.Bottom - 1);
        return FromPoints(new Point(left, top), new Point(right, bottom), bounds);
    }

    public static Rectangle Move(Rectangle original, Size delta, Rectangle bounds) => new(
        Math.Clamp(original.X + delta.Width, bounds.Left, bounds.Right - original.Width),
        Math.Clamp(original.Y + delta.Height, bounds.Top, bounds.Bottom - original.Height),
        original.Width,
        original.Height);
}
