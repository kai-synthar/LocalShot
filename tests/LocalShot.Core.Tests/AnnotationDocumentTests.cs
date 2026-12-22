// tests/LocalShot.Core.Tests/AnnotationDocumentTests.cs
using System.Drawing;
using LocalShot.Core.Annotations;

namespace LocalShot.Core.Tests;

public class AnnotationDocumentTests
{
    private static readonly Rectangle Everything = new(-10000, -10000, 20000, 20000);

    [Fact]
    public void МаркерРендеритьсяПідІншимиШтрихами()
    {
        var doc = new AnnotationDocument();
        var line = new ShapeAnnotation(ToolKind.Line, Color.Red, 3, new(0, 0), new(10, 10));
        var marker = new HighlighterAnnotation(Color.Yellow, 20, [new(0, 0), new(10, 10)], false);
        doc.Add(line);
        Assert.Equal([marker, line], doc.InRenderOrder(Everything, live: marker));
        doc.Add(marker);
        Assert.Equal([marker, line], doc.InRenderOrder(Everything));
    }

    [Fact]
    public void Undo_ПрибираєЗаПорядкомСтворення()
    {
        var doc = new AnnotationDocument();
        var a = new PencilAnnotation(Color.Red, 3, [new(1, 1)]);
        var b = new PencilAnnotation(Color.Blue, 3, [new(2, 2)]);
        doc.Add(a);
        doc.Add(b);
        Assert.Same(b, doc.Undo());
        Assert.Same(a, doc.Undo());
        Assert.Null(doc.Undo());
    }

    [Fact]
    public void InRenderOrder_ПропускаєОбєктиПозаОбластю()
    {
        var doc = new AnnotationDocument();
        doc.Add(new PencilAnnotation(Color.Red, 3, [new(500, 500)]));
        Assert.Empty(doc.InRenderOrder(new(0, 0, 100, 100)));
    }
}
