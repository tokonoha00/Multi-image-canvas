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

        using var clipboard = CanvasItemClipboard.Create(source);
        var pasted = clipboard.CreateItem(new PointF(500, 400));
        try
        {
            Assert.NotSame(source.Image, pasted.Image);
            Assert.Equal(source.Path, pasted.Path);
            Assert.Equal(new RectangleF(350, 300, 300, 200), pasted.Dest);
            Assert.Equal(source.Crop, pasted.Crop);
            Assert.Equal(source.Rotation, pasted.Rotation);
            Assert.Equal(source.FlipH, pasted.FlipH);
            Assert.Equal(source.FlipV, pasted.FlipV);
            Assert.Equal(source.Opacity, pasted.Opacity);
            Assert.Equal(source.Visible, pasted.Visible);
            Assert.Equal(source.IsPlaceholder, pasted.IsPlaceholder);
        }
        finally
        {
            pasted.Image.Dispose();
        }
    }

    [Fact]
    public void CreateItem_CentersImageAtTargetViewportPoint()
    {
        using var sourceImage = new Bitmap(10, 10);
        var source = new CanvasItem
        {
            Image = sourceImage,
            Path = "source.png",
            Dest = new RectangleF(10, 20, 30, 40),
            Crop = new RectangleF(0, 0, 10, 10),
        };

        using var clipboard = CanvasItemClipboard.Create(source);
        var pasted = clipboard.CreateItem(new PointF(200, 150));
        try
        {
            Assert.Equal(new RectangleF(185, 130, 30, 40), pasted.Dest);
        }
        finally
        {
            pasted.Image.Dispose();
        }
    }

    [Fact]
    public void CanvasSurface_PastesAcrossDocumentsAndSupportsUndoRedo()
    {
        using var sourceDocument = new CanvasDocument("Source");
        using var targetDocument = new CanvasDocument("Target");
        using var canvas = new CanvasSurface();
        canvas.Size = new Size(800, 600);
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
        using var clipboard = canvas.CopySelected();
        Assert.NotNull(clipboard);
        canvas.Document = null;
        sourceDocument.Dispose();
        targetDocument.Zoom = 2f;
        targetDocument.Scroll = new PointF(100, 50);
        canvas.Document = targetDocument;
        canvas.Paste(clipboard!);

        Assert.Single(targetDocument.Items);
        Assert.Equal(new RectangleF(170, 115, 160, 120), targetDocument.Items[0].Dest);
        Assert.Equal(source.Crop, targetDocument.Items[0].Crop);
        Assert.Equal(source.Rotation, targetDocument.Items[0].Rotation);
        Assert.Equal(source.FlipH, targetDocument.Items[0].FlipH);
        Assert.Equal(source.Opacity, targetDocument.Items[0].Opacity);
        Assert.NotSame(source.Image, targetDocument.Items[0].Image);

        canvas.Undo();
        Assert.Empty(targetDocument.Items);
        canvas.Redo();
        Assert.Single(targetDocument.Items);
    }
}
