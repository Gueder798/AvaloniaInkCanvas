using SkiaSharp;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 预览和正式几何笔迹的统一入口，保证两者使用完全相同的轮廓生成规则。
/// </summary>
internal static class InkShapeStrokeFactory
{
    public static InkShapePreview CreatePreview(in InkShapeGeometry geometry, SKColor color, float thickness)
    {
        var effectiveThickness = InkShapeOutlineBuilder.NormalizeThickness(thickness);
        var path = InkShapeOutlineBuilder.BuildPath(geometry, effectiveThickness);
        return new InkShapePreview(color, path);
    }

    public static SkiaStroke CreateStroke(in InkShapeGeometry geometry, SKColor color, float thickness)
    {
        var effectiveThickness = InkShapeOutlineBuilder.NormalizeThickness(thickness);
        var centerlinePoints = InkShapeOutlineBuilder.CreateCenterlinePoints(geometry, effectiveThickness);
        var path = InkShapeOutlineBuilder.BuildPath(geometry, effectiveThickness);

        var geometryKind = geometry.Kind is InkShapeKind.Rectangle
            ? InkStrokeGeometryKind.Rectangle
            : InkStrokeGeometryKind.Line;

        return SkiaStroke.CreateGeometricStroke(
            InkId.NewId(),
            centerlinePoints,
            path,
            color,
            effectiveThickness,
            geometryKind,
            isClosedGeometry: geometry.Kind is InkShapeKind.Rectangle);
    }
}
