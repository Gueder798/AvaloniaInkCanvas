using Avalonia;

using Gueder798.Inking.Contexts;

using SkiaSharp;

namespace Gueder798.Inking.Shapes;

/// <summary>
/// 一帧内使用的不可变预览快照。路径由预览对象持有，交给渲染线程前会复制。
/// </summary>
internal sealed class InkShapePreview : IDisposable
{
    public InkShapePreview(SKColor color, SKPath path)
    {
        Color = color;
        Path = path;
        Bounds = new Rect(path.Bounds.Left, path.Bounds.Top, path.Bounds.Width, path.Bounds.Height);
    }

    public SKColor Color { get; }

    public SKPath Path { get; }

    public Rect Bounds { get; }

    public SkiaStrokeDrawContext CreateDrawContext()
    {
        return new SkiaStrokeDrawContext(Color, new SKPath(Path), Bounds, SKMatrix.Identity, ShouldDisposePath: true);
    }

    public void Dispose()
    {
        Path.Dispose();
    }
}
