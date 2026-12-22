// src/LocalShot/Overlay/OverlayPanels.cs
using System.Drawing.Drawing2D;
using LocalShot.Core.Annotations;
using LocalShot.Core.Geometry;

namespace LocalShot.Overlay;

/// <summary>Стан, від якого залежить вигляд панелей.</summary>
internal readonly record struct PanelState(ToolKind Tool, Color Color, int Thickness, bool CanUndo);

/// <summary>
/// Панелі overlay. Малюються вручну, а не дочірніми контролами: одне вікно на всі монітори має лише один DPI,
/// тоді як панелі мають відповідати масштабу того монітора, де лежить рамка.
/// </summary>
internal sealed class OverlayPanels
{
    private const int ButtonSize = 32;
    private const int SwatchSize = 24;
    private const int SeparatorWidth = 9;

    // Найменший відступ, за якого панель не накриває ручки рамки.
    private const int Gap = 6;

    private static readonly (ToolKind Tool, string Tooltip)[] Tools =
    [
        (ToolKind.Pencil, "Олівець"),
        (ToolKind.Line, "Лінія (Shift або Alt: крок 45°)"),
        (ToolKind.Arrow, "Стрілка (Shift або Alt: крок 45°)"),
        (ToolKind.Rectangle, "Прямокутник"),
        (ToolKind.Ellipse, "Еліпс"),
        (ToolKind.Highlighter, "Маркер"),
        (ToolKind.Text, "Текст"),
    ];

    private static readonly (OverlayCommand Command, string Tooltip)[] Actions =
    [
        (OverlayCommand.Save, "Зберегти як… (Ctrl+S)"),
        (OverlayCommand.Copy, "Копіювати (Ctrl+C або Enter)"),
        (OverlayCommand.Close, "Закрити (Esc)"),
    ];

    private static readonly Color[] DrawPalette =
    [
        Color.FromArgb(229, 57, 53), Color.FromArgb(251, 140, 0), Color.FromArgb(253, 216, 53),
        Color.FromArgb(67, 160, 71), Color.FromArgb(30, 136, 229), Color.FromArgb(142, 36, 170),
        Color.Black, Color.White,
    ];

    private static readonly Color[] HighlighterPalette =
    [
        Color.FromArgb(255, 235, 59), Color.FromArgb(178, 255, 89), Color.FromArgb(128, 222, 234),
        Color.FromArgb(255, 171, 145), Color.FromArgb(244, 143, 177), Color.FromArgb(206, 147, 216),
    ];

    private readonly List<OverlayButton> _buttons = [];
    private PanelPlacement _placement;
    private Rectangle _monitor;
    private Rectangle _separator;
    private float _scale = 1;

    public IReadOnlyList<OverlayButton> Buttons => _buttons;

    /// <summary>Області, які треба перемалювати після зміни розташування.</summary>
    public IEnumerable<Rectangle> Areas =>
        new[] { _placement.Tools, _placement.Bar }.Where(r => !r.IsEmpty);

    public void Hide()
    {
        _buttons.Clear();
        _placement = default;
        _separator = Rectangle.Empty;
    }

    public void Arrange(Rectangle selection, Rectangle monitor, int dpi, PanelState state)
    {
        _scale = dpi / 96f;
        _monitor = monitor;
        int b = S(ButtonSize), pad = S(3);
        var options = CreateOptions(state);
        int separator = options.Count == 0 ? 0 : S(SeparatorWidth);
        int optionsWidth = options.Sum(o => o.Width);

        _placement = PanelLayout.Arrange(
            selection,
            monitor,
            new Size(b + pad * 2, b * (Tools.Length + 1) + pad * 2),
            new Size(b * Actions.Length + separator + optionsWidth + pad * 2, b + pad * 2),
            S(Gap));

        _buttons.Clear();
        int y = _placement.Tools.Y + pad;
        foreach (var (tool, tooltip) in Tools)
        {
            _buttons.Add(new(OverlayCommand.SelectTool, new(_placement.Tools.X + pad, y, b, b), tooltip, tool));
            y += b;
        }

        _buttons.Add(new(OverlayCommand.Undo, new(_placement.Tools.X + pad, y, b, b), "Скасувати (Ctrl+Z)"));

        // Дії стоять біля спільного кута панелей, тому не зсуваються, коли з'являються параметри інструмента.
        int left = _placement.Bar.X + pad, top = _placement.Bar.Y + pad;
        int x = _placement.ToolsOnLeft ? left : left + optionsWidth + separator;
        foreach (var (command, tooltip) in Actions)
        {
            _buttons.Add(new(command, new(x, top, b, b), tooltip));
            x += b;
        }

        _separator = options.Count == 0
            ? Rectangle.Empty
            : new Rectangle(
                (_placement.ToolsOnLeft ? x : left + optionsWidth) + separator / 2, top + S(5), S(1), b - S(10));

        x = _placement.ToolsOnLeft ? x + separator : left;
        foreach (var (command, width, tooltip, color) in options)
        {
            _buttons.Add(new(command, new(x, top, width, b), tooltip, Color: color));
            x += width;
        }
    }

    public OverlayButton? HitTest(Point point) => _buttons.FirstOrDefault(b => b.Bounds.Contains(point));

    public bool Contains(Point point) => Areas.Any(a => a.Contains(point));

    /// <summary>
    /// Підказка стає збоку від вертикальної панелі та під або над горизонтальною:
    /// інакше вона закривала б сусідню кнопку й перехоплювала клік по ній.
    /// </summary>
    public Point TooltipLocation(OverlayButton button)
    {
        var size = TextRenderer.MeasureText(button.Tooltip, SystemFonts.StatusFont) + new Size(S(8), S(6));
        if (_placement.Tools.Contains(button.Bounds))
        {
            int right = _placement.Tools.Right + S(4);
            return new Point(
                right + size.Width <= _monitor.Right ? right : _placement.Tools.Left - S(4) - size.Width,
                button.Bounds.Top + S(6));
        }

        int below = _placement.Bar.Bottom + S(4);
        return new Point(
            Math.Min(button.Bounds.Left, _monitor.Right - size.Width),
            below + size.Height <= _monitor.Bottom ? below : _placement.Bar.Top - S(4) - size.Height);
    }

    public void Draw(Graphics g, PanelState state, OverlayButton? hovered)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var area in Areas)
        {
            using var path = RoundedRectangle(area, S(6));
            using var back = new SolidBrush(Color.FromArgb(250, 250, 250));
            using var border = new Pen(Color.FromArgb(150, 150, 150));
            g.FillPath(back, path);
            g.DrawPath(border, path);
        }

        if (!_separator.IsEmpty)
        {
            using var line = new SolidBrush(Color.FromArgb(205, 210, 214));
            g.FillRectangle(line, _separator);
        }

        foreach (var button in _buttons)
        {
            DrawButton(g, button, state, button == hovered);
        }
    }

    private List<(OverlayCommand Command, int Width, string Tooltip, Color Color)> CreateOptions(PanelState state)
    {
        var result = new List<(OverlayCommand, int, string, Color)>();
        if (state.Tool == ToolKind.None)
        {
            return result;
        }

        foreach (var color in state.Tool == ToolKind.Highlighter ? HighlighterPalette : DrawPalette)
        {
            result.Add((OverlayCommand.SelectColor, S(SwatchSize), "Колір", color));
        }

        result.Add((OverlayCommand.CustomColor, S(ButtonSize), "Інший колір…", default));
        if (state.Tool == ToolKind.Text)
        {
            result.Add((OverlayCommand.ChooseFont, S(ButtonSize), "Шрифт і розмір…", default));
        }
        else
        {
            result.Add((OverlayCommand.ThicknessDown, S(SwatchSize), "Тонше (коліщатко миші)", default));
            result.Add((OverlayCommand.ThicknessValue, S(ButtonSize), "Товщина, пікселі", default));
            result.Add((OverlayCommand.ThicknessUp, S(SwatchSize), "Товще (коліщатко миші)", default));
        }

        return result;
    }

    private void DrawButton(Graphics g, OverlayButton button, PanelState state, bool hovered)
    {
        bool selected = button.Command == OverlayCommand.SelectTool && button.Tool == state.Tool;
        bool enabled = button.Command != OverlayCommand.Undo || state.CanUndo;
        if (button.IsInteractive && enabled && (selected || hovered))
        {
            using var path = RoundedRectangle(Rectangle.Inflate(button.Bounds, -S(1), -S(1)), S(4));
            using var back = new SolidBrush(selected ? Color.FromArgb(187, 222, 251) : Color.FromArgb(227, 232, 237));
            g.FillPath(back, path);
        }

        // Значки описані в сітці 32×32, а матриця переносить їх у кнопку потрібного масштабу.
        var saved = g.Save();
        g.TranslateTransform(
            button.Bounds.X + (button.Bounds.Width - S(ButtonSize)) / 2f, button.Bounds.Y);
        g.ScaleTransform(_scale, _scale);
        DrawIcon(g, button, state, enabled ? Color.FromArgb(55, 71, 79) : Color.FromArgb(190, 195, 198));
        g.Restore(saved);
    }

    private static void DrawIcon(Graphics g, OverlayButton button, PanelState state, Color ink)
    {
        using var pen = new Pen(ink, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(ink);
        switch (button.Command)
        {
            case OverlayCommand.SelectTool:
                DrawToolIcon(g, button.Tool, pen, brush);
                break;
            case OverlayCommand.SelectColor:
                DrawSwatch(g, button.Color, button.Color.ToArgb() == state.Color.ToArgb());
                break;
            case OverlayCommand.CustomColor:
                // Кружок показує поточний колір, навіть якщо його немає в палітрі.
                DrawSwatch(g, state.Color, selected: false);
                g.FillPolygon(brush, new PointF[] { new(22, 22), new(28, 22), new(25, 26) });
                break;
            case OverlayCommand.ThicknessDown:
                g.DrawLine(pen, 11, 16, 21, 16);
                break;
            case OverlayCommand.ThicknessUp:
                g.DrawLine(pen, 11, 16, 21, 16);
                g.DrawLine(pen, 16, 11, 16, 21);
                break;
            case OverlayCommand.ThicknessValue:
                DrawCentered(g, state.Thickness.ToString(), 13, FontStyle.Regular, brush);
                break;
            case OverlayCommand.ChooseFont:
                DrawCentered(g, "Aa", 15, FontStyle.Regular, brush);
                break;
            case OverlayCommand.Undo:
                g.DrawArc(pen, 9, 11, 14, 12, -90, 180);
                g.DrawLine(pen, 16, 11, 9, 11);
                g.DrawLine(pen, 16, 23, 11, 23);
                g.DrawLines(pen, new PointF[] { new(12.5f, 7.5f), new(9, 11), new(12.5f, 14.5f) });
                break;
            case OverlayCommand.Save:
                g.DrawPolygon(pen, new PointF[] { new(8, 8), new(21, 8), new(24, 11), new(24, 24), new(8, 24) });
                g.DrawRectangle(pen, 12, 17, 8, 7);
                g.DrawLine(pen, 12, 12, 18, 12);
                break;
            case OverlayCommand.Copy:
                g.DrawRectangle(pen, 12, 12, 12, 12);
                g.DrawLines(pen, new PointF[] { new(8, 19), new(8, 8), new(19, 8) });
                break;
            case OverlayCommand.Close:
                g.DrawLine(pen, 10, 10, 22, 22);
                g.DrawLine(pen, 22, 10, 10, 22);
                break;
        }
    }

    private static void DrawToolIcon(Graphics g, ToolKind tool, Pen pen, Brush brush)
    {
        switch (tool)
        {
            case ToolKind.Pencil:
                g.DrawPolygon(pen, new PointF[] { new(8, 24), new(9.5f, 18.5f), new(20, 8), new(24, 12), new(13.5f, 22.5f) });
                break;
            case ToolKind.Line:
                g.DrawLine(pen, 9, 23, 23, 9);
                break;
            case ToolKind.Arrow:
                g.DrawLine(pen, 9, 23, 22, 10);
                g.DrawLines(pen, new PointF[] { new(15, 9), new(23, 9), new(23, 17) });
                break;
            case ToolKind.Rectangle:
                g.DrawRectangle(pen, 8, 10, 16, 12);
                break;
            case ToolKind.Ellipse:
                g.DrawEllipse(pen, 7, 10, 18, 12);
                break;
            case ToolKind.Highlighter:
                using (var ink = new Pen(Color.FromArgb(255, 213, 0), 7))
                {
                    g.DrawLine(ink, 7, 22, 25, 22);
                }

                g.DrawPolygon(pen, new PointF[] { new(12, 20), new(12, 15), new(19, 7), new(24, 11), new(17, 20) });
                break;
            case ToolKind.Text:
                DrawCentered(g, "T", 20, FontStyle.Bold, brush);
                break;
        }
    }

    private static void DrawSwatch(Graphics g, Color color, bool selected)
    {
        using var fill = new SolidBrush(color);
        using var border = new Pen(Color.FromArgb(120, 120, 120));
        g.FillEllipse(fill, 8, 8, 16, 16);
        g.DrawEllipse(border, 8, 8, 16, 16);
        if (selected)
        {
            using var ring = new Pen(Color.FromArgb(30, 136, 229), 2);
            g.DrawEllipse(ring, 5.5f, 5.5f, 21, 21);
        }
    }

    private static void DrawCentered(Graphics g, string text, float pixelSize, FontStyle style, Brush brush)
    {
        using var font = new Font("Segoe UI", pixelSize, style, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.TextRenderingHint = global::System.Drawing.Text.TextRenderingHint.AntiAlias;
        g.DrawString(text, font, brush, new RectangleF(-4, 0, 40, 32), format);
    }

    private static GraphicsPath RoundedRectangle(Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - 1 - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - 1 - d, r.Bottom - 1 - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - 1 - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private int S(int value) => (int)MathF.Round(value * _scale);
}
