// src/LocalShot/Input/GlobalHotkey.cs
using LocalShot.Core.Settings;
using LocalShot.Interop;

namespace LocalShot.Input;

/// <summary>
/// Глобальний хоткей через RegisterHotKey. Системний keyboard hook не використовується навмисно:
/// він бачив би всі натискання клавіш, що суперечить приватності.
/// </summary>
internal sealed class GlobalHotkey : NativeWindow, IDisposable
{
    private const int Id = 1;
    private bool _registered;

    public GlobalHotkey() => CreateHandle(new CreateParams());

    public event EventHandler? Pressed;

    /// <summary>Замінює поточну комбінацію. Повертає false, якщо її вже зайняла інша програма.</summary>
    public bool Register(HotkeyGesture gesture)
    {
        Unregister();
        _registered = NativeMethods.RegisterHotKey(
            Handle, Id, (int)gesture.Modifiers | NativeMethods.MOD_NOREPEAT, gesture.VirtualKey);
        return _registered;
    }

    public void Unregister()
    {
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(Handle, Id);
            _registered = false;
        }
    }

    public void Dispose()
    {
        Unregister();
        DestroyHandle();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
            return;
        }

        base.WndProc(ref m);
    }
}
