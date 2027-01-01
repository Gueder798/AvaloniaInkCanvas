namespace Gueder798.Inking;

/// <summary>
/// 笔迹路径的几何来源。几何笔迹不参与自由笔迹的压感拟合和自定义手写渲染。
/// </summary>
internal enum InkStrokeGeometryKind
{
    /// <summary>
    /// 自由笔迹。
    /// </summary>
    Freehand,

    /// <summary>
    /// 等宽直线或其擦除片段。
    /// </summary>
    Line,

    /// <summary>
    /// 轴对齐矩形或其擦除片段。
    /// </summary>
    Rectangle,
}
