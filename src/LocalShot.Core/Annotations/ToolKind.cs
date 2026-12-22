// src/LocalShot.Core/Annotations/ToolKind.cs
namespace LocalShot.Core.Annotations;

/// <summary>Інструмент вертикальної панелі. <see cref="None"/> означає роботу із самою рамкою виділення.</summary>
public enum ToolKind
{
    None,
    Pencil,
    Line,
    Arrow,
    Rectangle,
    Ellipse,
    Highlighter,
    Text,
}
