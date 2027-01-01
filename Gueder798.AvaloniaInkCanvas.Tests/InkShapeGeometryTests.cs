using Avalonia;

using DotNetCampus.Numerics;
using DotNetCampus.Numerics.Geometry;

using Gueder798.Inking;
using Gueder798.Inking.Erasing;
using Gueder798.Inking.Shapes;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

namespace Gueder798.AvaloniaInkCanvas.Tests;

[TestClass]
public class InkShapeGeometryTests
{
    private static readonly Rect CanvasBounds = new(0, 0, 400, 300);

    private static InkShapeDraft CreateDraft(InkShapeKind kind, double startX, double startY, double endX, double endY,
        float thickness = 10f)
    {
        return new InkShapeDraft(kind, 1, new Point2D(startX, startY), new Point2D(endX, endY), SKColors.Red, thickness);
    }

    [TestMethod]
    public void Rectangle_NormalizesAllDragDirectionsToAxisAlignedBounds()
    {
        var cases = new[]
        {
            (100d, 80d, 20d, 30d),
            (20d, 30d, 100d, 80d),
            (100d, 30d, 20d, 80d),
            (20d, 80d, 100d, 30d),
        };

        foreach (var (startX, startY, endX, endY) in cases)
        {
            var draft = CreateDraft(InkShapeKind.Rectangle, startX, startY, endX, endY);
            Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

            Assert.AreEqual(20d, geometry.Left, 1e-9);
            Assert.AreEqual(30d, geometry.Top, 1e-9);
            Assert.AreEqual(100d, geometry.Right, 1e-9);
            Assert.AreEqual(80d, geometry.Bottom, 1e-9);
        }
    }

    [TestMethod]
    public void Rectangle_OutlineIsExactHollowAxisAlignedRing()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 100, 80, 20, 30);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

        using var path = InkShapeOutlineBuilder.BuildPath(geometry, 10f);

        Assert.AreEqual(SKPathFillType.EvenOdd, path.FillType);
        Assert.AreEqual(15f, path.Bounds.Left, 1e-4f);
        Assert.AreEqual(25f, path.Bounds.Top, 1e-4f);
        Assert.AreEqual(105f, path.Bounds.Right, 1e-4f);
        Assert.AreEqual(85f, path.Bounds.Bottom, 1e-4f);

        // 内部为空，四条边带和四个尖角均被填充。
        Assert.IsFalse(path.Contains(60f, 55f));
        Assert.IsTrue(path.Contains(20f, 55f));
        Assert.IsTrue(path.Contains(60f, 30f));
        Assert.IsTrue(path.Contains(100f, 55f));
        Assert.IsTrue(path.Contains(60f, 80f));
        Assert.IsTrue(path.Contains(16f, 26f));
        Assert.IsFalse(path.Contains(26f, 36f));
    }

    [TestMethod]
    public void Rectangle_ThinRectangleDegradesToSolidAxisAlignedRectangle()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 20, 30, 28, 70, thickness: 10f);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

        using var path = InkShapeOutlineBuilder.BuildPath(geometry, 10f);

        Assert.AreEqual(15f, path.Bounds.Left, 1e-4f);
        Assert.AreEqual(25f, path.Bounds.Top, 1e-4f);
        Assert.AreEqual(33f, path.Bounds.Right, 1e-4f);
        Assert.AreEqual(75f, path.Bounds.Bottom, 1e-4f);
        Assert.IsTrue(path.Contains(24f, 50f));
    }

    [TestMethod]
    public void Line_HasExactButtEndpointsAndUniformWidth()
    {
        var draft = CreateDraft(InkShapeKind.Line, 10, 10, 50, 10, thickness: 6f);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

        using var path = InkShapeOutlineBuilder.BuildPath(geometry, 6f);

        // 平头端点：横向范围严格等于起止点，不向两端额外延伸。
        Assert.AreEqual(10f, path.Bounds.Left, 1e-4f);
        Assert.AreEqual(7f, path.Bounds.Top, 1e-4f);
        Assert.AreEqual(50f, path.Bounds.Right, 1e-4f);
        Assert.AreEqual(13f, path.Bounds.Bottom, 1e-4f);
        Assert.IsTrue(path.Contains(10.1f, 10f));
        Assert.IsTrue(path.Contains(49.9f, 10f));
        Assert.IsFalse(path.Contains(6.9f, 10f));
        Assert.IsFalse(path.Contains(53.1f, 10f));
    }

    [TestMethod]
    public void PreviewAndFinalStroke_UseIdenticalPath()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 30, 40, 220, 180, thickness: 12f);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

        using var preview = InkShapeStrokeFactory.CreatePreview(geometry, SKColors.Red, 12f);
        using var stroke = InkShapeStrokeFactory.CreateStroke(geometry, SKColors.Red, 12f);

        Assert.AreEqual(preview.Path.PointCount, stroke.Path.PointCount);
        var previewPoints = preview.Path.Points;
        var finalPoints = stroke.Path.Points;
        for (var i = 0; i < previewPoints.Length; i++)
        {
            Assert.AreEqual(previewPoints[i].X, finalPoints[i].X, 1e-5f);
            Assert.AreEqual(previewPoints[i].Y, finalPoints[i].Y, 1e-5f);
        }

        Assert.AreEqual(InkStrokeGeometryKind.Rectangle, stroke.GeometryKind);
        Assert.IsTrue(stroke.IsClosedGeometry);
        Assert.IsTrue(stroke.IgnorePressure);
        Assert.IsNull(stroke.InkStrokeRenderer);
    }

    [TestMethod]
    public void Rectangle_CenterlineContainsExactCornersAndClosesAtStart()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 100, 80, 20, 30);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));

        var points = InkShapeOutlineBuilder.CreateCenterlinePoints(geometry, 10f);

        Assert.IsTrue(points.Any(p => p.X == 20d && p.Y == 30d));
        Assert.IsTrue(points.Any(p => p.X == 100d && p.Y == 30d));
        Assert.IsTrue(points.Any(p => p.X == 100d && p.Y == 80d));
        Assert.IsTrue(points.Any(p => p.X == 20d && p.Y == 80d));
        Assert.AreEqual(20d, points[0].X);
        Assert.AreEqual(30d, points[0].Y);
        Assert.AreEqual(20d, points[^1].X);
        Assert.AreEqual(30d, points[^1].Y);
    }

    [TestMethod]
    public void Geometry_ClampsToCanvasAndRejectsTooSmallDrags()
    {
        var clamped = CreateDraft(InkShapeKind.Rectangle, -20, -10, 500, 400);
        Assert.IsTrue(InkShapeGeometry.TryCreate(clamped, CanvasBounds, out var clampedGeometry));
        Assert.AreEqual(0d, clampedGeometry.Left);
        Assert.AreEqual(0d, clampedGeometry.Top);
        Assert.AreEqual(400d, clampedGeometry.Right);
        Assert.AreEqual(300d, clampedGeometry.Bottom);

        Assert.IsFalse(InkShapeGeometry.TryCreate(
            CreateDraft(InkShapeKind.Rectangle, 10, 10, 11.5, 50), CanvasBounds, out _));
        Assert.IsFalse(InkShapeGeometry.TryCreate(
            CreateDraft(InkShapeKind.Rectangle, 10, 10, 50, 11.5), CanvasBounds, out _));
        Assert.IsFalse(InkShapeGeometry.TryCreate(
            CreateDraft(InkShapeKind.Line, 10, 10, 10, 10), CanvasBounds, out _));
        Assert.IsFalse(InkShapeGeometry.TryCreate(
            CreateDraft(InkShapeKind.Line, 10, 10, 10, 11), CanvasBounds, out _));
        Assert.IsFalse(InkShapeGeometry.TryCreate(
            CreateDraft(InkShapeKind.Line, 10, 10, 50, 10), new Rect(0, 0, 0, 0), out _));
    }

    [TestMethod]
    public void ClosedPolylineOutline_PreservesMiteredRectangleBand()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 20, 30, 100, 80);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));
        var points = InkShapeOutlineBuilder.CreateCenterlinePoints(geometry, 10f);

        using var path = InkShapeOutlineBuilder.BuildClosedPolylinePath(points, 10f);

        Assert.AreEqual(15f, path.Bounds.Left, 1e-3f);
        Assert.AreEqual(25f, path.Bounds.Top, 1e-3f);
        Assert.AreEqual(105f, path.Bounds.Right, 1e-3f);
        Assert.AreEqual(85f, path.Bounds.Bottom, 1e-3f);
        Assert.IsFalse(path.Contains(60f, 55f));
        Assert.IsTrue(path.Contains(60f, 30f));
        Assert.IsTrue(path.Contains(100f, 55f));
    }

    [TestMethod]
    public void Rectangle_ApplyTransformUsesGeometricOutlineInsteadOfFreehandRenderer()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 20, 30, 100, 80, thickness: 10f);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));
        var stroke = InkShapeStrokeFactory.CreateStroke(geometry, SKColors.Red, 10f);

        stroke.ApplyTransform(new SimilarityTransformation2D(2d, AngularMeasure.Zero, new Vector2D(10d, 20d)));

        Assert.AreEqual(InkStrokeGeometryKind.Rectangle, stroke.GeometryKind);
        Assert.AreEqual(45f, stroke.Path.Bounds.Left, 1e-3f);
        Assert.AreEqual(75f, stroke.Path.Bounds.Top, 1e-3f);
        Assert.AreEqual(215f, stroke.Path.Bounds.Right, 1e-3f);
        Assert.AreEqual(185f, stroke.Path.Bounds.Bottom, 1e-3f);
        Assert.IsFalse(stroke.Path.Contains(130f, 130f));
        Assert.IsTrue(stroke.Path.Contains(130f, 80f));
    }

    [TestMethod]
    public void Eraser_SplitsRectangleWithoutRevertingToFreehandStyle()
    {
        var draft = CreateDraft(InkShapeKind.Rectangle, 20, 30, 100, 80, thickness: 10f);
        Assert.IsTrue(InkShapeGeometry.TryCreate(draft, CanvasBounds, out var geometry));
        var stroke = InkShapeStrokeFactory.CreateStroke(geometry, SKColors.Red, 10f);

        var eraser = new PointPathEraserManager();
        eraser.StartEraserPointPath([stroke]);
        eraser.Move(new Rect2D(55, 24, 10, 12));
        var result = eraser.Finish();

        var erasedStroke = result.ErasingSkiaStrokeList.Single();
        Assert.IsTrue(erasedStroke.IsErased);
        Assert.IsNotNull(erasedStroke.NewStrokeList);
        Assert.IsNotEmpty(erasedStroke.NewStrokeList);

        var fragments = erasedStroke.NewStrokeList;
        foreach (var fragment in fragments)
        {
            Assert.AreEqual(InkStrokeGeometryKind.Rectangle, fragment.GeometryKind);
            Assert.IsFalse(fragment.IsClosedGeometry);
            Assert.IsNull(fragment.InkStrokeRenderer);
        }

        // 擦除缺口处不应再被任何片段覆盖，未被擦除的右下直角仍应保留。
        Assert.IsFalse(fragments.Any(fragment => fragment.Path.Contains(60f, 30f)));
        Assert.IsTrue(fragments.Any(fragment => fragment.Path.Contains(100f, 30f)));
        Assert.IsTrue(fragments.Any(fragment => fragment.Path.Contains(60f, 80f)));
    }
}
