using System.Drawing;
using MultiImageCanvas;
using Xunit;

namespace MultiImageCanvas.Tests;

public class CanvasClipboardTests
{
    [Fact]
    public void CreateItem_PreservesStateAcrossCanvasesAndOwnsAnIndependentImage()
    {
        using var sourceImage = new Bitmap(32, 24);
        var source = new CanvasItem
        {
            Image = sourceImage,
            Path = "source.png",
            Dest = new RectangleF(10, 20, 300, 200),
            Crop = new RectangleF(2, 3, 20, 15),
            Rotation = 37,
            FlipH = true,
            FlipV = true,
            Opacity = 0.65f,
            Visible = false,
            IsPlaceholder = true,
            IsAnimated = false,
        };

        using var clipboard = CanvasItemClipboard.Create(source, Guid.NewGuid());
        var pasted = clipboard.CreateItem(Guid.NewGuid(), 24);
        try
        {
            Assert.NotSame(source.Image, pasted.Image);
            Assert.Equal(source.Path, pasted.Path);
            Assert.Equal(source.Snapshot(), pasted.Snapshot());
            Assert.Equal(source.IsPlaceholder, pasted.IsPlaceholder);
        }
        finally
        {
            pasted.Image.Dispose();
        }
    }

    [Fact]
    public void CreateItem_OffsetsOnlyWhenPastingIntoSourceCanvas()
    {
        using var sourceImage = new Bitmap(10, 10);
        var documentId = Guid.NewGuid();
        var source = new CanvasItem
        {
            Image = sourceImage,
            Path = "source.png",
            Dest = new RectangleF(10, 20, 30, 40),
            Crop = new RectangleF(0, 0, 10, 10),
        };

        using var clipboard = CanvasItemClipboard.Create(source, documentId);
        var sameCanvas = clipboard.CreateItem(documentId, 12);
        var otherCanvas = clipboard.CreateItem(Guid.NewGuid(), 12);
        try
        {
            Assert.Equal(new RectangleF(22, 32, 30, 40), sameCanvas.Dest);
            Assert.Equal(source.Dest, otherCanvas.Dest);
        }
        finally
        {
            sameCanvas.Image.Dispose();
            otherCanvas.Image.Dispose();
        }
    }

    [Fact]
    public void CanvasSurface_PastesAcrossDocumentsAndSupportsUndoRedo()
    {
        using var sourceDocument = new CanvasDocument("Source");
        using var targetDocument = new CanvasDocument("Target");
        using var canvas = new CanvasSurface();
        var sourceImage = new Bitmap(16, 12);
        sourceDocument.RegisterImage(sourceImage);
        var source = new CanvasItem
        {
            Image = sourceImage,
            Path = "source.png",
            Dest = new RectangleF(40, 50, 160, 120),
            Crop = new RectangleF(1, 2, 10, 8),
            Rotation = 15,
            FlipH = true,
            Opacity = 0.8f,
        };
        sourceDocument.Items.Add(source);
        canvas.Document = sourceDocument;
        canvas.Select(source);
        var expectedState = source.Snapshot();

        using var clipboard = canvas.CopySelected();
        Assert.NotNull(clipboard);
        canvas.Document = null;
        sourceDocument.Dispose();
        canvas.Document = targetDocument;
        canvas.Paste(clipboard!);

        Assert.Single(targetDocument.Items);
        Assert.Equal(expectedState, targetDocument.Items[0].Snapshot());
        Assert.NotSame(source.Image, targetDocument.Items[0].Image);

        canvas.Undo();
        Assert.Empty(targetDocument.Items);
        canvas.Redo();
        Assert.Single(targetDocument.Items);
    }
}
