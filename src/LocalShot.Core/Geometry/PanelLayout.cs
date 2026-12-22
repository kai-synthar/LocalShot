// src/LocalShot.Core/Geometry/PanelLayout.cs
using System.Drawing;

namespace LocalShot.Core.Geometry;

/// <summary>Розташування трьох панелей. <see cref="Options"/> порожня, якщо інструмент не вибраний.</summary>
public readonly record struct PanelPlacement(Rectangle Tools, Rectangle Actions, Rectangle Options);

/// <summary>
/// Розставляє панелі біля рамки в межах одного монітора. Кожна панель має впорядкований список місць:
/// береться перше, яке вміщується й не перекриває вже розставлені панелі.
/// </summary>
public static class PanelLayout
{
    public static PanelPlacement Arrange(
        Rectangle selection, Rectangle monitor, Size tools, Size actions, Size options, int gap)
    {
        // Рамка може охоплювати кілька моніторів, а панелі мають лишитись на одному.
        var s = Rectangle.Intersect(selection, monitor);
        if (s.IsEmpty)
        {
            s = monitor;
        }

        var placed = new List<Rectangle>(3);

        var toolsRect = Place(tools, monitor, placed,
        [
            new(s.Right + gap, s.Bottom - tools.Height),
            new(s.Left - gap - tools.Width, s.Bottom - tools.Height),
            new(s.Right - gap - tools.Width, s.Bottom - gap - tools.Height),
        ]);
        placed.Add(toolsRect);

        var actionsRect = Place(actions, monitor, placed,
        [
            new(s.Right - actions.Width, s.Bottom + gap),
            new(s.Right - actions.Width, s.Top - gap - actions.Height),
            new(toolsRect.Left - gap - actions.Width, s.Bottom - gap - actions.Height),
        ]);
        placed.Add(actionsRect);

        if (options.IsEmpty)
        {
            return new PanelPlacement(toolsRect, actionsRect, Rectangle.Empty);
        }

        var optionsRect = Place(options, monitor, placed,
        [
            new(actionsRect.Right - options.Width, actionsRect.Bottom + gap),
            new(actionsRect.Left - gap - options.Width, actionsRect.Top),
            new(actionsRect.Right - options.Width, actionsRect.Top - gap - options.Height),
        ]);
        return new PanelPlacement(toolsRect, actionsRect, optionsRect);
    }

    private static Rectangle Place(Size size, Rectangle monitor, List<Rectangle> placed, Point[] candidates)
    {
        // Спершу зсув по горизонталі та вертикалі в межі монітора: панель біля краю лишається поруч із рамкою.
        // Кандидат, який довелося зсунути по обох осях чи який когось перекрив, поступається наступному.
        foreach (var location in candidates)
        {
            var rect = new Rectangle(location, size);
            var clamped = Clamp(rect, monitor);
            bool shiftedOnce = clamped.X == rect.X || clamped.Y == rect.Y;
            if (shiftedOnce && IsNear(rect, clamped, size) && !placed.Any(clamped.IntersectsWith))
            {
                return clamped;
            }
        }

        // Запасний варіант: найближче до першого кандидата вільне місце на сітці монітора.
        var target = Clamp(new Rectangle(candidates[0], size), monitor);
        const int step = 8;
        Rectangle? best = null;
        long bestDistance = long.MaxValue;
        for (int y = monitor.Top; y <= monitor.Bottom - size.Height; y += step)
        {
            for (int x = monitor.Left; x <= monitor.Right - size.Width; x += step)
            {
                var rect = new Rectangle(new Point(x, y), size);
                long distance = (long)(x - target.X) * (x - target.X) + (long)(y - target.Y) * (y - target.Y);
                if (distance < bestDistance && !placed.Any(rect.IntersectsWith))
                {
                    best = rect;
                    bestDistance = distance;
                }
            }
        }

        return best ?? target;
    }

    // Зсув уздовж рамки прийнятний, а зсув упоперек накрив би саму рамку: тоді краще наступний кандидат.
    private static bool IsNear(Rectangle wanted, Rectangle actual, Size size) =>
        size.Width >= size.Height ? wanted.Y == actual.Y : wanted.X == actual.X;

    private static Rectangle Clamp(Rectangle rect, Rectangle area) => new(
        Math.Clamp(rect.X, area.Left, Math.Max(area.Left, area.Right - rect.Width)),
        Math.Clamp(rect.Y, area.Top, Math.Max(area.Top, area.Bottom - rect.Height)),
        rect.Width,
        rect.Height);
}
