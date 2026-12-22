// src/LocalShot/Settings/SettingsWindow.xaml.cs
using System.Windows.Interop;
using LocalShot.Core.Annotations;
using LocalShot.Core.Settings;
using LocalShot.Core.Storage;
using LocalShot.Overlay;
using LocalShot.SystemIntegration;

namespace LocalShot.Settings;

// Усередині namespace ці using мають перевагу над однойменними типами WinForms.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

/// <summary>Вікно налаштувань. Зміни застосовує викликач, коли вікно закрито кнопкою «Зберегти».</summary>
internal sealed partial class SettingsWindow : Window
{
    private readonly AppSettings _original;
    private FontSpec _font;

    public SettingsWindow(AppSettings settings, bool autostart)
    {
        _original = settings;
        _font = settings.TextFont;
        InitializeComponent();

        // За великого масштабу Windows екран може бути нижчим за типову висоту вікна.
        MaxHeight = SystemParameters.WorkArea.Height;

        foreach (var slider in new[] { DrawThickness, HighlighterThickness })
        {
            slider.Minimum = AppSettings.MinThickness;
            slider.Maximum = AppSettings.MaxThickness;
        }

        Hotkey.Gesture = settings.Hotkey;
        Quiet.IsChecked = settings.QuietModeInFullscreen;
        RunAtStartup.IsChecked = autostart;
        AutoSave.IsChecked = settings.AutoSaveOnCopy;
        Folder.Text = settings.SaveFolder;
        FileNameTemplate.Text = settings.FileNameTemplate;

        // Поле зі списку «Додати…» без попереднього кліку в тексті має потрапити в кінець назви.
        FileNameTemplate.CaretIndex = FileNameTemplate.Text.Length;
        Format.SelectedIndex = settings.Format == ImageFileFormat.Jpg ? 1 : 0;
        Quality.Value = settings.JpegQuality;
        DrawThickness.Value = settings.DrawThickness;
        HighlighterThickness.Value = settings.HighlighterThickness;
        SetColor(DrawColorButton, settings.DrawColor);
        SetColor(HighlighterColorButton, settings.HighlighterColor);
        ShowFont();
        UpdateWindowsCaptureHint();
        InsertToken.ContextMenu = CreateTokenMenu();
    }

    public bool AutostartRequested => RunAtStartup.IsChecked == true;

    public AppSettings Result => (_original with
    {
        Hotkey = Hotkey.Gesture,
        QuietModeInFullscreen = Quiet.IsChecked == true,
        AutoSaveOnCopy = AutoSave.IsChecked == true,
        SaveFolder = Folder.Text.Trim(),
        FileNameTemplate = FileNameTemplate.Text,
        Format = SelectedFormat,
        JpegQuality = (int)Quality.Value,
        DrawColor = GetColor(DrawColorButton),
        HighlighterColor = GetColor(HighlighterColorButton),
        DrawThickness = (int)DrawThickness.Value,
        HighlighterThickness = (int)HighlighterThickness.Value,
        TextFont = _font,
    }).Normalized();

    private ImageFileFormat SelectedFormat => Format.SelectedIndex == 1 ? ImageFileFormat.Jpg : ImageFileFormat.Png;

    private static void SetColor(Button button, System.Drawing.Color color) =>
        ((Rectangle)button.Content).Fill = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));

    private static System.Drawing.Color GetColor(Button button)
    {
        var color = ((SolidColorBrush)((Rectangle)button.Content).Fill).Color;
        return System.Drawing.Color.FromArgb(color.R, color.G, color.B);
    }

    private ContextMenu CreateTokenMenu()
    {
        var menu = new ContextMenu { PlacementTarget = InsertToken, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        foreach (var (token, description) in ScreenshotFileName.Tokens)
        {
            var item = new MenuItem { Header = token, InputGestureText = description };
            item.Click += (_, _) =>
            {
                FileNameTemplate.SelectedText = token;
                FileNameTemplate.CaretIndex = FileNameTemplate.SelectionStart + token.Length;
                FileNameTemplate.Focus();
            };
            menu.Items.Add(item);
        }

        var reset = new MenuItem { Header = "Повернути типову назву" };
        reset.Click += (_, _) => FileNameTemplate.Text = ScreenshotFileName.DefaultTemplate;
        menu.Items.Add(new Separator());
        menu.Items.Add(reset);
        return menu;
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        // Відносний шлях залежав би від робочої теки процесу, яка під час автозапуску інша.
        if (!System.IO.Path.IsPathFullyQualified(Folder.Text.Trim()))
        {
            MessageBox.Show(this, "Вкажіть повний шлях до теки, наприклад C:\\Знімки.", Title);
            Folder.Focus();
            return;
        }

        DialogResult = true;
    }

    private void OnHotkeyChanged(object sender, TextChangedEventArgs e) => UpdateWindowsCaptureHint();

    private void UpdateWindowsCaptureHint()
    {
        // Подія надходить і під час InitializeComponent, коли підказки ще немає.
        if (WindowsCaptureHint is not null)
        {
            WindowsCaptureHint.Visibility =
                HotkeyConflict.WithWindowsCapture(Hotkey.Gesture) ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void OnKeyboardSettingsClick(object sender, RoutedEventArgs e) => HotkeyConflict.OpenWindowsSettings();

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = "Тека для знімків" };
        if (Directory.Exists(Folder.Text))
        {
            dialog.InitialDirectory = Folder.Text;
        }

        if (dialog.ShowDialog(this) == true)
        {
            Folder.Text = dialog.FolderName;
        }
    }

    private void OnInsertTokenClick(object sender, RoutedEventArgs e) => InsertToken.ContextMenu!.IsOpen = true;

    private void OnFileNameChanged(object sender, TextChangedEventArgs e) => UpdateExample();

    private void OnFormatChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateExample();
        QualityRow.Visibility = SelectedFormat == ImageFileFormat.Jpg ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateExample() => FileNameExample.Text = "Приклад: "
        + ScreenshotFileName.CreateStem(FileNameTemplate.Text, DateTime.Now, new System.Drawing.Size(1920, 1080))
        + ScreenshotFileName.Extension(SelectedFormat)
        + "\nЯкщо така назва вже є, додається _2.";

    private void OnColorClick(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        using var dialog = new System.Windows.Forms.ColorDialog { Color = GetColor(button), FullOpen = true };
        if (dialog.ShowDialog(new FormsOwner(this)) == System.Windows.Forms.DialogResult.OK)
        {
            SetColor(button, dialog.Color);
        }
    }

    private void OnFontClick(object sender, RoutedEventArgs e)
    {
        if (FontPicker.Show(new FormsOwner(this), _font) is { } font)
        {
            _font = font;
            ShowFont();
        }
    }

    private void ShowFont() => FontButton.Content = $"{_font.Family}, {_font.SizePoints:0.#}"
        + (_font.Bold ? ", жирний" : "") + (_font.Italic ? ", курсив" : "");

    /// <summary>Дає системним діалогам WinForms вікно-власника з WPF.</summary>
    private sealed class FormsOwner(Window window) : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; } = new WindowInteropHelper(window).Handle;
    }
}
