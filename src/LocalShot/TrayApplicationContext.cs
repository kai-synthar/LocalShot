// src/LocalShot/TrayApplicationContext.cs
using System.Diagnostics;
using System.Runtime.InteropServices;
using LocalShot.Capture;
using LocalShot.Core.Settings;
using LocalShot.Input;
using LocalShot.Output;
using LocalShot.Overlay;
using LocalShot.Settings;
using LocalShot.SystemIntegration;

namespace LocalShot;

/// <summary>Життєвий цикл програми: значок у треї, хоткей і запуск знімка.</summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly GlobalHotkey _hotkey = new();
    private readonly NotifyIcon _tray;
    private AppSettings _settings;
    private bool _busy;

    public TrayApplicationContext()
    {
        _settings = _store.Load();

        var menu = new ContextMenuStrip();
        menu.Items.Add("Зробити знімок", null, (_, _) => TakeScreenshot(allowQuiet: false));
        menu.Items.Add("Відкрити теку знімків", null, (_, _) => OpenFolder());
        menu.Items.Add("Налаштування…", null, (_, _) => ShowSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Вийти", null, (_, _) => ExitThread());

        using var iconStream = typeof(TrayApplicationContext).Assembly.GetManifestResourceStream("LocalShot.ico")!;
        _tray = new NotifyIcon
        {
            Icon = new Icon(iconStream, SystemInformation.SmallIconSize),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => TakeScreenshot(allowQuiet: false);
        _hotkey.Pressed += (_, _) => TakeScreenshot(allowQuiet: true);
        ApplyHotkey();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hotkey.Dispose();
            _tray.Visible = false;
            _tray.ContextMenuStrip?.Dispose();
            _tray.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ApplyHotkey()
    {
        string name = HotkeyBox.Describe(_settings.Hotkey);
        _tray.Text = $"LocalShot ({name})";
        if (!_hotkey.Register(_settings.Hotkey))
        {
            ShowWarning($"Клавішу {name} зайняла інша програма. Виберіть іншу в налаштуваннях.");
        }
        else if (SnippingToolConflict.Exists(_settings.Hotkey))
        {
            ShowWarning("Windows віддає PrtScn програмі «Ножиці». Як це вимкнути, написано в налаштуваннях LocalShot.");
        }
    }

    private void TakeScreenshot(bool allowQuiet)
    {
        // Хоткей може спрацювати, коли overlay чи налаштування вже відкриті.
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            if (allowQuiet && _settings.QuietModeInFullscreen && FullscreenDetector.FindFullscreenMonitor() is { } monitor)
            {
                TakeQuietScreenshot(monitor);
                return;
            }

            var area = SystemInformation.VirtualScreen;
            using var overlay = new OverlayForm(ScreenCapture.CaptureArea(area), area, _settings, SaveSettings);
            overlay.ShowDialog();
        }
        catch (Exception e) when (e is ExternalException or IOException or UnauthorizedAccessException)
        {
            ShowWarning($"Знімок не вдався: {e.Message}");
        }
        finally
        {
            _busy = false;
        }
    }

    /// <summary>
    /// Жодне вікно не з'являється, тому гра не втрачає фокус. Файл зберігається незалежно від
    /// <see cref="AppSettings.AutoSaveOnCopy"/>: під час гри вставити знімок із буфера нікуди.
    /// </summary>
    private void TakeQuietScreenshot(Screen monitor)
    {
        using var image = ScreenCapture.CaptureMonitor(monitor);
        ImageExporter.SaveToFolder(image, _settings);
        ImageExporter.CopyToClipboard(image);
    }

    private void ShowSettings()
    {
        if (_busy)
        {
            return;
        }

        _busy = true;

        // Інакше натискання поточної комбінації в полі хоткея робило б знімок.
        _hotkey.Unregister();
        try
        {
            using var form = new SettingsForm(_settings, Autostart.IsEnabled);
            if (form.ShowDialog() == DialogResult.OK)
            {
                SaveSettings(form.Result);
                Autostart.Set(form.AutostartRequested);
            }
        }
        catch (Exception e) when (e is UnauthorizedAccessException or global::System.Security.SecurityException)
        {
            ShowWarning($"Автозапуск не змінено: {e.Message}");
        }
        finally
        {
            _busy = false;
            ApplyHotkey();
        }
    }

    private void SaveSettings(AppSettings settings)
    {
        _settings = settings;
        try
        {
            _store.Save(settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ShowWarning($"Налаштування не збережено: {e.Message}");
        }
    }

    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(_settings.SaveFolder);
            using var process = Process.Start(new ProcessStartInfo(_settings.SaveFolder) { UseShellExecute = true });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or global::System.ComponentModel.Win32Exception)
        {
            ShowWarning($"Теку не відкрито: {e.Message}");
        }
    }

    private void ShowWarning(string text) => _tray.ShowBalloonTip(5000, "LocalShot", text, ToolTipIcon.Warning);
}
