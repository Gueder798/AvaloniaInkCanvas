using Avalonia;

using DotNetCampus.Numerics.Geometry;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 由起点与当前位置计算得到的精确几何。矩形只保存归一化后的四条轴对齐边。
/// </summary>
internal readonly record struct InkShapeGeometry
{
    /// <summary>
    /// 允许提交的最小长度或边长，单位为画布逻辑像素。
    /// </summary>
    public const double MinimumSize = 2d;

    public InkShapeKind Kind { get; init; }

    /// <summary>
    /// 直线起点；矩形不使用该值。
    /// </summary>
    public Point2D Start { get; init; }

    /// <summary>
    /// 直线终点；矩形不使用该值。
    /// </summary>
    public Point2D End { get; init; }

    public double Left { get; init; }

    public double Top { get; init; }

    public double Right { get; init; }

    public double Bottom { get; init; }

    public double Width => Right - Left;

    public double Height => Bottom - Top;

    public static bool TryCreate(in InkShapeDraft draft, Rect canvasBounds, out InkShapeGeometry geometry)
    {
        geometry = default;

        if (!IsFinite(draft.Anchor) || !IsFinite(draft.Current))
        {
            return false;
        }

        if (!double.IsFinite(canvasBounds.Width) || !double.IsFinite(canvasBounds.Height)
            || canvasBounds.Width <= 0 || canvasBounds.Height <= 0)
        {
            return false;
        }

        var start = Clamp(draft.Anchor, canvasBounds);
        var current = Clamp(draft.Current, canvasBounds);

        if (draft.Kind is InkShapeKind.Line)
        {
            var dx = current.X - start.X;
            var dy = current.Y - start.Y;
            if (dx * dx + dy * dy < MinimumSize * MinimumSize)
            {
                return false;
            }

            geometry = new InkShapeGeometry
            {
                Kind = InkShapeKind.Line,
                Start = start,
                End = current,
                Left = Math.Min(start.X, current.X),
                Top = Math.Min(start.Y, current.Y),
                Right = Math.Max(start.X, current.X),
                Bottom = Math.Max(start.Y, current.Y),
            };
            return true;
        }

        var left = Math.Min(start.X, current.X);
        var top = Math.Min(start.Y, current.Y);
        var right = Math.Max(start.X, current.X);
        var bottom = Math.Max(start.Y, current.Y);

        if (right - left < MinimumSize || bottom - top < MinimumSize)
        {
            return false;
        }

        geometry = new InkShapeGeometry
        {
            Kind = InkShapeKind.Rectangle,
            Start = start,
            End = current,
            Left = left,
            Top = top,
            Right = right,
            Bottom = bottom,
        };
        return true;
    }

    private static Point2D Clamp(Point2D point, Rect bounds)
    {
        return new Point2D(
            Math.Clamp(point.X, bounds.Left, bounds.Right),
            Math.Clamp(point.Y, bounds.Top, bounds.Bottom));
    }

    private static bool IsFinite(Point2D point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y);
    }
}
