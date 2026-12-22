// src/LocalShot.Core/Geometry/PanelLayout.cs
using System.Drawing;

namespace LocalShot.Core.Geometry;

/// <summary>
/// Розташування панелей: вертикальна з інструментами та горизонтальна з діями й параметрами.
/// <paramref name="ToolsOnLeft"/> потрібен, щоб дії на горизонтальній панелі завжди були біля спільного кута.
/// </summary>
public readonly record struct PanelPlacement(Rectangle Tools, Rectangle Bar, bool ToolsOnLeft);

/// <summary>
/// Розставляє панелі впритул до рамки в межах одного монітора. Фіксованого місця немає:
/// кожна панель стає з того боку, де поза рамкою більше простору, а якщо його бракує з обох боків,
/// переходить усередину. Обидві панелі сходяться в одному куті рамки, тому лишаються компактними.
/// </summary>
public static class PanelLayout
{
    public static PanelPlacement Arrange(Rectangle selection, Rectangle monitor, Size tools, Size bar, int gap)
    {
        // Рамка може охоплювати кілька моніторів, а панелі мають лишитись на одному.
        var s = Rectangle.Intersect(selection, monitor);
        if (s.IsEmpty)
        {
            s = monitor;
        }

        int spaceLeft = s.Left - monitor.Left, spaceRight = monitor.Right - s.Right;
        int spaceTop = s.Top - monitor.Top, spaceBottom = monitor.Bottom - s.Bottom;

        // За рівного простору перевага праворуч і знизу, як у Lightshot.
        bool onLeft = spaceLeft > spaceRight;
        bool onTop = spaceTop > spaceBottom;
        bool toolsInside = Math.Max(spaceLeft, spaceRight) < tools.Width + gap;
        bool barInside = Math.Max(spaceTop, spaceBottom) < bar.Height + gap;

        int toolsInset = toolsInside ? gap : 0;
        var toolsRect = Clamp(
            new Rectangle(
                onLeft
                    ? toolsInside ? s.Left + gap : s.Left - gap - tools.Width
                    : toolsInside ? s.Right - gap - tools.Width : s.Right + gap,
                onTop ? s.Top + toolsInset : s.Bottom - toolsInset - tools.Height,
                tools.Width,
                tools.Height),
            monitor);

        // Відступ від спільного кута: усередині рамки горизонтальна панель починається за вертикальною.
        int barInset = !barInside ? 0 : toolsInside ? tools.Width + gap * 2 : gap;
        var barRect = Clamp(
            new Rectangle(
                onLeft ? s.Left + barInset : s.Right - barInset - bar.Width,
                onTop
                    ? barInside ? s.Top + gap : s.Top - gap - bar.Height
                    : barInside ? s.Bottom - gap - bar.Height : s.Bottom + gap,
                bar.Width,
                bar.Height),
            monitor);

        if (barRect.IntersectsWith(toolsRect))
        {
            barRect = MoveAside(barRect, toolsRect, monitor, gap, onTop);
        }

        return new PanelPlacement(toolsRect, barRect, onLeft);
    }

    /// <summary>
    /// Мала рамка в куті екрана: панелі, зсунуті в межі монітора, накрили б одна одну.
    /// Горизонтальна стає поруч із вертикальною.
    /// </summary>
    private static Rectangle MoveAside(Rectangle bar, Rectangle tools, Rectangle monitor, int gap, bool onTop)
    {
        var below = bar with { Y = tools.Bottom + gap };
        var above = bar with { Y = tools.Top - gap - bar.Height };
        Rectangle[] candidates =
        [
            bar with { X = tools.Right + gap },
            bar with { X = tools.Left - gap - bar.Width },
            onTop ? above : below,
            onTop ? below : above,
        ];
        return candidates.FirstOrDefault(monitor.Contains, bar);
    }

    private static Rectangle Clamp(Rectangle rect, Rectangle area) => new(
        Math.Clamp(rect.X, area.Left, Math.Max(area.Left, area.Right - rect.Width)),
        Math.Clamp(rect.Y, area.Top, Math.Max(area.Top, area.Bottom - rect.Height)),
        rect.Width,
        rect.Height);
}
