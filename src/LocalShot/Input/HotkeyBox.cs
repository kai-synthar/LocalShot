// src/LocalShot/Input/HotkeyBox.cs
using System.ComponentModel;
using LocalShot.Core.Settings;

namespace LocalShot.Input;

/// <summary>Поле, яке записує натиснуту комбінацію замість тексту.</summary>
internal sealed class HotkeyBox : TextBox
{
    private HotkeyGesture _gesture = HotkeyGesture.Default;

    public HotkeyBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        Text = Describe(_gesture);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public HotkeyGesture Gesture
    {
        get => _gesture;
        set
        {
            _gesture = value;
            Text = Describe(value);
        }
    }

    public static string Describe(HotkeyGesture gesture)
    {
        var parts = new List<string>();
        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (gesture.Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        parts.Add(gesture.VirtualKey == HotkeyGesture.VkSnapshot ? "PrtScn" : ((Keys)gesture.VirtualKey).ToString());
        return string.Join(" + ", parts);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Tab та Escape лишаються діалогу, інакше з поля не вийти з клавіатури.
        if (keyData is Keys.Tab or (Keys.Shift | Keys.Tab) or Keys.Escape)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        TryAccept(keyData);
        return true;
    }

    // Для PrtScn Windows надсилає вікну лише WM_KEYUP, тому KeyDown її не бачить.
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.PrintScreen)
        {
            TryAccept(e.KeyData);
        }

        base.OnKeyUp(e);
    }

    private void TryAccept(Keys keyData)
    {
        var modifiers = HotkeyModifiers.None;
        if (keyData.HasFlag(Keys.Control)) modifiers |= HotkeyModifiers.Control;
        if (keyData.HasFlag(Keys.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (keyData.HasFlag(Keys.Shift)) modifiers |= HotkeyModifiers.Shift;

        var key = keyData & Keys.KeyCode;
        var gesture = new HotkeyGesture(modifiers, (int)key);
        if (key is not (Keys.ControlKey or Keys.ShiftKey or Keys.Menu) && gesture.IsValid)
        {
            Gesture = gesture;
        }
    }
}
