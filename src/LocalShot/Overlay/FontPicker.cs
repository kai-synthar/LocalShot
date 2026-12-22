// src/LocalShot/Overlay/FontPicker.cs
using LocalShot.Core.Annotations;
using LocalShot.Rendering;

namespace LocalShot.Overlay;

/// <summary>Системний діалог шрифту: усі встановлені гарнітури й довільний розмір.</summary>
internal static class FontPicker
{
    public static FontSpec? Show(IWin32Window owner, FontSpec current)
    {
        using var initial = FontFactory.Create(current, current.SizePoints);
        using var inPoints = new Font(initial.FontFamily, current.SizePoints, initial.Style, GraphicsUnit.Point);
        using var dialog = new FontDialog
        {
            Font = inPoints,
            ShowEffects = false,
            FontMustExist = true,
            MinSize = (int)FontSpec.MinSize,
            MaxSize = (int)FontSpec.MaxSize,
        };
        try
        {
            return dialog.ShowDialog(owner) == DialogResult.OK
                ? new FontSpec(dialog.Font.Name, dialog.Font.SizeInPoints, dialog.Font.Bold, dialog.Font.Italic)
                : null;
        }
        catch (ArgumentException)
        {
            // Діалог показує й растрові та Type 1 шрифти, яких GDI+ не підтримує.
            MessageBox.Show(owner, "Цей шрифт не підтримується. Виберіть шрифт TrueType.", "LocalShot");
            return null;
        }
    }
}
