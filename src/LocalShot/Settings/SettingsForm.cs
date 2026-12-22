// src/LocalShot/Settings/SettingsForm.cs
using LocalShot.Core.Annotations;
using LocalShot.Core.Settings;
using LocalShot.Core.Storage;
using LocalShot.Input;
using LocalShot.Overlay;
using LocalShot.SystemIntegration;

namespace LocalShot.Settings;

/// <summary>Вікно налаштувань. Зміни застосовує викликач, коли діалог закрито кнопкою «Зберегти».</summary>
internal sealed class SettingsForm : Form
{
    private readonly AppSettings _original;
    private readonly HotkeyBox _hotkey = new() { Width = 200 };
    private readonly CheckBox _quiet = Check("Тихий режим у повноекранних іграх і програмах");
    private readonly CheckBox _autostart = Check("Запускати разом з Windows");
    private readonly CheckBox _autoSave = Check("«Копіювати» також зберігає файл у теку");
    private readonly TextBox _folder = new() { Width = 280 };
    private readonly TextBox _fileName = new() { Width = 280 };
    private readonly ComboBox _format = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 80 };
    private readonly NumericUpDown _quality = new() { Minimum = 1, Maximum = 100, Width = 80 };
    private readonly NumericUpDown _thickness = Thickness();
    private readonly NumericUpDown _highlighterThickness = Thickness();
    private readonly Button _color = new() { Width = 80, FlatStyle = FlatStyle.Flat };
    private readonly Button _highlighterColor = new() { Width = 80, FlatStyle = FlatStyle.Flat };
    private readonly Button _font = new() { AutoSize = true };
    private FontSpec _fontSpec;

    public SettingsForm(AppSettings settings, bool autostart)
    {
        _original = settings;
        _fontSpec = settings.TextFont;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9);
        Text = "Налаштування LocalShot";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(460, 330);

        LoadValues(settings, autostart);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(CreateGeneralPage());
        tabs.TabPages.Add(CreateSavingPage());
        tabs.TabPages.Add(CreateDrawingPage());

        var save = new Button { Text = "Зберегти", AutoSize = true, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Скасувати", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(6),
        };
        buttons.Controls.AddRange([cancel, save]);

        Controls.Add(tabs);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;
        ResumeLayout(performLayout: true);
    }

    public bool AutostartRequested => _autostart.Checked;

    public AppSettings Result => (_original with
    {
        Hotkey = _hotkey.Gesture,
        QuietModeInFullscreen = _quiet.Checked,
        AutoSaveOnCopy = _autoSave.Checked,
        SaveFolder = _folder.Text.Trim(),
        FileNameTemplate = _fileName.Text,
        Format = _format.SelectedIndex == 1 ? ImageFileFormat.Jpg : ImageFileFormat.Png,
        JpegQuality = (int)_quality.Value,
        DrawColor = _color.BackColor,
        HighlighterColor = _highlighterColor.BackColor,
        DrawThickness = (int)_thickness.Value,
        HighlighterThickness = (int)_highlighterThickness.Value,
        TextFont = _fontSpec,
    }).Normalized();

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Відносний шлях залежав би від робочої теки процесу, яка під час автозапуску інша.
        if (DialogResult == DialogResult.OK && !Path.IsPathFullyQualified(_folder.Text.Trim()))
        {
            MessageBox.Show(this, "Вкажіть повний шлях до теки, наприклад C:\\Знімки.", Text);
            e.Cancel = true;
        }

        base.OnFormClosing(e);
    }

    private static CheckBox Check(string text) => new() { Text = text, AutoSize = true };

    private static NumericUpDown Thickness() => new()
    {
        Minimum = AppSettings.MinThickness, Maximum = AppSettings.MaxThickness, Width = 80,
    };

    private static Label Caption(string text) => new()
    {
        Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 6),
    };

    private static TabPage Page(string title, params Control[][] rows)
    {
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, Padding = new Padding(10) };
        foreach (var row in rows)
        {
            int index = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            for (int i = 0; i < row.Length; i++)
            {
                table.Controls.Add(row[i], i, index);
            }

            if (row.Length == 1)
            {
                table.SetColumnSpan(row[0], 3);
            }
        }

        // Останній порожній рядок забирає вільне місце, інакше його отримав би рядок із контролами.
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowCount++;
        var page = new TabPage(title) { UseVisualStyleBackColor = true };
        page.Controls.Add(table);
        return page;
    }

    private void LoadValues(AppSettings settings, bool autostart)
    {
        _hotkey.Gesture = settings.Hotkey;
        _quiet.Checked = settings.QuietModeInFullscreen;
        _autostart.Checked = autostart;
        _autoSave.Checked = settings.AutoSaveOnCopy;
        _folder.Text = settings.SaveFolder;
        _fileName.Text = settings.FileNameTemplate;
        _format.Items.AddRange(["PNG", "JPG"]);
        _format.SelectedIndex = settings.Format == ImageFileFormat.Jpg ? 1 : 0;
        _quality.Value = settings.JpegQuality;
        _thickness.Value = settings.DrawThickness;
        _highlighterThickness.Value = settings.HighlighterThickness;
        _color.BackColor = settings.DrawColor;
        _highlighterColor.BackColor = settings.HighlighterColor;
        _color.Click += (_, _) => PickColor(_color);
        _highlighterColor.Click += (_, _) => PickColor(_highlighterColor);
        ShowFont();
        _font.Click += (_, _) =>
        {
            if (FontPicker.Show(this, _fontSpec) is { } font)
            {
                _fontSpec = font;
                ShowFont();
            }
        };
    }

    private TabPage CreateGeneralPage()
    {
        var hint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(410, 0),
            Text = "PrtScn зараз відкриває захоплення екрана Windows. Щоб клавіша працювала тут, "
                + "вимкніть у параметрах клавіатури перемикач, у назві якого є Print Screen.",
        };
        var open = new LinkLabel { Text = "Відкрити параметри клавіатури", AutoSize = true };
        open.LinkClicked += (_, _) => HotkeyConflict.OpenWindowsSettings();

        void UpdateHint() => hint.Visible = open.Visible = HotkeyConflict.WithWindowsCapture(_hotkey.Gesture);
        _hotkey.TextChanged += (_, _) => UpdateHint();
        UpdateHint();

        var quietHint = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(410, 0),
            ForeColor = SystemColors.GrayText,
            Text = "Гра не згортається: знімається весь монітор, знімок іде в буфер і файлом у теку.",
        };
        return Page("Загальні", [Caption("Клавіша знімка:"), _hotkey], [hint], [open], [_quiet], [quietHint], [_autostart]);
    }

    private TabPage CreateSavingPage()
    {
        var browse = new Button { Text = "…", Width = 36 };
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { SelectedPath = _folder.Text };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _folder.Text = dialog.SelectedPath;
            }
        };

        var insert = new Button { Text = "+", Width = 36 };
        var tokens = new ContextMenuStrip();
        foreach (var (token, description) in ScreenshotFileName.Tokens)
        {
            tokens.Items.Add($"{token}   {description}", null, (_, _) =>
            {
                _fileName.SelectedText = token;
                _fileName.Focus();
            });
        }

        tokens.Items.Add(new ToolStripSeparator());
        tokens.Items.Add("Типова назва", null, (_, _) => _fileName.Text = ScreenshotFileName.DefaultTemplate);
        insert.Click += (_, _) => tokens.Show(insert, new Point(0, insert.Height));
        insert.Disposed += (_, _) => tokens.Dispose();

        var example = new Label { AutoSize = true, MaximumSize = new Size(320, 0), ForeColor = SystemColors.GrayText };
        void UpdateExample() => example.Text = "Приклад: "
            + ScreenshotFileName.CreateStem(_fileName.Text, DateTime.Now, new Size(1920, 1080))
            + ScreenshotFileName.Extension(_format.SelectedIndex == 1 ? ImageFileFormat.Jpg : ImageFileFormat.Png)
            + "\nКнопка «+» додає дату, час або розмір. Якщо така назва вже є, додається _2.";
        _fileName.TextChanged += (_, _) => UpdateExample();
        _format.SelectedIndexChanged += (_, _) => UpdateExample();
        UpdateExample();

        void UpdateQuality() => _quality.Enabled = _format.SelectedIndex == 1;
        _format.SelectedIndexChanged += (_, _) => UpdateQuality();
        UpdateQuality();
        return Page("Збереження",
            [_autoSave],
            [Caption("Тека:"), _folder, browse],
            [Caption("Назва файлу:"), _fileName, insert],
            [new Label(), example],
            [Caption("Формат:"), _format],
            [Caption("Якість JPG:"), _quality]);
    }

    private TabPage CreateDrawingPage() => Page("Малювання",
        [Caption("Колір інструментів:"), _color],
        [Caption("Товщина ліній, пікс.:"), _thickness],
        [Caption("Колір маркера:"), _highlighterColor],
        [Caption("Товщина маркера, пікс.:"), _highlighterThickness],
        [Caption("Шрифт тексту:"), _font]);

    private void ShowFont() => _font.Text = $"{_fontSpec.Family}, {_fontSpec.SizePoints:0.#}"
        + (_fontSpec.Bold ? ", жирний" : "") + (_fontSpec.Italic ? ", курсив" : "");

    private void PickColor(Button button)
    {
        using var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            button.BackColor = dialog.Color;
        }
    }
}
