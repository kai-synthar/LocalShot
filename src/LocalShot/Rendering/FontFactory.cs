// src/LocalShot/Rendering/FontFactory.cs
using LocalShot.Core.Annotations;

namespace LocalShot.Rendering;

internal static class FontFactory
{
    /// <summary>
    /// Шрифт у пікселях. Частина гарнітур не має звичайного накреслення, а збережений шрифт
    /// могли видалити із системи: в обох випадках береться найближчий доступний варіант.
    /// </summary>
    public static Font Create(FontSpec spec, float pixelSize)
    {
        var style = (spec.Bold ? FontStyle.Bold : 0) | (spec.Italic ? FontStyle.Italic : 0);
        try
        {
            using var family = new FontFamily(spec.Family);
            foreach (var candidate in new[] { style, FontStyle.Regular, FontStyle.Bold, FontStyle.Italic })
            {
                if (family.IsStyleAvailable(candidate))
                {
                    return new Font(family, pixelSize, candidate, GraphicsUnit.Pixel);
                }
            }
        }
        catch (ArgumentException)
        {
            // Гарнітури немає в системі.
        }

        return new Font(FontFamily.GenericSansSerif, pixelSize, style, GraphicsUnit.Pixel);
    }
}
