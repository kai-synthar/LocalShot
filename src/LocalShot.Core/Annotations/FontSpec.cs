// src/LocalShot.Core/Annotations/FontSpec.cs
namespace LocalShot.Core.Annotations;

/// <summary>Опис шрифту, придатний для JSON і незалежний від GDI+. Розмір у пунктах.</summary>
public sealed record FontSpec(string Family, float SizePoints, bool Bold = false, bool Italic = false)
{
    public const float MinSize = 6f;
    public const float MaxSize = 400f;

    public static FontSpec Default { get; } = new("Segoe UI", 16f);

    public float ToPixels(int dpi) => SizePoints * dpi / 72f;
}
