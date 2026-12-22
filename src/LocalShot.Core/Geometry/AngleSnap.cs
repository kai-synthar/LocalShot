// src/LocalShot.Core/Geometry/AngleSnap.cs
using System.Drawing;

namespace LocalShot.Core.Geometry;

/// <summary>Обмеження напряму лінії та стрілки кроком 45°, поки утримується Shift або Alt.</summary>
public static class AngleSnap
{
    public static Point Snap(Point start, Point end)
    {
        int dx = end.X - start.X, dy = end.Y - start.Y;
        if (dx == 0 && dy == 0)
        {
            return end;
        }

        int step = (int)Math.Round(Math.Atan2(dy, dx) / (Math.PI / 4));
        int ux = Math.Sign(Math.Round(Math.Cos(step * Math.PI / 4), 3));
        int uy = Math.Sign(Math.Round(Math.Sin(step * Math.PI / 4), 3));

        // Проєкція на вибраний напрям: кінець лінії лишається найближчим до курсора.
        double length = (dx * ux + dy * uy) / (double)(ux * ux + uy * uy);
        int n = (int)Math.Round(length);
        return new Point(start.X + ux * n, start.Y + uy * n);
    }
}
