// src/LocalShot/Input/HotkeyText.cs
using LocalShot.Core.Settings;

namespace LocalShot.Input;

internal static class HotkeyText
{
    /// <summary>Назва комбінації для людини, наприклад «Ctrl + Shift + S».</summary>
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
}
