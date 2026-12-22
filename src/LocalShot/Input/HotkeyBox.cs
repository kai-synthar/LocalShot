// src/LocalShot/Input/HotkeyBox.cs
using LocalShot.Core.Settings;

namespace LocalShot.Input;

// Усередині namespace ці using мають перевагу над однойменними типами WinForms.
using System.Windows.Controls;
using System.Windows.Input;

/// <summary>Поле, яке записує натиснуту комбінацію замість тексту.</summary>
internal sealed class HotkeyBox : TextBox
{
    private HotkeyGesture _gesture = HotkeyGesture.Default;

    public HotkeyBox()
    {
        IsReadOnly = true;
        Text = HotkeyText.Describe(_gesture);

        // Стиль теми призначений рівно для TextBox, похідний клас сам його не отримує.
        SetResourceReference(StyleProperty, typeof(TextBox));
    }

    public HotkeyGesture Gesture
    {
        get => _gesture;
        set
        {
            _gesture = value;
            Text = HotkeyText.Describe(value);
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // Tab та Escape лишаються вікну, інакше з поля не вийти з клавіатури.
        if (ActualKey(e) is Key.Tab or Key.Escape)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        TryAccept(ActualKey(e));
        e.Handled = true;
    }

    // Для PrtScn Windows надсилає вікну лише WM_KEYUP, тому KeyDown її не бачить.
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if (ActualKey(e) == Key.Snapshot)
        {
            TryAccept(Key.Snapshot);
            e.Handled = true;
        }

        base.OnPreviewKeyUp(e);
    }

    // З утриманим Alt WPF повідомляє Key.System, а справжню клавішу кладе в SystemKey.
    private static Key ActualKey(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key;

    private void TryAccept(Key key)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt
            or Key.LWin or Key.RWin)
        {
            return;
        }

        var pressed = Keyboard.Modifiers;
        var modifiers = HotkeyModifiers.None;
        if (pressed.HasFlag(ModifierKeys.Control)) modifiers |= HotkeyModifiers.Control;
        if (pressed.HasFlag(ModifierKeys.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (pressed.HasFlag(ModifierKeys.Shift)) modifiers |= HotkeyModifiers.Shift;

        var gesture = new HotkeyGesture(modifiers, KeyInterop.VirtualKeyFromKey(key));
        if (gesture.IsValid)
        {
            Gesture = gesture;
        }
    }
}
