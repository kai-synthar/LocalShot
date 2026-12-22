// src/LocalShot.Core/Settings/HotkeyGesture.cs
namespace LocalShot.Core.Settings;

/// <summary>Модифікатори зі значеннями, які очікує Win32 RegisterHotKey.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>Глобальна комбінація клавіш. <paramref name="VirtualKey"/> — код Win32 VK_*.</summary>
public sealed record HotkeyGesture(HotkeyModifiers Modifiers, int VirtualKey)
{
    public const int VkSnapshot = 0x2C;

    public static HotkeyGesture Default { get; } = new(HotkeyModifiers.None, VkSnapshot);

    /// <summary>
    /// Без модифікатора дозволені лише PrtScn, Pause, Scroll Lock та F1–F24:
    /// інакше глобальний хоткей відібрав би звичайну клавішу в усіх програм.
    /// </summary>
    public bool IsValid => VirtualKey is > 0 and < 256
        && ((Modifiers & ~HotkeyModifiers.Shift) != 0
            || VirtualKey is VkSnapshot or 0x13 or 0x91 or (>= 0x70 and <= 0x87));
}
