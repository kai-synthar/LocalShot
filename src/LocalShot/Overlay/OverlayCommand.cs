// src/LocalShot/Overlay/OverlayCommand.cs
using LocalShot.Core.Annotations;

namespace LocalShot.Overlay;

internal enum OverlayCommand
{
    SelectTool,
    SelectColor,
    CustomColor,
    ThicknessDown,
    ThicknessUp,
    ThicknessValue,
    ChooseFont,
    Undo,
    Save,
    Copy,
    Close,
}

/// <summary>Кнопка панелі. <see cref="Bounds"/> уже в координатах overlay.</summary>
internal sealed record OverlayButton(
    OverlayCommand Command, Rectangle Bounds, string Tooltip, ToolKind Tool = ToolKind.None, Color Color = default)
{
    /// <summary>Напис із товщиною лише показує значення й не натискається.</summary>
    public bool IsInteractive => Command != OverlayCommand.ThicknessValue;
}
