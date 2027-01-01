using DotNetCampus.Numerics.Geometry;

using SkiaSharp;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 形状绘制过程中的瞬时草稿。只保存起点和最新位置，不保存移动轨迹。
/// </summary>
internal readonly record struct InkShapeDraft(
    InkShapeKind Kind,
    int PointerId,
    Point2D Anchor,
    Point2D Current,
    SKColor Color,
    float Thickness);
