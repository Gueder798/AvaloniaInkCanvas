using DotNetCampus.Numerics.Geometry;

using Gueder798.Inking.Primitive;

using SkiaSharp;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 为几何图形生成等宽填充轮廓。自由笔迹的压感、滤波和自定义渲染器均不参与。
/// </summary>
internal static class InkShapeOutlineBuilder
{
    public const float MinimumThickness = 0.01f;

    private const double DuplicateEpsilonSquared = 1e-12;
    private const double MaxMiterRatio = 4d;
    private const int MaxSamples = 4096;

    public static float NormalizeThickness(float thickness)
    {
        return float.IsFinite(thickness) && thickness >= MinimumThickness ? thickness : MinimumThickness;
    }

    /// <summary>
    /// 生成与几何完全对应的轮廓。矩形使用尖角矩形环，直线使用平头等宽带。
    /// </summary>
    public static SKPath BuildPath(in InkShapeGeometry geometry, float thickness)
    {
        var effectiveThickness = NormalizeThickness(thickness);

        if (geometry.Kind is InkShapeKind.Rectangle)
        {
            return BuildRectanglePath(geometry.Left, geometry.Top, geometry.Right, geometry.Bottom, effectiveThickness);
        }

        return BuildOpenPolylinePathCore(
            [new Vec2(geometry.Start.X, geometry.Start.Y), new Vec2(geometry.End.X, geometry.End.Y)],
            effectiveThickness / 2d);
    }

    /// <summary>
    /// 由归一化后的精确边界直接构造矩形环，不采样、不平滑。
    /// </summary>
    public static SKPath BuildRectanglePath(double left, double top, double right, double bottom, float thickness)
    {
        var effectiveThickness = (double) NormalizeThickness(thickness);
        var half = effectiveThickness / 2d;

        var path = new SKPath
        {
            FillType = SKPathFillType.EvenOdd,
        };

        path.AddRect(new SKRect(
            (float) (left - half),
            (float) (top - half),
            (float) (right + half),
            (float) (bottom + half)));

        // 任一边不大于描边宽度时内轮廓退化，退化为无孔的轴对齐矩形。
        if (right - left > effectiveThickness && bottom - top > effectiveThickness)
        {
            path.AddRect(new SKRect(
                (float) (left + half),
                (float) (top + half),
                (float) (right - half),
                (float) (bottom - half)));
        }

        return path;
    }

    /// <summary>
    /// 用于擦除片段的开放折线轮廓：平头端点、尖角连接。
    /// </summary>
    public static SKPath BuildOpenPolylinePath(IReadOnlyList<InkStylusPoint> points, float thickness)
    {
        var rawPoints = new Vec2[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var point = points[i];
            rawPoints[i] = new Vec2(point.X, point.Y);
        }

        return BuildOpenPolylinePathCore(rawPoints, NormalizeThickness(thickness) / 2d);
    }

    /// <summary>
    /// 用于变换后的闭合矩形轮廓。保留采样点上的尖角连接，不引入圆角。
    /// </summary>
    public static SKPath BuildClosedPolylinePath(IReadOnlyList<InkStylusPoint> points, float thickness)
    {
        var halfThickness = NormalizeThickness(thickness) / 2d;
        var uniquePoints = CollectUniquePoints(points);

        if (uniquePoints.Count > 1 && DistanceSquared(uniquePoints[0], uniquePoints[^1]) <= DuplicateEpsilonSquared)
        {
            uniquePoints.RemoveAt(uniquePoints.Count - 1);
        }

        if (uniquePoints.Count < 3)
        {
            return BuildOpenPolylinePathCore(uniquePoints, halfThickness);
        }

        var count = uniquePoints.Count;
        var leftPoints = new Vec2[count];
        var rightPoints = new Vec2[count];

        for (var i = 0; i < count; i++)
        {
            var previous = uniquePoints[(i - 1 + count) % count];
            var current = uniquePoints[i];
            var next = uniquePoints[(i + 1) % count];
            var offset = GetMiterOffset(previous, current, next, halfThickness);

            leftPoints[i] = current + offset;
            rightPoints[i] = current - offset;
        }

        var path = new SKPath
        {
            FillType = SKPathFillType.EvenOdd,
        };
        AddContour(path, leftPoints);
        AddContour(path, rightPoints);
        return path;
    }

    /// <summary>
    /// 生成用于擦除器命中的中心线采样点。矩形的四个角和闭合边起点均保持精确坐标。
    /// </summary>
    public static List<InkStylusPoint> CreateCenterlinePoints(in InkShapeGeometry geometry, float thickness)
    {
        var points = new List<InkStylusPoint>();

        if (geometry.Kind is InkShapeKind.Rectangle)
        {
            var perimeter = 2d * (geometry.Width + geometry.Height);
            var step = ComputeSampleStep(perimeter, thickness);

            var topLeft = new Point2D(geometry.Left, geometry.Top);
            var topRight = new Point2D(geometry.Right, geometry.Top);
            var bottomRight = new Point2D(geometry.Right, geometry.Bottom);
            var bottomLeft = new Point2D(geometry.Left, geometry.Bottom);

            points.Add(CreatePoint(topLeft));
            AddEdgePoints(points, topLeft, topRight, step);
            AddEdgePoints(points, topRight, bottomRight, step);
            AddEdgePoints(points, bottomRight, bottomLeft, step);
            AddEdgePoints(points, bottomLeft, topLeft, step);
            return points;
        }

        var length = Distance(geometry.Start, geometry.End);
        var lineStep = ComputeSampleStep(length, thickness);
        var segmentCount = Math.Max(1, (int) Math.Ceiling(length / lineStep));

        points.Add(CreatePoint(geometry.Start));
        for (var i = 1; i < segmentCount; i++)
        {
            var ratio = i / (double) segmentCount;
            points.Add(CreatePoint(new Point2D(
                geometry.Start.X + (geometry.End.X - geometry.Start.X) * ratio,
                geometry.Start.Y + (geometry.End.Y - geometry.Start.Y) * ratio)));
        }

        points.Add(CreatePoint(geometry.End));
        return points;
    }

    private static SKPath BuildOpenPolylinePathCore(IReadOnlyList<Vec2> rawPoints, double halfThickness)
    {
        var points = new List<Vec2>(rawPoints.Count);
        foreach (var point in rawPoints)
        {
            if (!IsFinite(point))
            {
                continue;
            }

            if (points.Count == 0 || DistanceSquared(points[^1], point) > DuplicateEpsilonSquared)
            {
                points.Add(point);
            }
        }

        if (points.Count < 2)
        {
            return new SKPath();
        }

        var count = points.Count;
        var leftPoints = new Vec2[count];
        var rightPoints = new Vec2[count];

        for (var i = 0; i < count; i++)
        {
            Vec2 offset;
            if (i == 0)
            {
                offset = GetEndOffset(points[0], points[1], halfThickness);
            }
            else if (i == count - 1)
            {
                offset = GetEndOffset(points[count - 2], points[count - 1], halfThickness);
            }
            else
            {
                offset = GetMiterOffset(points[i - 1], points[i], points[i + 1], halfThickness);
            }

            leftPoints[i] = points[i] + offset;
            rightPoints[i] = points[i] - offset;
        }

        var path = new SKPath();
        path.MoveTo((float) leftPoints[0].X, (float) leftPoints[0].Y);
        for (var i = 1; i < count; i++)
        {
            path.LineTo((float) leftPoints[i].X, (float) leftPoints[i].Y);
        }

        for (var i = count - 1; i >= 0; i--)
        {
            path.LineTo((float) rightPoints[i].X, (float) rightPoints[i].Y);
        }

        path.Close();
        return path;
    }

    private static List<Vec2> CollectUniquePoints(IReadOnlyList<InkStylusPoint> points)
    {
        var result = new List<Vec2>(points.Count);
        foreach (var point in points)
        {
            var current = new Vec2(point.X, point.Y);
            if (!IsFinite(current))
            {
                continue;
            }

            if (result.Count == 0 || DistanceSquared(result[^1], current) > DuplicateEpsilonSquared)
            {
                result.Add(current);
            }
        }

        return result;
    }

    private static void AddContour(SKPath path, IReadOnlyList<Vec2> points)
    {
        path.MoveTo((float) points[0].X, (float) points[0].Y);
        for (var i = 1; i < points.Count; i++)
        {
            path.LineTo((float) points[i].X, (float) points[i].Y);
        }

        path.Close();
    }

    private static Vec2 GetEndOffset(Vec2 point, Vec2 neighbor, double halfThickness)
    {
        var direction = Normalize(neighbor - point);
        return LeftNormal(direction) * halfThickness;
    }

    private static Vec2 GetMiterOffset(Vec2 previous, Vec2 current, Vec2 next, double halfThickness)
    {
        var incoming = Normalize(current - previous);
        var outgoing = Normalize(next - current);

        if (incoming == default)
        {
            return LeftNormal(outgoing) * halfThickness;
        }

        if (outgoing == default)
        {
            return LeftNormal(incoming) * halfThickness;
        }

        var normal0 = LeftNormal(incoming);
        var normal1 = LeftNormal(outgoing);
        var normalSum = normal0 + normal1;
        var length = normalSum.Length;

        // 180 度折返没有有效斜接点，退化为前一条边的偏移，避免尖刺无限延伸。
        if (length <= 1e-9)
        {
            return normal0 * halfThickness;
        }

        var miterDirection = normalSum / length;
        var dot = Dot(miterDirection, normal0);
        if (dot < 1d / MaxMiterRatio)
        {
            dot = 1d / MaxMiterRatio;
        }

        return miterDirection * (halfThickness / dot);
    }

    private static Vec2 LeftNormal(Vec2 direction)
    {
        return new Vec2(-direction.Y, direction.X);
    }

    private static Vec2 Normalize(Vec2 vector)
    {
        var length = vector.Length;
        return length <= 1e-9 ? default : vector / length;
    }

    private static double Dot(Vec2 left, Vec2 right)
    {
        return left.X * right.X + left.Y * right.Y;
    }

    private static double DistanceSquared(Vec2 left, Vec2 right)
    {
        var dx = left.X - right.X;
        var dy = left.Y - right.Y;
        return dx * dx + dy * dy;
    }

    private static double Distance(Point2D left, Point2D right)
    {
        var dx = left.X - right.X;
        var dy = left.Y - right.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static bool IsFinite(Vec2 point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y);
    }

    private static double ComputeSampleStep(double totalLength, float thickness)
    {
        var preferredStep = Math.Clamp(NormalizeThickness(thickness) / 4d, 1d, 4d);
        var sampleCount = Math.Clamp(Math.Ceiling(totalLength / preferredStep), 1d, MaxSamples);
        return totalLength / sampleCount;
    }

    private static void AddEdgePoints(List<InkStylusPoint> points, Point2D from, Point2D to, double step)
    {
        var length = Distance(from, to);
        var segmentCount = Math.Max(1, (int) Math.Ceiling(length / step));

        for (var i = 1; i <= segmentCount; i++)
        {
            if (i == segmentCount)
            {
                points.Add(CreatePoint(to));
                continue;
            }

            var ratio = i / (double) segmentCount;
            points.Add(CreatePoint(new Point2D(
                from.X + (to.X - from.X) * ratio,
                from.Y + (to.Y - from.Y) * ratio)));
        }
    }

    private static InkStylusPoint CreatePoint(Point2D point)
    {
        return new InkStylusPoint(point, 1f);
    }

    private readonly record struct Vec2(double X, double Y)
    {
        public double Length => Math.Sqrt(X * X + Y * Y);

        public static Vec2 operator +(Vec2 left, Vec2 right) => new(left.X + right.X, left.Y + right.Y);

        public static Vec2 operator -(Vec2 left, Vec2 right) => new(left.X - right.X, left.Y - right.Y);

        public static Vec2 operator *(Vec2 value, double scale) => new(value.X * scale, value.Y * scale);

        public static Vec2 operator /(Vec2 value, double scale) => new(value.X / scale, value.Y / scale);
    }
}
