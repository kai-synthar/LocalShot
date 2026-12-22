// src/LocalShot.Core/Annotations/AnnotationDocument.cs
using System.Drawing;

namespace LocalShot.Core.Annotations;

/// <summary>
/// Малюнок поверх знімка. Історія Undo необмежена до закриття overlay:
/// об'єкти зберігаються як вектори, тому пам'яті це майже не коштує.
/// </summary>
public sealed class AnnotationDocument
{
    private readonly List<Annotation> _items = [];

    public int Count => _items.Count;

    public void Add(Annotation annotation) => _items.Add(annotation);

    /// <summary>Прибирає останній об'єкт і повертає його, щоб UI перемалював лише його область.</summary>
    public Annotation? Undo()
    {
        if (_items.Count == 0)
        {
            return null;
        }

        var last = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        return last;
    }

    /// <summary>
    /// Порядок рендерингу: спершу всі мазки маркера, потім решта. Так маркер завжди лежить
    /// під іншими штрихами, навіть якщо намальований пізніше. <paramref name="live"/> — ще не завершений об'єкт.
    /// </summary>
    public IEnumerable<Annotation> InRenderOrder(Rectangle area, Annotation? live = null)
    {
        var all = (live is null ? _items : _items.Append(live)).Where(a => a.Bounds.IntersectsWith(area)).ToList();
        return all.Where(a => a is HighlighterAnnotation).Concat(all.Where(a => a is not HighlighterAnnotation));
    }
}
