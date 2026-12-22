// src/LocalShot/Overlay/OverlayForm.cs
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using LocalShot.Core.Annotations;
using LocalShot.Core.Geometry;
using LocalShot.Core.Settings;
using LocalShot.Core.Storage;
using LocalShot.Interop;
using LocalShot.Output;
using LocalShot.Rendering;

namespace LocalShot.Overlay;

/// <summary>
/// Вікно на весь віртуальний робочий стіл: затемнений знімок, рамка, малювання та панелі.
/// Знімок робиться до показу вікна, тому вміст під рамкою вже не змінюється.
/// Усі координати всередині — пікселі знімка; (0,0) відповідає лівому верхньому куту віртуального екрана.
/// </summary>
internal sealed class OverlayForm : Form
{
    private const int HandleRadius = 4;

    private readonly Bitmap _source;
    private readonly Bitmap _composed;
    private readonly Bitmap _dimmed;
    private readonly Rectangle _virtualScreen;
    private readonly Action<AppSettings> _settingsChanged;
    private readonly AnnotationDocument _document = new();
    private readonly OverlayPanels _panels = new();
    private readonly ToolTip _toolTip = new();

    private AppSettings _settings;
    private Rectangle _selection;
    private ToolKind _tool;
    private OverlayButton? _hovered;
    private int _dpi = 96;

    // Поточне перетягування. Одночасно активний лише один режим.
    private DragMode _drag;
    private Point _dragStart;
    private Rectangle _dragOriginal;
    private SelectionHandle _dragHandle;
    private Annotation? _live;
    private List<Point>? _stroke;

    private TextBox? _textBox;

    /// <param name="source">Знімок віртуального екрана. Overlay стає його власником.</param>
    /// <param name="settingsChanged">Викликається, коли в overlay змінили колір, товщину, шрифт чи теку.</param>
    public OverlayForm(Bitmap source, Rectangle virtualScreen, AppSettings settings, Action<AppSettings> settingsChanged)
    {
        _source = source;
        _virtualScreen = virtualScreen;
        _settings = settings;
        _settingsChanged = settingsChanged;
        _composed = source.Clone(new Rectangle(Point.Empty, source.Size), PixelFormat.Format32bppRgb);
        _dimmed = CreateDimmed(source);

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        DoubleBuffered = true;
        Text = "LocalShot";
        Cursor = Cursors.Cross;
        Bounds = virtualScreen;
    }

    private enum DragMode
    {
        None,
        Select,
        Move,
        Resize,
        Draw,
    }

    private Rectangle Canvas => new(Point.Empty, _source.Size);

    private bool IsHighlighter => _tool == ToolKind.Highlighter;

    private Color CurrentColor => IsHighlighter ? _settings.HighlighterColor : _settings.DrawColor;

    private int CurrentThickness => IsHighlighter ? _settings.HighlighterThickness : _settings.DrawThickness;

    private PanelState PanelState => new(_tool, CurrentColor, CurrentThickness, _document.Count > 0);

    /// <summary>Малює весь вміст overlay. Окремий метод дає змогу перевіряти вигляд без показу вікна.</summary>
    internal void PaintTo(Graphics g, Rectangle clip)
    {
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.DrawImage(_dimmed, clip, clip, GraphicsUnit.Pixel);
        var visible = Rectangle.Intersect(_selection, clip);
        if (!visible.IsEmpty)
        {
            g.DrawImage(_composed, visible, visible, GraphicsUnit.Pixel);
        }

        g.CompositingMode = CompositingMode.SourceOver;
        if (_selection.IsEmpty)
        {
            return;
        }

        DrawFrame(g);
        if (_drag is DragMode.None or DragMode.Draw)
        {
            _panels.Draw(g, PanelState, _hovered);
        }
    }

    /// <summary>Готове зображення: лише вміст рамки з намальованим, без рамки та панелей.</summary>
    internal Bitmap CreateResult() => _composed.Clone(_selection, PixelFormat.Format24bppRgb);

    /// <summary>Задає рамку напряму: використовується після перетягування та в тестах.</summary>
    internal void SetSelection(Rectangle selection)
    {
        _selection = selection;
        ArrangePanels();
        Invalidate();
    }

    internal void AddAnnotation(Annotation annotation)
    {
        _document.Add(annotation);
        Recompose(annotation.Bounds);
        InvalidatePanels();
    }

    internal void SelectTool(ToolKind tool)
    {
        _tool = tool;
        ArrangePanels();
        Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        // Без активації вікно не отримає Escape та інші клавіші.
        Activate();
        NativeMethods.SetForegroundWindow(Handle);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Підказка є окремим вікном: без цього вона могла б пережити overlay і потрапити в наступний знімок.
        _toolTip.Hide(this);
        base.OnFormClosing(e);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Тло повністю перекриває знімок; окреме заливання дало б мерехтіння.
    }

    protected override void OnPaint(PaintEventArgs e) => PaintTo(e.Graphics, Rectangle.Intersect(e.ClipRectangle, Canvas));

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case NativeMethods.WM_DPICHANGED:
                // Вікно лежить на кількох моніторах, і Windows спробувала б змінити його розмір під один із них.
                return;
            case NativeMethods.WM_SYSKEYDOWN or NativeMethods.WM_SYSKEYUP when (int)m.WParam == NativeMethods.VK_MENU:
                // Alt тут модифікатор малювання, а не виклик меню вікна.
                RefreshLiveShape();
                return;
        }

        base.WndProc(ref m);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (!_selection.IsEmpty && _panels.Contains(e.Location))
        {
            if (_panels.HitTest(e.Location) is { IsInteractive: true } button)
            {
                Execute(button);
            }

            return;
        }

        // Клік повз поле завершує введення тексту й нічого більше не починає.
        if (CommitText())
        {
            return;
        }

        _dragStart = e.Location;
        _dragOriginal = _selection;
        _dragHandle = _selection.IsEmpty
            ? SelectionHandle.None
            : SelectionGeometry.HitTest(_selection, e.Location, S(HandleRadius + 3));

        if (_dragHandle != SelectionHandle.None)
        {
            _drag = DragMode.Resize;
        }
        else if (_tool != ToolKind.None && _selection.Contains(e.Location))
        {
            if (_tool == ToolKind.Text)
            {
                BeginText(e.Location);
                return;
            }

            _drag = DragMode.Draw;
            _stroke = [e.Location];
            UpdateLive(e.Location);
            return;
        }
        else if (_tool != ToolKind.None)
        {
            return;
        }
        else if (_selection.Contains(e.Location))
        {
            _drag = DragMode.Move;
        }
        else
        {
            _drag = DragMode.Select;
            _selection = Rectangle.Empty;
        }

        _panels.Hide();
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var delta = new Size(e.X - _dragStart.X, e.Y - _dragStart.Y);
        switch (_drag)
        {
            case DragMode.Select:
                ChangeSelection(SelectionGeometry.FromPoints(_dragStart, e.Location, Canvas));
                break;
            case DragMode.Move:
                ChangeSelection(SelectionGeometry.Move(_dragOriginal, delta, Canvas));
                break;
            case DragMode.Resize:
                ChangeSelection(SelectionGeometry.Resize(_dragOriginal, _dragHandle, delta, Canvas));
                break;
            case DragMode.Draw:
                if (_stroke![^1] != e.Location)
                {
                    _stroke.Add(e.Location);
                }

                UpdateLive(e.Location);
                break;
            default:
                UpdateHover(e.Location);
                break;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _drag == DragMode.None)
        {
            return;
        }

        var finished = _drag;
        _drag = DragMode.None;
        if (finished == DragMode.Draw)
        {
            FinishLive();
            return;
        }

        // Випадковий клік без руху не створює рамку в один піксель.
        if (_selection.Width < 3 || _selection.Height < 3)
        {
            _selection = Rectangle.Empty;
        }

        ArrangePanels();
        UpdateHover(e.Location);
        Invalidate();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (_drag == DragMode.None && _tool is not (ToolKind.None or ToolKind.Text))
        {
            ChangeThickness(Math.Sign(e.Delta));
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.ShiftKey)
        {
            RefreshLiveShape();
        }

        // Під час введення тексту Ctrl+C, Ctrl+Z та Enter належать полю.
        if (_textBox is not null)
        {
            return;
        }

        switch (e.KeyData)
        {
            case Keys.Escape:
                Close();
                break;
            case Keys.Control | Keys.Z:
                Undo();
                break;
            case Keys.Control | Keys.C:
            case Keys.Enter:
                CopyAndClose();
                break;
            case Keys.Control | Keys.S:
                SaveAs();
                break;
            default:
                return;
        }

        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.ShiftKey)
        {
            RefreshLiveShape();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
            _source.Dispose();
            _composed.Dispose();
            _dimmed.Dispose();
        }

        base.Dispose(disposing);
    }

    private static Bitmap CreateDimmed(Bitmap source)
    {
        var result = source.Clone(new Rectangle(Point.Empty, source.Size), PixelFormat.Format32bppRgb);
        using var g = Graphics.FromImage(result);
        using var shade = new SolidBrush(Color.FromArgb(120, Color.Black));
        g.FillRectangle(shade, 0, 0, result.Width, result.Height);
        return result;
    }

    private void DrawFrame(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.None;
        var frame = new Rectangle(_selection.X - 1, _selection.Y - 1, _selection.Width + 1, _selection.Height + 1);

        // Біла суцільна й чорна пунктирна лінії разом видно на будь-якому тлі.
        using (var white = new Pen(Color.White))
        using (var dash = new Pen(Color.Black) { DashPattern = [4, 4] })
        {
            g.DrawRectangle(white, frame);
            g.DrawRectangle(dash, frame);
        }

        int r = S(HandleRadius);
        foreach (var handle in SelectionGeometry.AllHandles)
        {
            var c = SelectionGeometry.HandleCenter(_selection, handle);
            g.FillRectangle(Brushes.White, c.X - r, c.Y - r, r * 2, r * 2);
            g.DrawRectangle(Pens.Black, c.X - r, c.Y - r, r * 2, r * 2);
        }

        var label = LabelBounds();
        using var font = new Font("Segoe UI", S(12), GraphicsUnit.Pixel);
        using var back = new SolidBrush(Color.FromArgb(200, 30, 30, 30));
        g.FillRectangle(back, label);
        TextRenderer.DrawText(g, $"{_selection.Width} × {_selection.Height}", font, label, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    /// <summary>Напис розміру над рамкою. Якщо там край екрана або панель, він переходить усередину.</summary>
    private Rectangle LabelBounds()
    {
        var above = new Rectangle(_selection.X, _selection.Y - S(28), S(90), S(20));
        var inside = above with { X = _selection.X + S(8), Y = _selection.Y + S(8) };
        return above.Y >= 0 && !_panels.Areas.Any(above.IntersectsWith) ? above
            : !_panels.Areas.Any(inside.IntersectsWith) ? inside
            : inside with { Y = _selection.Bottom - S(28) };
    }

    /// <summary>Рамка разом з усім, що виступає за неї: ручками та написом розміру.</summary>
    private Rectangle SelectionVisualBounds() => _selection.IsEmpty
        ? Rectangle.Empty
        : Rectangle.Inflate(Rectangle.Union(_selection, LabelBounds()), S(HandleRadius) + 3, S(HandleRadius) + 3);

    private void ChangeSelection(Rectangle selection)
    {
        var before = SelectionVisualBounds();
        _selection = selection;
        _dpi = DpiOfSelection();
        var after = SelectionVisualBounds();
        Invalidate(before.IsEmpty ? after : Rectangle.Union(before, after));
    }

    private Point SelectionCenterOnScreen() => new(
        _virtualScreen.X + _selection.X + _selection.Width / 2,
        _virtualScreen.Y + _selection.Y + _selection.Height / 2);

    private int DpiOfSelection() => NativeMethods.DpiAt(SelectionCenterOnScreen());

    private void ArrangePanels()
    {
        if (_selection.IsEmpty)
        {
            _panels.Hide();
            return;
        }

        _dpi = DpiOfSelection();
        var monitor = Screen.FromPoint(SelectionCenterOnScreen()).Bounds;
        monitor.Offset(-_virtualScreen.X, -_virtualScreen.Y);
        _panels.Arrange(_selection, monitor, _dpi, PanelState);
        _hovered = null;
    }

    private void InvalidatePanels()
    {
        foreach (var area in _panels.Areas)
        {
            Invalidate(area);
        }
    }

    private void UpdateHover(Point point)
    {
        bool overPanel = _panels.Contains(point);
        var hovered = overPanel ? _panels.HitTest(point) : null;
        if (hovered != _hovered)
        {
            _hovered = hovered;
            InvalidatePanels();
            if (hovered is null)
            {
                _toolTip.Hide(this);
            }
            else
            {
                var location = _panels.TooltipLocation(hovered);
                _toolTip.Show(hovered.Tooltip, this, location.X, location.Y, 3000);
            }
        }

        Cursor = overPanel ? Cursors.Default : CursorAt(point);
    }

    private Cursor CursorAt(Point point)
    {
        if (_selection.IsEmpty)
        {
            return Cursors.Cross;
        }

        return SelectionGeometry.HitTest(_selection, point, S(HandleRadius + 3)) switch
        {
            SelectionHandle.Left or SelectionHandle.Right => Cursors.SizeWE,
            SelectionHandle.Top or SelectionHandle.Bottom => Cursors.SizeNS,
            SelectionHandle.Left | SelectionHandle.Top or SelectionHandle.Right | SelectionHandle.Bottom => Cursors.SizeNWSE,
            SelectionHandle.Right | SelectionHandle.Top or SelectionHandle.Left | SelectionHandle.Bottom => Cursors.SizeNESW,
            _ when _tool == ToolKind.None => _selection.Contains(point) ? Cursors.SizeAll : Cursors.Cross,
            _ when !_selection.Contains(point) => Cursors.Default,
            _ => _tool == ToolKind.Text ? Cursors.IBeam : Cursors.Cross,
        };
    }

    private void Execute(OverlayButton button)
    {
        // Незавершений текст зберігається до будь-якої дії, крім зміни його власного вигляду та закриття.
        if (button.Command is not (OverlayCommand.SelectColor or OverlayCommand.CustomColor
            or OverlayCommand.ChooseFont or OverlayCommand.Close))
        {
            CommitText();
        }

        switch (button.Command)
        {
            case OverlayCommand.SelectTool:
                // Повторний клік вимикає інструмент: рамку знову можна пересувати.
                SelectTool(_tool == button.Tool ? ToolKind.None : button.Tool);
                break;
            case OverlayCommand.SelectColor:
                ChangeColor(button.Color);
                break;
            case OverlayCommand.CustomColor:
                using (var dialog = new ColorDialog { Color = CurrentColor, FullOpen = true })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        ChangeColor(dialog.Color);
                    }
                }

                break;
            case OverlayCommand.ThicknessDown:
                ChangeThickness(-1);
                break;
            case OverlayCommand.ThicknessUp:
                ChangeThickness(1);
                break;
            case OverlayCommand.ChooseFont:
                if (FontPicker.Show(this, _settings.TextFont) is { } font)
                {
                    ChangeSettings(_settings with { TextFont = font });
                }

                break;
            case OverlayCommand.Undo:
                Undo();
                break;
            case OverlayCommand.Save:
                SaveAs();
                break;
            case OverlayCommand.Copy:
                CopyAndClose();
                break;
            case OverlayCommand.Close:
                Close();
                break;
        }
    }

    private void ChangeColor(Color color) => ChangeSettings(
        IsHighlighter ? _settings with { HighlighterColor = color } : _settings with { DrawColor = color });

    private void ChangeThickness(int delta)
    {
        int value = Math.Clamp(CurrentThickness + delta, AppSettings.MinThickness, AppSettings.MaxThickness);
        ChangeSettings(IsHighlighter
            ? _settings with { HighlighterThickness = value }
            : _settings with { DrawThickness = value });
    }

    private void ChangeSettings(AppSettings settings)
    {
        _settings = settings;
        _settingsChanged(settings);
        ApplyTextStyle();
        InvalidatePanels();
    }

    private void UpdateLive(Point current)
    {
        var previous = _live?.Bounds ?? Rectangle.Empty;
        _live = _tool switch
        {
            // Копія списку не потрібна: об'єкт живе до наступного руху миші.
            ToolKind.Pencil => new PencilAnnotation(CurrentColor, CurrentThickness, _stroke!),
            ToolKind.Highlighter => new HighlighterAnnotation(
                CurrentColor,
                CurrentThickness,
                _stroke!,
                (_live as HighlighterAnnotation)?.OnDarkBackground ?? AnnotationRenderer.IsDark(_source, _dragStart)),
            _ => new ShapeAnnotation(_tool, CurrentColor, CurrentThickness, _dragStart, ConstrainEnd(current)),
        };
        Recompose(previous.IsEmpty ? _live.Bounds : Rectangle.Union(previous, _live.Bounds));
    }

    // ТЗ вимагає Alt, а Shift додано як звичніший для графічних редакторів.
    private Point ConstrainEnd(Point end) =>
        _tool is ToolKind.Line or ToolKind.Arrow && (ModifierKeys & (Keys.Shift | Keys.Alt)) != 0
            ? AngleSnap.Snap(_dragStart, end)
            : end;

    /// <summary>Натискання модифікатора змінює лінію одразу, без руху миші.</summary>
    private void RefreshLiveShape()
    {
        if (_drag == DragMode.Draw && _live is ShapeAnnotation)
        {
            UpdateLive(PointToClient(MousePosition));
        }
    }

    private void FinishLive()
    {
        var finished = _live!;
        _live = null;
        _stroke = null;

        // Клік без руху лишає крапку олівцем чи маркером, але не невидиму фігуру в історії Undo.
        if (finished is ShapeAnnotation shape && shape.Start == shape.End)
        {
            Recompose(finished.Bounds);
            return;
        }

        AddAnnotation(finished);
    }

    private void Recompose(Rectangle area)
    {
        AnnotationRenderer.Compose(_source, _composed, area, _document, _live);
        Invalidate(area);
    }

    private void Undo()
    {
        if (_drag == DragMode.None && _document.Undo() is { } removed)
        {
            Recompose(removed.Bounds);
            InvalidatePanels();
        }
    }

    private void BeginText(Point location)
    {
        _textBox = new TextBox
        {
            Multiline = true,
            WordWrap = false,
            AcceptsReturn = true,
            BorderStyle = BorderStyle.None,
            Location = location,
        };
        _textBox.TextChanged += (_, _) => ResizeTextBox();
        _textBox.KeyDown += (_, e) =>
        {
            if (e.KeyData == Keys.Escape)
            {
                CloseTextBox();
            }
            else if (e.KeyData == (Keys.Control | Keys.Enter))
            {
                CommitText();
            }
            else
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
        };
        Controls.Add(_textBox);
        ApplyTextStyle();
        _textBox.Focus();
    }

    private void ApplyTextStyle()
    {
        if (_textBox is null)
        {
            return;
        }

        var previous = _textBox.Font;
        _textBox.Font = FontFactory.Create(_settings.TextFont, _settings.TextFont.ToPixels(_dpi));
        if (!ReferenceEquals(previous, Font))
        {
            previous.Dispose();
        }

        _textBox.ForeColor = _settings.DrawColor;

        // Тло поля контрастне до тексту: білий текст на білому полі не було б видно.
        _textBox.BackColor = _settings.DrawColor.GetBrightness() > 0.6f ? Color.FromArgb(50, 50, 50) : Color.White;
        ResizeTextBox();
    }

    private void ResizeTextBox()
    {
        var size = AnnotationRenderer.MeasureText(_textBox!.Text + "W", _textBox.Font);
        int lineHeight = _textBox.Font.Height;
        _textBox.Size = new Size(size.Width + lineHeight, Math.Max(size.Height, lineHeight * _textBox.Lines.Length) + S(4));
    }

    /// <summary>Перетворює введений текст на об'єкт. Повертає true, якщо поле було відкрите.</summary>
    private bool CommitText()
    {
        if (_textBox is null)
        {
            return false;
        }

        string text = _textBox.Text;

        // TextBox має внутрішній відступ: без поправки текст стрибнув би вбік після завершення введення.
        var location = _textBox.Location + (Size)_textBox.GetPositionFromCharIndex(0);
        var size = AnnotationRenderer.MeasureText(text, _textBox.Font);
        CloseTextBox();
        if (!string.IsNullOrWhiteSpace(text))
        {
            // Запас праворуч: курсив і деякі літери виходять за виміряну ширину.
            float pixels = _settings.TextFont.ToPixels(_dpi);
            size.Width += (int)(pixels / 2);
            AddAnnotation(new TextAnnotation(_settings.DrawColor, text, location, size, _settings.TextFont, pixels));
        }

        return true;
    }

    private void CloseTextBox()
    {
        var box = _textBox!;
        _textBox = null;
        Controls.Remove(box);
        box.Font.Dispose();
        box.Dispose();
        Focus();
    }

    private void CopyAndClose()
    {
        if (_selection.IsEmpty)
        {
            return;
        }

        using var image = CreateResult();
        try
        {
            ImageExporter.CopyToClipboard(image);
            if (_settings.AutoSaveOnCopy)
            {
                ImageExporter.SaveToFolder(image, _settings);
            }
        }
        catch (Exception e) when (IsOutputError(e))
        {
            // Overlay лишається відкритим: знімок не втрачено, можна обрати іншу теку.
            ShowError(e);
            return;
        }

        Close();
    }

    private void SaveAs()
    {
        if (_selection.IsEmpty)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Зберегти знімок",
            Filter = "PNG (*.png)|*.png|JPG (*.jpg)|*.jpg",
            FilterIndex = _settings.Format == ImageFileFormat.Png ? 1 : 2,
            AddExtension = true,
            InitialDirectory = _settings.SaveFolder,
            FileName = ScreenshotFileName.CreateStem(_settings.FileNameTemplate, DateTime.Now, _selection.Size),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var format = dialog.FilterIndex == 2 ? ImageFileFormat.Jpg : ImageFileFormat.Png;
        using var image = CreateResult();
        try
        {
            ImageExporter.Save(image, dialog.FileName, format, _settings.JpegQuality);
        }
        catch (Exception e) when (IsOutputError(e))
        {
            ShowError(e);
            return;
        }

        Close();
    }

    // GDI+ повідомляє про помилку запису файлу саме як ExternalException.
    private static bool IsOutputError(Exception e) =>
        e is IOException or UnauthorizedAccessException or global::System.Runtime.InteropServices.ExternalException;

    private void ShowError(Exception e) => MessageBox.Show(
        this, $"Не вдалося зберегти знімок.\n\n{e.Message}", "LocalShot", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private int S(int value) => (int)MathF.Round(value * _dpi / 96f);
}
