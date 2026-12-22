// src/LocalShot/Tray/TrayMenu.xaml.cs
using System.Windows.Interop;
using System.Windows.Threading;
using LocalShot.Interop;

namespace LocalShot.Tray;

using System.Windows;
using System.Windows.Controls;

/// <summary>Меню значка в треї.</summary>
internal sealed partial class TrayMenu : ContextMenu
{
    private readonly Action _takeScreenshot;
    private readonly Action _openFolder;
    private readonly Action _showSettings;
    private readonly Action _exit;
    private Action? _selected;

    public TrayMenu(Action takeScreenshot, Action openFolder, Action showSettings, Action exit)
    {
        _takeScreenshot = takeScreenshot;
        _openFolder = openFolder;
        _showSettings = showSettings;
        _exit = exit;
        InitializeComponent();
    }

    public void Open(string hotkey)
    {
        ScreenshotItem.InputGestureText = hotkey;
        _selected = null;
        IsOpen = true;
    }

    protected override void OnOpened(RoutedEventArgs e)
    {
        base.OnOpened(e);

        // Без активного вікна меню трею не закрилося б від кліку поза ним і не бачило б клавіатури.
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            NativeMethods.SetForegroundWindow(source.Handle);
        }

        Focus();
    }

    /// <summary>
    /// Дія виконується лише після повного закриття: інакше меню, яке ще згасає, потрапило б на знімок.
    /// </summary>
    protected override void OnClosed(RoutedEventArgs e)
    {
        base.OnClosed(e);
        if (_selected is { } action)
        {
            _selected = null;
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                // Вікна меню вже немає, але на екрані воно зникає лише з наступним кадром DWM.
                NativeMethods.DwmFlush();
                action();
            });
        }
    }

    private void OnScreenshotClick(object sender, RoutedEventArgs e) => _selected = _takeScreenshot;

    private void OnOpenFolderClick(object sender, RoutedEventArgs e) => _selected = _openFolder;

    private void OnSettingsClick(object sender, RoutedEventArgs e) => _selected = _showSettings;

    private void OnExitClick(object sender, RoutedEventArgs e) => _selected = _exit;
}
